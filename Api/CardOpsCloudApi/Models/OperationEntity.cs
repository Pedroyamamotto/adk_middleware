namespace CardOpsCloudApi.Models;

public class OperationEntity
{
    public Guid Id { get; set; }
    public string RequestId { get; set; } = string.Empty;
    public OperationType Type { get; set; }
    public OperationStatus Status { get; set; }
    public string Room { get; set; } = string.Empty;
    public DateTime? Checkin { get; set; }
    public DateTime? Checkout { get; set; }
    public int? WaitMs { get; set; }
    public string? HotelId { get; set; }
    public string? AgentId { get; set; }
    public string? ResultMessage { get; set; }
    public string? CardSnr { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
