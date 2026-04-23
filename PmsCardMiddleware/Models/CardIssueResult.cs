namespace PmsCardMiddleware.Models;

public class CardIssueResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? CardSnr { get; set; }
    public bool IsValidationError { get; set; }
    public bool IsSdkOrHardwareError { get; set; }
}
