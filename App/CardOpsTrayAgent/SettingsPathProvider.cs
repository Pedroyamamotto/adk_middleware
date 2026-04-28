namespace CardOpsTrayAgent;

internal static class SettingsPathProvider
{
    public static string EnsureUserSettingsFile()
    {
        var userRoot = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CardOps",
            "config");

        Directory.CreateDirectory(userRoot);

        var userSettingsPath = Path.Combine(userRoot, "appsettings.json");
        if (File.Exists(userSettingsPath))
        {
            return userSettingsPath;
        }

        var packagedSettings = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (File.Exists(packagedSettings))
        {
            File.Copy(packagedSettings, userSettingsPath, overwrite: false);
            return userSettingsPath;
        }

        // fallback defensivo
        File.WriteAllText(userSettingsPath,
            "{\n  \"Agent\": {\n    \"BaseUrl\": \"http://localhost:5072/\",\n    \"AgentApiKey\": \"\",\n    \"IntegrationApiKey\": \"\",\n    \"AgentId\": \"agent-windows-001\",\n    \"HotelId\": \"HOTEL-TESTE\",\n    \"PollIntervalSeconds\": 2,\n    \"PromptTimeoutSeconds\": 30\n  },\n  \"CardWriter\": {\n    \"ExecutablePath\": \"CardWriterTester-Demo\\\\CardWriterTester.exe\",\n    \"CommandTimeoutSeconds\": 220\n  }\n}");

        return userSettingsPath;
    }
}
