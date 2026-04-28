namespace CardOpsCloudApi;

internal static class EnvBootstrap
{
    internal static void LoadDotEnv(string baseDirectory)
    {
        var envPath = FindDotEnv(baseDirectory);
        if (envPath is null)
        {
            return;
        }

        foreach (var rawLine in File.ReadAllLines(envPath))
        {
            var line = rawLine.Trim();
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
            {
                continue;
            }

            var separatorIndex = line.IndexOf('=');
            if (separatorIndex <= 0)
            {
                continue;
            }

            var key = line[..separatorIndex].Trim();
            var value = line[(separatorIndex + 1)..].Trim().Trim('"');
            if (string.IsNullOrWhiteSpace(key))
            {
                continue;
            }

            Environment.SetEnvironmentVariable(key, value);
        }
    }

    private static string? FindDotEnv(string baseDirectory)
    {
        var candidates = new List<string>
        {
            Path.Combine(baseDirectory, ".env"),
            Path.Combine(Directory.GetCurrentDirectory(), ".env")
        };

        var current = new DirectoryInfo(baseDirectory);
        for (var depth = 0; depth < 5 && current is not null; depth++)
        {
            candidates.Add(Path.Combine(current.FullName, ".env"));
            current = current.Parent;
        }

        return candidates.FirstOrDefault(File.Exists);
    }
}