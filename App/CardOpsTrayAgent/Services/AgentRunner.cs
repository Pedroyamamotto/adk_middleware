using System.Net;
using System.Net.Http.Json;
using CardOpsTrayAgent.Models;

namespace CardOpsTrayAgent.Services;

public class AgentRunner
{
    private const int HeartbeatIntervalSeconds = 30;
    private const int PollMinDelayMs           = 500;
    private const int PollMaxDelayMs           = 30_000;

    private readonly AgentOptions _agent;
    private readonly CardWriterProcessClient _cardWriter;
    private readonly FileLogger _logger;
    private readonly HttpClient _http;
    private readonly Random _jitter = new();
    private DateTime _fastPollUntilUtc = DateTime.MinValue;

    private CancellationTokenSource? _cts;
    private Task? _heartbeatTask;
    private Task? _pollingTask;

    public event Action<string>? StatusChanged;
    public event Action<string, int, CancellationTokenSource>? NeedCardPrompt;
    public event Action<string, bool>? OperationCompleted;

    public AgentRunner(AgentOptions agent, CardWriterOptions cardWriter, FileLogger logger)
    {
        _agent = agent;
        _cardWriter = new CardWriterProcessClient(cardWriter, Math.Max(agent.PromptTimeoutSeconds, 30) * 1000);
        _logger = logger;
        _http = new HttpClient
        {
            BaseAddress = new Uri(_agent.BaseUrl),
            Timeout = TimeSpan.FromSeconds(20)
        };
        _http.DefaultRequestHeaders.Add("x-agent-key", _agent.AgentApiKey);
    }

    public bool IsRunning => _pollingTask is { IsCompleted: false };

    public void RequestFastPollingWindow(TimeSpan duration)
    {
        var target = DateTime.UtcNow + duration;
        if (target > _fastPollUntilUtc)
        {
            _fastPollUntilUtc = target;
        }
    }

    public void Start()
    {
        if (IsRunning)
            return;

        _cts = new CancellationTokenSource();
        _heartbeatTask = Task.Run(() => HeartbeatLoopAsync(_cts.Token));
        _pollingTask   = Task.Run(() => PollingLoopAsync(_cts.Token));

        UpdateStatus("Agente ativo — aguardando operacoes");
        _logger.Info("💻 Agent iniciado. Conectando com a API...");
    }

    public async Task StopAsync()
    {
        if (_cts is null)
            return;

        _cts.Cancel();
        var tasks = new[] { _heartbeatTask, _pollingTask }.Where(t => t is not null).Cast<Task>();
        try { await Task.WhenAll(tasks); }
        catch (OperationCanceledException) { }
        catch (Exception ex) { _logger.Error(ex, "Erro ao parar runner."); }

        UpdateStatus("Agente parado");
        _logger.Info("Agent encerrado.");
    }

    // ─── Heartbeat: dispara a cada 30s, sem poluir log ──────────────────────
    private async Task HeartbeatLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var req = new AgentHeartbeatRequest
                {
                    AgentId     = _agent.AgentId,
                    HotelId     = _agent.HotelId,
                    MachineName = Environment.MachineName
                };
                using var resp = await _http.PostAsJsonAsync("agent/heartbeat", req, ct);
                if (!resp.IsSuccessStatusCode)
                    _logger.Warn($"Heartbeat falhou: {(int)resp.StatusCode}");
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex) { _logger.Warn($"Heartbeat erro: {ex.Message}"); }

            await Task.Delay(TimeSpan.FromSeconds(HeartbeatIntervalSeconds), ct);
        }
    }

    // ─── Polling com backoff exponencial ────────────────────────────────────
    private async Task PollingLoopAsync(CancellationToken ct)
    {
        int delay = PollMinDelayMs;

        while (!ct.IsCancellationRequested)
        {
            try
            {
                if (DateTime.UtcNow < _fastPollUntilUtc)
                {
                    delay = PollMinDelayMs;
                }

                var path = $"agent/next?agentId={Uri.EscapeDataString(_agent.AgentId)}&hotelId={Uri.EscapeDataString(_agent.HotelId)}";
                using var response = await _http.GetAsync(path, ct);

                if (response.StatusCode == HttpStatusCode.OK)
                {
                    // ✅ Tem operação — reseta backoff imediatamente
                    delay = PollMinDelayMs;

                    var operation = await response.Content.ReadFromJsonAsync<AgentOperationResponse>(cancellationToken: ct);
                    if (operation is not null)
                        await ProcessOperationAsync(operation, ct);
                }
                else if (response.StatusCode == HttpStatusCode.NoContent)
                {
                    // 💤 Sem operação — cresce backoff
                    delay = DateTime.UtcNow < _fastPollUntilUtc
                        ? PollMinDelayMs
                        : Math.Min(delay * 2, PollMaxDelayMs);
                }
                else
                {
                    _logger.Warn($"Polling retornou {(int)response.StatusCode} — aguardando...");
                    delay = Math.Min(delay * 2, PollMaxDelayMs);
                }
            }
            catch (OperationCanceledException) { break; }
            catch (HttpRequestException ex)
            {
                _logger.Warn($"Falha de conexao com API: {ex.Message}");
                UpdateStatus("Sem conexao com API — tentando novamente...");
                delay = Math.Min(delay * 2, PollMaxDelayMs);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Erro inesperado no polling.");
                delay = Math.Min(delay * 2, PollMaxDelayMs);
            }

            // Jitter: evita sincronizacao entre multiplos agents
            var jitter = _jitter.Next(0, 500);
            await Task.Delay(delay + jitter, ct);
        }
    }

    private async Task ProcessOperationAsync(AgentOperationResponse operation, CancellationToken ct)
    {
        var tipo = operation.Type?.ToUpperInvariant() ?? "OPERACAO";
        var quarto = operation.Room;
        var roomLabel = BuildRoomLabel(quarto);
        var timeLabel = BuildTimeLabel(operation.Checkin, operation.Checkout);

        var isUiTest = !string.IsNullOrWhiteSpace(operation.RequestId) &&
                       operation.RequestId.StartsWith("TESTE-", StringComparison.OrdinalIgnoreCase);

        _logger.Info($"💻 {tipo} encontrado... iniciando gravacao ({roomLabel})");
        UpdateStatus($"{tipo} — {roomLabel} — Aproxime o cartao");

        var timeout = Math.Max(_agent.PromptTimeoutSeconds, 30);

        using var operationCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        NeedCardPrompt?.Invoke($"Aproxime o cartao\n{tipo}  —  {roomLabel}{timeLabel}", timeout, operationCts);

        var result = await _cardWriter.ExecuteAsync(operation, operationCts.Token);

        if (!result.Success && isUiTest && LooksLikeNoWriterConnected(result.Message))
        {
            result = new CardExecutionResult
            {
                Success = false,
                CardSnr = null,
                Message = "Nao ha gravador conectado. Conecte um gravador antes de iniciar o teste."
            };
        }

        if (operationCts.IsCancellationRequested && !ct.IsCancellationRequested)
        {
            _logger.Info($"❌ Operação cancelada pelo operador. {roomLabel}");
            UpdateStatus("Operação cancelada pelo operador");
            OperationCompleted?.Invoke("Cancelada pelo operador", false);
            return;
        }
        await SendResultAsync(operation.OperationId, result, ct);

        if (result.Success)
        {
            _logger.Info($"✅ Gravacao concluida. {roomLabel} | SNR={result.CardSnr ?? "N/A"}");
            UpdateStatus("Agente ativo — aguardando operacoes");
        }
        else
        {
            _logger.Warn($"❌ Gravacao falhou. {roomLabel} | Motivo={result.Message}");
            UpdateStatus("Falha na gravacao — veja os logs");
        }

        OperationCompleted?.Invoke(result.Message, result.Success);
    }

    private static bool LooksLikeNoWriterConnected(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return false;
        }

        return message.Contains("gravador nao detectado", StringComparison.OrdinalIgnoreCase)
            || message.Contains("gravador não detectado", StringComparison.OrdinalIgnoreCase)
            || message.Contains("locktype=5", StringComparison.OrdinalIgnoreCase)
            || message.Contains("falhou", StringComparison.OrdinalIgnoreCase);
    }

    private static string BuildRoomLabel(string room)
    {
        if (string.IsNullOrWhiteSpace(room))
        {
            return "Quarto N/A";
        }

        var parts = room.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length >= 3)
        {
            return $"Torre {parts[0]} - Andar {parts[1]} - Quarto {parts[2]}";
        }

        return $"Quarto {room}";
    }

    private static string BuildTimeLabel(DateTime? checkin, DateTime? checkout)
    {
        if (!checkin.HasValue && !checkout.HasValue)
        {
            return string.Empty;
        }

        var inText = checkin.HasValue ? checkin.Value.ToLocalTime().ToString("dd/MM HH:mm") : "N/A";
        var outText = checkout.HasValue ? checkout.Value.ToLocalTime().ToString("dd/MM HH:mm") : "N/A";
        return $"\nEntrada: {inText} | Saida: {outText}";
    }

    private async Task SendResultAsync(Guid operationId, CardExecutionResult result, CancellationToken ct)
    {
        var req = new AgentOperationResultRequest
        {
            AgentId  = _agent.AgentId,
            Success  = result.Success,
            Message  = result.Message,
            CardSnr  = string.IsNullOrWhiteSpace(result.CardSnr) ? null : result.CardSnr
        };

        try
        {
            using var response = await _http.PostAsJsonAsync($"agent/operations/{operationId}/result", req, ct);
            if (!response.IsSuccessStatusCode)
                _logger.Warn($"Falha ao enviar resultado [{operationId}]: {(int)response.StatusCode}");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, $"Erro ao enviar resultado [{operationId}].");
        }
    }

    private void UpdateStatus(string status) => StatusChanged?.Invoke(status);
}
