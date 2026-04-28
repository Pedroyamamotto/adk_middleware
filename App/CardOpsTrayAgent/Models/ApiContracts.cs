using System.Text.Json.Serialization;

namespace CardOpsTrayAgent.Models;

public class AgentHeartbeatRequest
{
    [JsonPropertyName("agentId")]
    public string AgentId { get; set; } = string.Empty;

    [JsonPropertyName("hotelId")]
    public string HotelId { get; set; } = string.Empty;

    [JsonPropertyName("machineName")]
    public string MachineName { get; set; } = string.Empty;
}

public class AgentOperationResponse
{
    [JsonPropertyName("operationId")]
    public Guid OperationId { get; set; }

    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("room")]
    public string Room { get; set; } = string.Empty;

    [JsonPropertyName("checkin")]
    public DateTime? Checkin { get; set; }

    [JsonPropertyName("checkout")]
    public DateTime? Checkout { get; set; }

    [JsonPropertyName("waitMs")]
    public int? WaitMs { get; set; }

    [JsonPropertyName("requestId")]
    public string? RequestId { get; set; }
}

public class AgentOperationResultRequest
{
    [JsonPropertyName("agentId")]
    public string AgentId { get; set; } = string.Empty;

    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("cardSnr")]
    public string? CardSnr { get; set; }
}

public class CardExecutionResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? CardSnr { get; set; }
}
