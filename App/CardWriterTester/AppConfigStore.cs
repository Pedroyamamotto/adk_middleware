using System.Text.Json;

namespace CardWriterTester;

internal static class AppConfigStore
{
    private const string ConfigFileName = "CardWriterTester.config.json";

    internal static AppConfig Load()
    {
        var path = GetPath();
        if (!File.Exists(path))
        {
            return new AppConfig();
        }

        var json = File.ReadAllText(path);
        var config = JsonSerializer.Deserialize<AppConfig>(json);
        return config ?? new AppConfig();
    }

    internal static void Save(AppConfig config)
    {
        var path = GetPath();
        var json = JsonSerializer.Serialize(config, new JsonSerializerOptions
        {
            WriteIndented = true
        });

        File.WriteAllText(path, json);
    }

    private static string GetPath()
    {
        return Path.Combine(AppContext.BaseDirectory, ConfigFileName);
    }
}
