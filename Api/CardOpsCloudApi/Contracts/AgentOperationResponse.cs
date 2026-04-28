namespace CardOpsCloudApi.Contracts;

public class AgentOperationResponse
{
    public Guid OperationId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Room { get; set; } = string.Empty;
    public DateTime? Checkin { get; set; }
    public DateTime? Checkout { get; set; }
    public int? WaitMs { get; set; }
    public string RequestId { get; set; } = string.Empty;
}
