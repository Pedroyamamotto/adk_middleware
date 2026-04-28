namespace CardOpsTrayAgent.Models;

public class AgentOptions
{
    public const string SectionName = "Agent";

    public string BaseUrl { get; set; } = "http://localhost:5072/";
    public string AgentApiKey { get; set; } = string.Empty;
    public string IntegrationApiKey { get; set; } = string.Empty;
    public string AgentId { get; set; } = Environment.MachineName;
    public string HotelId { get; set; } = "HOTEL-TESTE";
    public int PollIntervalSeconds { get; set; } = 2;
    public int PromptTimeoutSeconds { get; set; } = 30;
}
