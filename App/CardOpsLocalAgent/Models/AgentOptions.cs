namespace CardOpsLocalAgent.Models;

public class AgentOptions
{
    public const string SectionName = "Agent";

    public string BaseUrl { get; set; } = "https://your-api-host";
    public string AgentApiKey { get; set; } = "CHANGE_ME_AGENT_KEY";
    public string AgentId { get; set; } = Environment.MachineName;
    public string HotelId { get; set; } = "hotel-001";
    public int PollIntervalSeconds { get; set; } = 2;
}
