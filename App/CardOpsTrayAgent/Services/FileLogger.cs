namespace CardOpsTrayAgent.Services;

public class FileLogger
{
    private readonly string _logFilePath;
    private readonly object _sync = new();

    public FileLogger()
    {
        var root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CardOps",
            "logs");

        Directory.CreateDirectory(root);
        _logFilePath = Path.Combine(root, "tray-agent.log");
    }

    public string LogFilePath => _logFilePath;

    public void Info(string message) => Write("INFO", message);
    public void Warn(string message) => Write("WARN", message);
    public void Error(string message) => Write("ERROR", message);
    public void Error(Exception ex, string message) => Write("ERROR", $"{message} | {ex}");

    private void Write(string level, string message)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {message}";
        lock (_sync)
        {
            File.AppendAllLines(_logFilePath, new[] { line });
        }
    }
}
