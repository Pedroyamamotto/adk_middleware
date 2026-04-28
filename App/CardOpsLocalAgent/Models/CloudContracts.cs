namespace CardOpsLocalAgent.Models;

public class AgentHeartbeatRequest
{
    public string AgentId { get; set; } = string.Empty;
    public string HotelId { get; set; } = string.Empty;
    public string MachineName { get; set; } = string.Empty;
}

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

public class AgentOperationResultRequest
{
    public string AgentId { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? CardSnr { get; set; }
}

public class CardExecutionResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? CardSnr { get; set; }
}
