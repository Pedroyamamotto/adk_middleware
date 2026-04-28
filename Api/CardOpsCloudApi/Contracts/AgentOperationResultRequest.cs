using System.ComponentModel.DataAnnotations;

namespace CardOpsCloudApi.Contracts;

public class AgentOperationResultRequest
{
    [Required]
    public string AgentId { get; set; } = string.Empty;

    [Required]
    public bool Success { get; set; }

    [Required]
    public string Message { get; set; } = string.Empty;

    public string? CardSnr { get; set; }
}
