namespace CardOpsCloudApi.Models;

public class OperationEventEntity
{
    public long Id { get; set; }
    public Guid OperationId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string EventMessage { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}
