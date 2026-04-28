using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using CardOpsTrayAgent.Services;

namespace CardOpsTrayAgent;

internal static class Program
{
    private const string DefaultHotelId = "HOTEL-TESTE";
    private const string DefaultAgentId = "agent-windows-001";

    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        var settingsPath = SettingsPathProvider.EnsureUserSettingsFile();

        // ── Verifica se precisa de configuração inicial ────────────
        if (!RunFirstTimeSetupIfNeeded(settingsPath))
            return; // usuário cancelou

        var config = new ConfigurationBuilder()
            .AddJsonFile(settingsPath, optional: false, reloadOnChange: true)
            .Build();

        var logger = new FileLogger();
        var context = new AgentTrayContext(config, logger, settingsPath);
        Application.Run(context);
    }

    private static bool RunFirstTimeSetupIfNeeded(string settingsPath)
    {
        try
        {
            var raw  = File.ReadAllText(settingsPath);
            var doc  = JsonDocument.Parse(raw);
            var agent = doc.RootElement.GetProperty("Agent");

            var hotelId  = agent.TryGetProperty("HotelId",  out var h) ? h.GetString() : DefaultHotelId;
            var agentId  = agent.TryGetProperty("AgentId",  out var a) ? a.GetString() : DefaultAgentId;
            var agentApiKey = agent.TryGetProperty("AgentApiKey", out var k) ? k.GetString() ?? "" : "";
            var integrationApiKey = agent.TryGetProperty("IntegrationApiKey", out var i) ? i.GetString() ?? "" : "";

            // Não precisa de setup se já foi configurado
            if (!string.IsNullOrWhiteSpace(hotelId) &&
                !string.IsNullOrWhiteSpace(agentId) &&
                hotelId != DefaultHotelId &&
                agentId != DefaultAgentId)
            {
                return true;
            }

            // Mostra wizard de primeira configuração
            using var form = new FirstRunSetupForm(agentApiKey, integrationApiKey);
            if (form.ShowDialog() != DialogResult.OK)
                return false;

            // Salva os valores no appsettings.json
            var node  = JsonNode.Parse(raw)!;
            node["Agent"]!["HotelId"]           = form.HotelId;
            node["Agent"]!["AgentId"]           = form.AgentId;
            node["Agent"]!["AgentApiKey"]       = form.AgentApiKey;
            node["Agent"]!["IntegrationApiKey"] = form.IntegrationApiKey;

            File.WriteAllText(settingsPath,
                node.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));

            return true;
        }
        catch
        {
            // Se der qualquer erro na leitura, deixa o agente iniciar normalmente
            return true;
        }
    }
}
