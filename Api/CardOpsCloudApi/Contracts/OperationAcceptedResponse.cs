namespace CardOpsCloudApi.Contracts;

public class OperationAcceptedResponse
{
    public string Status { get; set; } = "accepted";
    public Guid OperationId { get; set; }
}
