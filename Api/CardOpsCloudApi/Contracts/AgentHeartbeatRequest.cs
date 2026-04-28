using System.ComponentModel.DataAnnotations;

namespace CardOpsCloudApi.Contracts;

public class AgentHeartbeatRequest
{
    [Required]
    public string AgentId { get; set; } = string.Empty;

    [Required]
    public string HotelId { get; set; } = string.Empty;

    [Required]
    public string MachineName { get; set; } = string.Empty;
}
