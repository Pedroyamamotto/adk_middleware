namespace PmsCardMiddleware.Models;

public class CardOperationResponse
{
    public string Status { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? CardSnr { get; set; }
}
