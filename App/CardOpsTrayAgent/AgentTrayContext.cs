using Microsoft.Extensions.Configuration;
using CardOpsTrayAgent.Models;
using CardOpsTrayAgent.Services;
using System.Diagnostics;
using System.Threading;

namespace CardOpsTrayAgent;

public class AgentTrayContext : ApplicationContext
{
    private readonly string _settingsPath;
    private readonly NotifyIcon _notifyIcon;
    private readonly ToolStripMenuItem _statusItem;
    private readonly FileLogger _logger;
    private AgentRunner _runner;
    private readonly SynchronizationContext _uiContext;

    private CardPromptForm? _prompt;
    private MainDashboardForm? _dashboard;

    public AgentTrayContext(IConfiguration config, FileLogger logger, string settingsPath)
    {
        _logger = logger;
        _settingsPath = settingsPath;
        _uiContext = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();

        var agentOptions = config.GetSection(AgentOptions.SectionName).Get<AgentOptions>() ?? new AgentOptions();
        var cardOptions = config.GetSection(CardWriterOptions.SectionName).Get<CardWriterOptions>() ?? new CardWriterOptions();

        _runner = new AgentRunner(agentOptions, cardOptions, _logger);
        _runner.StatusChanged += OnStatusChanged;
        _runner.NeedCardPrompt += OnNeedCardPrompt;
        _runner.OperationCompleted += OnOperationCompleted;
        var menu = new ContextMenuStrip();
        _statusItem = new ToolStripMenuItem("Status: iniciando") { Enabled = false };
        menu.Items.Add(_statusItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Painel de controle", null, (_, _) => OpenDashboard());
        menu.Items.Add("Reiniciar agente", null, async (_, _) => await RestartAsync());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Sair", null, async (_, _) => await ExitAsync());

        _notifyIcon = new NotifyIcon
        {
            Icon = AppIconProvider.GetAppIcon(),
            Visible = true,
            Text = "CardOps Agent",
            ContextMenuStrip = menu
        };

        _notifyIcon.DoubleClick += (_, _) => OpenDashboard();

        _runner.Start();
        _notifyIcon.ShowBalloonTip(3000, "CardOps", "Agente ativo e escutando API.", ToolTipIcon.Info);
    }

    private void OnStatusChanged(string status)
    {
        _uiContext.Post(_ => _statusItem.Text = $"Status: {status}", null);
    }

    private void OnNeedCardPrompt(string message, int timeoutSeconds, CancellationTokenSource operationCts)
    {
        _uiContext.Post(_ =>
        {
            var cleanMessage = message
                .Replace("\r", " ")
                .Replace("\n", " - ")
                .Replace("  ", " ")
                .Trim();

            _notifyIcon.ShowBalloonTip(8000, "CardOps", cleanMessage, ToolTipIcon.Warning);
            if (_prompt is not null)
            {
                if (!_prompt.IsDisposed)
                {
                    _prompt.Close();
                }
                _prompt = null;
            }

            _prompt = new CardPromptForm(message, timeoutSeconds);
            _prompt.FormClosed += (s, _) =>
            {
                if (s is CardPromptForm f && f.Cancelled)
                {
                    try
                    {
                        operationCts.Cancel();
                    }
                    catch (ObjectDisposedException) { }
                }

                if (ReferenceEquals(_prompt, s))
                {
                    _prompt = null;
                }
            };
            _prompt.Show();
        }, null);
    }

    private void OnOperationCompleted(string message, bool success)
    {
        _uiContext.Post(_ =>
        {
            _dashboard?.NotifyOperationCompleted(message, success);

            if (_prompt is not null && !_prompt.IsDisposed)
            {
                _prompt.Close();
                _prompt = null;
            }

            _notifyIcon.ShowBalloonTip(
                5000,
                success ? "CardOps - Sucesso" : "CardOps - Falha",
                message,
                success ? ToolTipIcon.Info : ToolTipIcon.Error);
        }, null);
    }

    private void OpenDashboard()
    {
        if (_dashboard is not null && !_dashboard.IsDisposed)
        {
            _dashboard.BringToFront();
            _dashboard.WindowState = FormWindowState.Normal;
            _dashboard.Activate();
            return;
        }

        _dashboard = new MainDashboardForm(_logger, _settingsPath, async () =>
        {
            await RestartAsync();
        }, () => _runner.RequestFastPollingWindow(TimeSpan.FromSeconds(45)));
        _dashboard.FormClosed += (_, _) => _dashboard = null;
        _dashboard.Show();
    }

    private async Task RestartAsync()
    {
        await _runner.StopAsync();

        // Recria o runner lendo o config atualizado do arquivo
        var newConfig = new ConfigurationBuilder()
            .AddJsonFile(_settingsPath, optional: false, reloadOnChange: false)
            .Build();
        var agentOptions = newConfig.GetSection(AgentOptions.SectionName).Get<AgentOptions>() ?? new AgentOptions();
        var cardOptions = newConfig.GetSection(CardWriterOptions.SectionName).Get<CardWriterOptions>() ?? new CardWriterOptions();

        _runner = new AgentRunner(agentOptions, cardOptions, _logger);
        _runner.StatusChanged += OnStatusChanged;
        _runner.NeedCardPrompt += OnNeedCardPrompt;
        _runner.OperationCompleted += OnOperationCompleted;

        _runner.Start();
        _notifyIcon.ShowBalloonTip(2500, "CardOps", "Agente reiniciado.", ToolTipIcon.Info);
    }

    private async Task ExitAsync()
    {
        await _runner.StopAsync();
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        ExitThread();
    }
}
