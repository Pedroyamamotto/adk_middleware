using System.Diagnostics;
using System.Text.RegularExpressions;
using CardOpsTrayAgent.Models;

namespace CardOpsTrayAgent.Services;

public class CardWriterProcessClient
{
    private readonly string _executablePath;
    private readonly int _commandTimeoutSeconds;
    private readonly int _defaultWaitMs;

    public CardWriterProcessClient(CardWriterOptions options, int defaultWaitMs)
    {
        _executablePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, options.ExecutablePath));
        _defaultWaitMs = Math.Max(5_000, defaultWaitMs);
        // process timeout deve ser pelo menos WaitMs + 30s de margem para init e gravacao
        var minTimeoutSeconds = (_defaultWaitMs / 1000) + 30;
        _commandTimeoutSeconds = Math.Max(minTimeoutSeconds, Math.Max(30, options.CommandTimeoutSeconds));
    }

    public string ExecutablePath => _executablePath;

    public async Task<CardExecutionResult> ExecuteAsync(AgentOperationResponse operation, CancellationToken ct)
    {
        if (!File.Exists(_executablePath))
        {
            return new CardExecutionResult
            {
                Success = false,
                Message = $"CardWriterTester nao encontrado: {_executablePath}"
            };
        }

        var args = BuildArguments(operation);
        if (string.IsNullOrWhiteSpace(args))
        {
            return new CardExecutionResult
            {
                Success = false,
                Message = $"Tipo de operacao nao suportado: {operation.Type}"
            };
        }

        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = _executablePath,
                Arguments = args,
                WorkingDirectory = Path.GetDirectoryName(_executablePath) ?? AppContext.BaseDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(startInfo);
            if (process is null)
            {
                return new CardExecutionResult { Success = false, Message = "Falha ao iniciar CardWriterTester." };
            }

            var stdOut = new List<string>();
            var stdErr = new List<string>();

            var outTask = ReadLinesAsync(process.StandardOutput, stdOut, ct);
            var errTask = ReadLinesAsync(process.StandardError, stdErr, ct);

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(_commandTimeoutSeconds));

            await process.WaitForExitAsync(timeoutCts.Token);
            await Task.WhenAll(outTask, errTask);

            var cardSnr = ExtractCardSnr(stdOut);
            var success = process.ExitCode == 0;
            var outputTail = string.Join(" | ", stdOut.TakeLast(8));
            var errorTail = string.Join(" | ", stdErr.TakeLast(8));

            if (!success)
            {
                return new CardExecutionResult
                {
                    Success = false,
                    Message = $"CardWriter falhou (exit={process.ExitCode}). {errorTail} {outputTail}".Trim(),
                    CardSnr = cardSnr
                };
            }

            return new CardExecutionResult
            {
                Success = true,
                Message = string.IsNullOrWhiteSpace(outputTail) ? "Operacao concluida com sucesso." : outputTail,
                CardSnr = cardSnr
            };
        }
        catch (OperationCanceledException)
        {
            return new CardExecutionResult
            {
                Success = false,
                Message = $"Timeout aguardando cartao ({_commandTimeoutSeconds}s)."
            };
        }
        catch (Exception ex)
        {
            return new CardExecutionResult
            {
                Success = false,
                Message = $"Erro ao executar CardWriterTester: {ex.Message}"
            };
        }
    }

    private static async Task ReadLinesAsync(StreamReader reader, List<string> target, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(ct);
            if (line is null)
            {
                break;
            }

            target.Add(line);
        }
    }

    private string BuildArguments(AgentOperationResponse operation)
    {
        var type = operation.Type.Trim().ToLowerInvariant();

        if (type == "checkout")
        {
            return "checkout";
        }

        if (!operation.Checkin.HasValue || !operation.Checkout.HasValue)
        {
            return string.Empty;
        }

        var checkin = operation.Checkin.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
        var checkout = operation.Checkout.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
        var room = operation.Room;
        var waitMs = operation.WaitMs.GetValueOrDefault(_defaultWaitMs);
        var waitArg = waitMs > 0 ? $" --waitms {waitMs}" : string.Empty;

        return type switch
        {
            "issue" => $"start --room \"{room}\" --checkin \"{checkin}\" --checkout \"{checkout}\"{waitArg}",
            "extend" => $"extend --room \"{room}\" --checkin \"{checkin}\" --checkout \"{checkout}\"{waitArg}",
            _ => string.Empty
        };
    }

    private static string? ExtractCardSnr(List<string> output)
    {
        var cardSnrLine = output.FirstOrDefault(line =>
            line.Contains("CardSnr:", StringComparison.OrdinalIgnoreCase) ||
            line.Contains("Card SNR:", StringComparison.OrdinalIgnoreCase) ||
            line.Contains("SNR:", StringComparison.OrdinalIgnoreCase));

        if (string.IsNullOrWhiteSpace(cardSnrLine))
        {
            return null;
        }

        var match = Regex.Match(cardSnrLine, @"(?:CardSnr|Card\s+SNR|SNR)\s*:\s*(\w+)", RegexOptions.IgnoreCase);
        return match.Success ? match.Groups[1].Value : null;
    }
}
