namespace CardOpsCloudApi.Models;

public class AgentEntity
{
    public string Id { get; set; } = string.Empty;
    public string HotelId { get; set; } = string.Empty;
    public string MachineName { get; set; } = string.Empty;
    public DateTime LastHeartbeatUtc { get; set; }
    public bool IsOnline { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
