using System.Text;
using CardOpsLocalAgent.Models;
using CardOpsLocalAgent.Sdk;
using Microsoft.Extensions.Options;

namespace CardOpsLocalAgent.Services;

public class LocalCardExecutor
{
    private readonly SdkOptions _sdk;

    public LocalCardExecutor(IOptions<SdkOptions> sdk)
    {
        _sdk = sdk.Value;
    }

    public CardExecutionResult Execute(AgentOperationResponse operation)
    {
        if (!ValidateMasterConfig(out var validationMessage))
        {
            return new CardExecutionResult { Success = false, Message = validationMessage };
        }

        var configCode = LockSdkNative.TqConfig(_sdk.LockType);
        if (configCode <= 0)
        {
            return new CardExecutionResult { Success = false, Message = $"Falha na inicializacao: {LockSdkErrorMapper.GetMessage(configCode)}" };
        }

        return operation.Type.ToLowerInvariant() switch
        {
            "issue" => IssueOrExtend(operation, "Cartao gravado com sucesso"),
            "extend" => IssueOrExtend(operation, "Estadia atualizada com sucesso"),
            "checkout" => Checkout(operation),
            _ => new CardExecutionResult { Success = false, Message = $"Tipo de operacao nao suportado: {operation.Type}" }
        };
    }

    private CardExecutionResult IssueOrExtend(AgentOperationResponse operation, string okMessage)
    {
        if (!operation.Checkin.HasValue || !operation.Checkout.HasValue)
        {
            return new CardExecutionResult { Success = false, Message = "checkin/checkout obrigatorios para issue/extend" };
        }

        if (operation.Checkout <= operation.Checkin)
        {
            return new CardExecutionResult { Success = false, Message = "checkout deve ser maior que checkin" };
        }

        var cardSnr = new StringBuilder(64);
        var checkin = operation.Checkin.Value.ToString("yyyy-MM-dd HH:mm:ss");
        var checkout = operation.Checkout.Value.ToString("yyyy-MM-dd HH:mm:ss");

        int issueCode;
        try
        {
            issueCode = LockSdkNative.TqIssueGuestCardEx2(cardSnr, operation.Room, checkin, checkout, _sdk.IssueFlags, operation.WaitMs ?? _sdk.WaitMs);
        }
        catch (EntryPointNotFoundException)
        {
            issueCode = LockSdkNative.TqIssueGuestCardEx(cardSnr, operation.Room, checkin, checkout, _sdk.IssueFlags);
        }

        if (issueCode <= 0)
        {
            return new CardExecutionResult { Success = false, Message = LockSdkErrorMapper.GetMessage(issueCode) };
        }

        return new CardExecutionResult
        {
            Success = true,
            Message = okMessage,
            CardSnr = cardSnr.ToString().Trim()
        };
    }

    private CardExecutionResult Checkout(AgentOperationResponse operation)
    {
        var cardSnr = new StringBuilder(64);
        int checkoutCode;
        try
        {
            checkoutCode = LockSdkNative.TqCancelCardEx2(cardSnr, operation.WaitMs ?? _sdk.WaitMs);
        }
        catch (EntryPointNotFoundException)
        {
            checkoutCode = LockSdkNative.TqCancelCard(cardSnr);
        }

        if (checkoutCode <= 0)
        {
            return new CardExecutionResult { Success = false, Message = LockSdkErrorMapper.GetMessage(checkoutCode) };
        }

        return new CardExecutionResult
        {
            Success = true,
            Message = "Checkout realizado com sucesso",
            CardSnr = cardSnr.ToString().Trim()
        };
    }

    private bool ValidateMasterConfig(out string message)
    {
        if (string.IsNullOrWhiteSpace(_sdk.MasterCardNumber))
        {
            message = "MasterCard nao configurado.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(_sdk.MasterProjectCode))
        {
            message = "MasterProjectCode nao configurado.";
            return false;
        }

        if (_sdk.MasterSector <= 0)
        {
            message = "MasterSector invalido.";
            return false;
        }

        message = string.Empty;
        return true;
    }
}
