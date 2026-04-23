using System.Text;
using Microsoft.Extensions.Options;
using PmsCardMiddleware.Models;
using PmsCardMiddleware.Sdk;

namespace PmsCardMiddleware.Services;

public class CardService : ICardService
{
    private readonly ILogger<CardService> _logger;
    private readonly SdkOptions _options;

    public CardService(ILogger<CardService> logger, IOptions<SdkOptions> options)
    {
        _logger = logger;
        _options = options.Value;
    }

    public CardIssueResult IssueGuestCard(CardIssueRequest request)
    {
        if (request.Checkout <= request.Checkin)
        {
            return new CardIssueResult
            {
                Success = false,
                Message = "Checkout deve ser maior que Checkin.",
                IsValidationError = true
            };
        }

        try
        {
            var configCode = LockSdkNative.TqConfig(_options.LockType);
            if (configCode <= 0)
            {
                var configMessage = LockSdkErrorMapper.GetMessage(configCode);
                _logger.LogError("Falha ao inicializar SDK. Código: {Code}. Mensagem: {Message}", configCode, configMessage);

                return new CardIssueResult
                {
                    Success = false,
                    Message = $"Falha na inicialização do SDK: {configMessage}",
                    IsSdkOrHardwareError = true
                };
            }

            var checkin = request.Checkin.ToString("yyyy-MM-dd HH:mm:ss");
            var checkout = request.Checkout.ToString("yyyy-MM-dd HH:mm:ss");
            var cardSnr = new StringBuilder(64);

            int issueCode;
            try
            {
                issueCode = LockSdkNative.TqIssueGuestCardEx2(
                    cardSnr,
                    request.Room,
                    checkin,
                    checkout,
                    _options.IssueFlags,
                    _options.WaitMs);
            }
            catch (EntryPointNotFoundException)
            {
                _logger.LogWarning("Função TP_MakeGuestCardEx2 não encontrada. Aplicando fallback para TP_MakeGuestCardEx.");
                issueCode = LockSdkNative.TqIssueGuestCardEx(
                    cardSnr,
                    request.Room,
                    checkin,
                    checkout,
                    _options.IssueFlags);
            }

            if (issueCode <= 0)
            {
                var errorMessage = LockSdkErrorMapper.GetMessage(issueCode);
                _logger.LogError(
                    "Falha ao gravar cartão. Quarto: {Room}. Código: {Code}. Mensagem: {Message}",
                    request.Room,
                    issueCode,
                    errorMessage);

                return new CardIssueResult
                {
                    Success = false,
                    Message = errorMessage,
                    IsSdkOrHardwareError = true
                };
            }

            var snr = cardSnr.ToString().Trim();
            _logger.LogInformation(
                "Cartão gravado com sucesso. Quarto: {Room}. Checkin: {Checkin}. Checkout: {Checkout}. CardSnr: {CardSnr}",
                request.Room,
                checkin,
                checkout,
                string.IsNullOrWhiteSpace(snr) ? "N/A" : snr);

            return new CardIssueResult
            {
                Success = true,
                Message = "Cartão gravado com sucesso",
                CardSnr = string.IsNullOrWhiteSpace(snr) ? null : snr
            };
        }
        catch (DllNotFoundException)
        {
            const string message = "DLL do SDK não encontrada. Garanta que LockSDK.dll esteja ao lado do executável.";
            _logger.LogError(message);

            return new CardIssueResult
            {
                Success = false,
                Message = message,
                IsSdkOrHardwareError = true
            };
        }
        catch (BadImageFormatException)
        {
            const string message = "Incompatibilidade de arquitetura da DLL. Compile e execute o middleware em x86 para DLL 32 bits.";
            _logger.LogError(message);

            return new CardIssueResult
            {
                Success = false,
                Message = message,
                IsSdkOrHardwareError = true
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro inesperado ao emitir cartão para o quarto {Room}", request.Room);

            return new CardIssueResult
            {
                Success = false,
                Message = "Erro inesperado durante emissão do cartão."
            };
        }
    }

    public SdkHealthResult CheckSdk()
    {
        try
        {
            var configCode = LockSdkNative.TqConfig(_options.LockType);
            if (configCode <= 0)
            {
                var configMessage = LockSdkErrorMapper.GetMessage(configCode);
                _logger.LogError("HealthCheck SDK falhou. Código: {Code}. Mensagem: {Message}", configCode, configMessage);

                return new SdkHealthResult
                {
                    Success = false,
                    Message = configMessage,
                    ReturnCode = configCode
                };
            }

            return new SdkHealthResult
            {
                Success = true,
                Message = "SDK inicializado com sucesso. Dispositivo pronto para gravação.",
                ReturnCode = configCode
            };
        }
        catch (DllNotFoundException)
        {
            return new SdkHealthResult
            {
                Success = false,
                Message = "LockSDK.dll não encontrada. Copie a DLL para a pasta de execução.",
                ReturnCode = null
            };
        }
        catch (BadImageFormatException)
        {
            return new SdkHealthResult
            {
                Success = false,
                Message = "Incompatibilidade de arquitetura detectada. Use processo x86 com DLL 32 bits.",
                ReturnCode = null
            };
        }
    }
}
