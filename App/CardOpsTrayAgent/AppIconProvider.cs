namespace CardOpsTrayAgent;

internal static class AppIconProvider
{
    private static Icon? _cached;

    public static Icon GetAppIcon()
    {
        if (_cached is not null)
        {
            return _cached;
        }

        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "yamamotto.ico"),
            Path.Combine(AppContext.BaseDirectory, "yamamoto.ico"),
            Path.Combine(AppContext.BaseDirectory, "Assets", "yamamotto.ico"),
            Path.Combine(AppContext.BaseDirectory, "Assets", "yamamoto.ico"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CardOps", "config", "yamamotto.ico"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CardOps", "config", "yamamoto.ico")
        };

        foreach (var path in candidates)
        {
            try
            {
                if (File.Exists(path))
                {
                    _cached = new Icon(path);
                    return _cached;
                }
            }
            catch
            {
                // continua procurando em outros caminhos
            }
        }

        _cached = SystemIcons.Shield;
        return _cached;
    }
}
