using System.Net;
using System.Net.Http.Json;
using CardOpsLocalAgent.Models;
using CardOpsLocalAgent.Services;
using Microsoft.Extensions.Options;

namespace CardOpsLocalAgent;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly AgentOptions _options;
    private readonly LocalCardExecutor _cardExecutor;

    public Worker(
        ILogger<Worker> logger,
        IHttpClientFactory httpClientFactory,
        IOptions<AgentOptions> options,
        LocalCardExecutor cardExecutor)
    {
        _logger = logger;
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _cardExecutor = cardExecutor;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Agente iniciado. AgentId={AgentId}, HotelId={HotelId}", _options.AgentId, _options.HotelId);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var client = BuildClient();

                await SendHeartbeat(client, stoppingToken);
                var operation = await FetchNextOperation(client, stoppingToken);

                if (operation is not null)
                {
                    _logger.LogInformation("Operacao recebida. OperationId={OperationId}, Type={Type}", operation.OperationId, operation.Type);
                    var result = _cardExecutor.Execute(operation);
                    await SendOperationResult(client, operation.OperationId, result, stoppingToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro no loop do agente");
            }

            await Task.Delay(TimeSpan.FromSeconds(_options.PollIntervalSeconds), stoppingToken);
        }
    }

    private HttpClient BuildClient()
    {
        var client = _httpClientFactory.CreateClient();
        client.BaseAddress = new Uri(_options.BaseUrl);
        client.DefaultRequestHeaders.Remove("x-agent-key");
        client.DefaultRequestHeaders.Add("x-agent-key", _options.AgentApiKey);
        return client;
    }

    private async Task SendHeartbeat(HttpClient client, CancellationToken ct)
    {
        var request = new AgentHeartbeatRequest
        {
            AgentId = _options.AgentId,
            HotelId = _options.HotelId,
            MachineName = Environment.MachineName
        };

        using var response = await client.PostAsJsonAsync("agent/heartbeat", request, ct);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Heartbeat falhou: {Status}", response.StatusCode);
        }
    }

    private async Task<AgentOperationResponse?> FetchNextOperation(HttpClient client, CancellationToken ct)
    {
        var path = $"agent/next?agentId={Uri.EscapeDataString(_options.AgentId)}&hotelId={Uri.EscapeDataString(_options.HotelId)}";
        using var response = await client.GetAsync(path, ct);

        if (response.StatusCode == HttpStatusCode.NoContent)
        {
            return null;
        }

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Polling falhou: {Status}", response.StatusCode);
            return null;
        }

        return await response.Content.ReadFromJsonAsync<AgentOperationResponse>(cancellationToken: ct);
    }

    private async Task SendOperationResult(HttpClient client, Guid operationId, CardExecutionResult result, CancellationToken ct)
    {
        var request = new AgentOperationResultRequest
        {
            AgentId = _options.AgentId,
            Success = result.Success,
            Message = result.Message,
            CardSnr = string.IsNullOrWhiteSpace(result.CardSnr) ? null : result.CardSnr
        };

        using var response = await client.PostAsJsonAsync($"agent/operations/{operationId}/result", request, ct);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Falha ao enviar resultado da operacao {OperationId}. Status={Status}", operationId, response.StatusCode);
            return;
        }

        if (result.Success)
        {
            _logger.LogInformation("Operacao {OperationId} concluida com sucesso.", operationId);
        }
        else
        {
            _logger.LogWarning("Operacao {OperationId} falhou: {Message}", operationId, result.Message);
        }
    }
}
