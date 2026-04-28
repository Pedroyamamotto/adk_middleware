namespace CardOpsCloudApi.Models;

public class ApiSecurityOptions
{
    public const string SectionName = "ApiSecurity";

    public string IntegrationApiKey { get; set; } = "change-me-desbravador-key";
    public string AgentApiKey { get; set; } = "change-me-agent-key";
}
