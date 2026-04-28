using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Diagnostics;
using CardOpsTrayAgent.Models;
using CardOpsTrayAgent.Services;

namespace CardOpsTrayAgent;

public class MainDashboardForm : Form
{
    private readonly FileLogger _logger;
    private readonly string _settingsPath;
    private readonly Func<Task> _restartRunner;
    private readonly Action _requestFastPolling;

    // Logs
    private RichTextBox _logBox = null!;
    private System.Windows.Forms.Timer _logRefreshTimer = null!;
    private long _lastLogSize = -1;

    // Config
    private TextBox _txtBaseUrl = null!;
    private TextBox _txtAgentId = null!;
    private TextBox _txtHotelId = null!;
    private TextBox _txtAgentApiKey = null!;
    private TextBox _txtIntegrationApiKey = null!;
    private NumericUpDown _numTimeout = null!;
    private Label _lblSaveStatus = null!;

    // Test
    private ComboBox _cboOperation = null!;
    private TextBox _txtRoom = null!;
    private NumericUpDown _numCardQty = null!;
    private Label _lblCardQtyHint = null!;
    private DateTimePicker _dtpCheckIn = null!;
    private DateTimePicker _dtpCheckOut = null!;
    private RichTextBox _testResult = null!;
    private Button _btnTest = null!;
    private Button _btnReadCard = null!;
    private bool _waitingTestCompletion;
    private bool _readingCard;
    private bool _testBatchInProgress;
    private int _testBatchTotal;
    private int _testBatchCurrent;
    private TaskCompletionSource<bool>? _currentTestCompletion;
    private System.Windows.Forms.Timer _testGuardTimer = null!;

    public MainDashboardForm(FileLogger logger, string settingsPath, Func<Task> restartRunner, Action requestFastPolling)
    {
        _logger = logger;
        _settingsPath = settingsPath;
        _restartRunner = restartRunner;
        _requestFastPolling = requestFastPolling;

        InitializeComponent();
        LoadSettings();
        RefreshLogs(force: true);
    }

    private void InitializeComponent()
    {
        Text = "CardOps Agent — Painel de Controle";
        Width = 780;
        Height = 580;
        MinimumSize = new Size(780, 560);
        StartPosition = FormStartPosition.CenterScreen;
        Icon = AppIconProvider.GetAppIcon();
        Font = new Font("Segoe UI", 9);
        BackColor = Color.FromArgb(245, 245, 245);

        // ── Header bar ──────────────────────────────────────────────────
        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 52,
            BackColor = Color.FromArgb(0, 84, 166)
        };

        var lblTitle = new Label
        {
            Text = "CardOps Agent",
            Font = new Font("Segoe UI", 14, FontStyle.Bold),
            ForeColor = Color.White,
            Left = 16,
            Top = 10,
            Width = 300,
            Height = 32
        };

        var lblVersion = new Label
        {
            Text = "v1.0.0",
            Font = new Font("Segoe UI", 9),
            ForeColor = Color.FromArgb(180, 210, 255),
            Left = 148,
            Top = 18,
            Width = 60,
            Height = 20
        };

        header.Controls.Add(lblTitle);
        header.Controls.Add(lblVersion);

        // ── Tab control ─────────────────────────────────────────────────
        var tabs = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9, FontStyle.Regular)
        };

        tabs.TabPages.Add(BuildLogsTab());
        tabs.TabPages.Add(BuildConfigTab());
        tabs.TabPages.Add(BuildTestTab());

        Controls.Add(tabs);
        Controls.Add(header);

        // ── Log auto-refresh ────────────────────────────────────────────
        _logRefreshTimer = new System.Windows.Forms.Timer { Interval = 2000 };
        _logRefreshTimer.Tick += (_, _) => RefreshLogs();
        _logRefreshTimer.Start();

        _testGuardTimer = new System.Windows.Forms.Timer { Interval = 75_000 };
        _testGuardTimer.Tick += (_, _) =>
        {
            _testGuardTimer.Stop();
            if (_waitingTestCompletion)
            {
                _waitingTestCompletion = false;
                _testResult.SelectionColor = Color.FromArgb(255, 185, 0);
                _testResult.AppendText("\n\nAguardando retorno do agente. Você pode enviar um novo teste.\n");
                _currentTestCompletion?.TrySetResult(false);

                if (!_testBatchInProgress)
                {
                    _btnTest.Enabled = true;
                    _btnTest.Text = "▶   Enviar operação de teste para a API";
                }
            }
        };

        FormClosed += (_, _) => _logRefreshTimer.Stop();
    }

    // ═══════════════════════════════════════════════════════════════
    // ABA: LOGS
    // ═══════════════════════════════════════════════════════════════
    private TabPage BuildLogsTab()
    {
        var page = new TabPage("  📋  Logs  ");

        var toolbar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 40,
            Padding = new Padding(8, 6, 8, 0),
            BackColor = Color.FromArgb(235, 235, 235)
        };

        Button MakeBtn(string text, int left, Color? bg = null)
        {
            var b = new Button
            {
                Text = text,
                Left = left,
                Top = 5,
                Width = 110,
                Height = 28,
                FlatStyle = FlatStyle.Flat,
                BackColor = bg ?? Color.White,
                ForeColor = bg.HasValue ? Color.White : Color.Black,
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderColor = Color.FromArgb(200, 200, 200);
            return b;
        }

        var btnRefresh = MakeBtn("↻  Atualizar", 8);
        btnRefresh.Click += (_, _) => RefreshLogs(force: true);

        var btnCopy = MakeBtn("⎘  Copiar tudo", 126);
        btnCopy.Click += (_, _) =>
        {
            if (_logBox.Text.Length > 0)
            {
                Clipboard.SetText(_logBox.Text);
                btnCopy.Text = "✓  Copiado!";
                Task.Delay(1500).ContinueWith(_ => BeginInvoke(() => btnCopy.Text = "⎘  Copiar tudo"));
            }
        };

        var btnClear = MakeBtn("🗑  Limpar log", 244, Color.FromArgb(180, 60, 60));
        btnClear.Click += (_, _) =>
        {
            if (MessageBox.Show("Apagar o arquivo de log?", "CardOps", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                File.WriteAllText(_logger.LogFilePath, "");
                _logBox.Clear();
                _lastLogSize = 0;
            }
        };

        toolbar.Controls.AddRange(new Control[] { btnRefresh, btnCopy, btnClear });

        _logBox = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BackColor = Color.FromArgb(15, 17, 22),
            ForeColor = Color.FromArgb(200, 200, 200),
            Font = new Font("Consolas", 9),
            ScrollBars = RichTextBoxScrollBars.Both,
            WordWrap = false,
            BorderStyle = BorderStyle.None
        };

        page.Controls.Add(_logBox);
        page.Controls.Add(toolbar);
        return page;
    }

    private void RefreshLogs(bool force = false)
    {
        if (!File.Exists(_logger.LogFilePath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_logger.LogFilePath)!);
            File.WriteAllText(_logger.LogFilePath, "");
        }

        try
        {
            var fi = new FileInfo(_logger.LogFilePath);
            if (!force && fi.Length == _lastLogSize) return;
            _lastLogSize = fi.Length;

            var lines = File.ReadAllLines(_logger.LogFilePath);
            var last300 = lines.TakeLast(300).ToArray();

            _logBox.SuspendLayout();
            _logBox.Clear();

            foreach (var line in last300)
            {
                var color = line.Contains("[ERROR]") || line.Contains("❌") ? Color.FromArgb(255, 90, 90)
                          : line.Contains("[WARN]")                         ? Color.FromArgb(255, 185, 0)
                          : line.Contains("✅")                              ? Color.FromArgb(80, 210, 120)
                          : line.Contains("💻")                              ? Color.FromArgb(100, 180, 255)
                          : Color.FromArgb(190, 190, 190);

                _logBox.SelectionStart = _logBox.TextLength;
                _logBox.SelectionLength = 0;
                _logBox.SelectionColor = color;
                _logBox.AppendText(line + "\n");
            }

            _logBox.ResumeLayout();
            _logBox.SelectionStart = _logBox.TextLength;
            _logBox.ScrollToCaret();
        }
        catch { /* arquivo brevemente bloqueado */ }
    }

    // ═══════════════════════════════════════════════════════════════
    // ABA: CONFIGURAÇÃO
    // ═══════════════════════════════════════════════════════════════
    private TabPage BuildConfigTab()
    {
        var page = new TabPage("  ⚙️  Configuração  ");
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };

        int y = 20;

        void AddRow(string label, Control ctrl)
        {
            scroll.Controls.Add(new Label
            {
                Text = label,
                Left = 20,
                Top = y + 3,
                Width = 160,
                Height = 22,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            });
            ctrl.Left = 188;
            ctrl.Top = y;
            ctrl.Height = 28;
            scroll.Controls.Add(ctrl);
            y += 40;
        }

        void AddSeparator(string text)
        {
            y += 4;
            scroll.Controls.Add(new Label
            {
                Text = "— " + text,
                Left = 20,
                Top = y,
                Width = 500,
                Height = 22,
                ForeColor = Color.FromArgb(0, 84, 166),
                Font = new Font("Segoe UI", 9, FontStyle.Bold | FontStyle.Italic)
            });
            y += 28;
        }

        AddSeparator("Conexão com a API");

        _txtBaseUrl = new TextBox { Width = 480 };
        AddRow("URL da API:", _txtBaseUrl);

        _txtAgentApiKey = new TextBox { Width = 480, UseSystemPasswordChar = false };
        AddRow("Agent API Key:", _txtAgentApiKey);

        _txtIntegrationApiKey = new TextBox { Width = 480, UseSystemPasswordChar = false };
        AddRow("Integration API Key:", _txtIntegrationApiKey);

        AddSeparator("Identidade do Agent");

        _txtAgentId = new TextBox { Width = 300 };
        AddRow("Agent ID:", _txtAgentId);

        _txtHotelId = new TextBox { Width = 200 };
        AddRow("Hotel ID:", _txtHotelId);

        AddSeparator("Operação");

        _numTimeout = new NumericUpDown { Width = 120, Minimum = 30, Maximum = 600, Value = 30 };
        AddRow("Timeout cartão (s):", _numTimeout);

        var lblHint = new Label
        {
            Text = $"Mínimo: 30s   Máximo: 600s   (atual: {(int)_numTimeout.Value}s = {(int)_numTimeout.Value / 60}m {(int)_numTimeout.Value % 60:D2}s)",
            Left = 188,
            Top = y,
            Width = 400,
            Height = 20,
            ForeColor = Color.Gray,
            Font = new Font("Segoe UI", 8)
        };
        _numTimeout.ValueChanged += (_, _) =>
        {
            var v = (int)_numTimeout.Value;
            lblHint.Text = $"Mínimo: 30s   Máximo: 600s   (atual: {v}s = {v / 60}m {v % 60:D2}s)";
        };
        scroll.Controls.Add(lblHint);
        y += 28;

        y += 16;

        var btnSave = new Button
        {
            Text = "💾   Salvar configurações e reiniciar agente",
            Left = 188,
            Top = y,
            Width = 310,
            Height = 36,
            BackColor = Color.FromArgb(0, 120, 212),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            Font = new Font("Segoe UI", 9, FontStyle.Bold)
        };
        btnSave.FlatAppearance.BorderSize = 0;
        btnSave.Click += async (_, _) => await SaveSettingsAsync(btnSave);
        scroll.Controls.Add(btnSave);
        y += 48;

        _lblSaveStatus = new Label
        {
            Left = 188,
            Top = y,
            Width = 400,
            Height = 22,
            ForeColor = Color.Green,
            Font = new Font("Segoe UI", 9, FontStyle.Italic)
        };
        scroll.Controls.Add(_lblSaveStatus);

        page.Controls.Add(scroll);
        return page;
    }

    private void LoadSettings()
    {
        try
        {
            var json = File.ReadAllText(_settingsPath);
            var doc = JsonDocument.Parse(json);
            var agent = doc.RootElement.GetProperty("Agent");

            _txtBaseUrl.Text = agent.TryGetProperty("BaseUrl", out var v) ? v.GetString() ?? "" : "";
            _txtAgentId.Text = agent.TryGetProperty("AgentId", out v) ? v.GetString() ?? "" : "";
            _txtHotelId.Text = agent.TryGetProperty("HotelId", out v) ? v.GetString() ?? "" : "";
            _txtAgentApiKey.Text  = agent.TryGetProperty("AgentApiKey", out v) ? v.GetString() ?? "" : "";
            _txtIntegrationApiKey.Text = agent.TryGetProperty("IntegrationApiKey", out v)
                ? v.GetString() ?? ""
                : _txtAgentApiKey.Text;
            if (agent.TryGetProperty("PromptTimeoutSeconds", out v))
                _numTimeout.Value = Math.Clamp(v.GetInt32(), 30, 600);
        }
        catch { /* ignora se não conseguir ler */ }
    }

    private async Task SaveSettingsAsync(Button btnSave)
    {
        btnSave.Enabled = false;
        btnSave.Text = "Salvando...";
        _lblSaveStatus.Text = "";

        try
        {
            var raw = File.ReadAllText(_settingsPath);
            var doc = JsonNode.Parse(raw)!;
            var agent = doc["Agent"]!;

            agent["BaseUrl"]               = _txtBaseUrl.Text.Trim().TrimEnd('/') + "/";
            agent["AgentId"]               = _txtAgentId.Text.Trim();
            agent["HotelId"]               = _txtHotelId.Text.Trim();
            agent["AgentApiKey"]           = _txtAgentApiKey.Text.Trim();
            agent["IntegrationApiKey"]     = _txtIntegrationApiKey.Text.Trim();
            agent["PromptTimeoutSeconds"]  = (int)_numTimeout.Value;

            File.WriteAllText(_settingsPath, doc.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));

            _lblSaveStatus.ForeColor = Color.Green;
            _lblSaveStatus.Text = "✅  Salvo com sucesso! Reiniciando agente...";

            await _restartRunner();

            _lblSaveStatus.Text = "✅  Agente reiniciado com as novas configurações.";
        }
        catch (Exception ex)
        {
            _lblSaveStatus.ForeColor = Color.Red;
            _lblSaveStatus.Text = $"❌  Erro: {ex.Message}";
        }
        finally
        {
            btnSave.Enabled = true;
            btnSave.Text = "💾   Salvar configurações e reiniciar agente";
        }
    }

    // ═══════════════════════════════════════════════════════════════
    // ABA: TESTE
    // ═══════════════════════════════════════════════════════════════
    private TabPage BuildTestTab()
    {
        var page = new TabPage("  🧪  Teste  ");
        var panel = new Panel { Dock = DockStyle.Fill, AutoScroll = true };

        int y = 20;

        void AddRow(string label, Control ctrl, int ctrlWidth = 220)
        {
            panel.Controls.Add(new Label
            {
                Text = label,
                Left = 20,
                Top = y + 3,
                Width = 150,
                Height = 22,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            });
            ctrl.Left = 178;
            ctrl.Top = y;
            ctrl.Width = ctrlWidth;
            ctrl.Height = 28;
            panel.Controls.Add(ctrl);
            y += 40;
        }

        void AddSep(string text)
        {
            y += 4;
            panel.Controls.Add(new Label
            {
                Text = "— " + text,
                Left = 20,
                Top = y,
                Width = 500,
                Height = 22,
                ForeColor = Color.FromArgb(0, 84, 166),
                Font = new Font("Segoe UI", 9, FontStyle.Bold | FontStyle.Italic)
            });
            y += 28;
        }

        AddSep("Parâmetros da operação");

        _cboOperation = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        _cboOperation.Items.AddRange(new[] { "Check-in  (emitir cartão)", "Estender  (prorrogar estadia)", "Check-out  (encerrar cartão)" });
        _cboOperation.SelectedIndex = 0;
        AddRow("Operação:", _cboOperation, 260);

        _txtRoom = new TextBox { Text = "1.1.120" };
        AddRow("Quarto:", _txtRoom, 180);

        panel.Controls.Add(new Label
        {
            Text = "Formato bloco.andar.numero, ex: 1.1.505",
            Left = 178,
            Top = y - 10,
            Width = 320,
            Height = 18,
            ForeColor = Color.Gray,
            Font = new Font("Segoe UI", 8)
        });
        y += 4;

        _numCardQty = new NumericUpDown { Minimum = 1, Maximum = 99, Value = 1, Width = 80 };
        AddRow("Quantidade de cartões:", _numCardQty, 80);

        _lblCardQtyHint = new Label
        {
            Text = "Envia a mesma operação N vezes para o mesmo quarto",
            Left = 178,
            Top = y - 10,
            Width = 420,
            Height = 18,
            ForeColor = Color.Gray,
            Font = new Font("Segoe UI", 8)
        };
        panel.Controls.Add(_lblCardQtyHint);
        y += 4;

        // Ocultar Quantidade para Checkout
        _cboOperation.SelectedIndexChanged += (_, _) =>
        {
            var isCheckout = _cboOperation.SelectedIndex == 2;
            _numCardQty.Visible = !isCheckout;
            _lblCardQtyHint.Visible = !isCheckout;
        };

        _dtpCheckIn = new DateTimePicker
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "yyyy-MM-dd HH:mm:ss",
            ShowUpDown = true,
            Value = DateTime.Now
        };
        AddRow("Check-in:", _dtpCheckIn, 190);

        _dtpCheckOut = new DateTimePicker
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "yyyy-MM-dd HH:mm:ss",
            ShowUpDown = true,
            Value = DateTime.Now.AddDays(2)
        };
        AddRow("Check-out:", _dtpCheckOut, 190);

        y += 8;

        _btnTest = new Button
        {
            Text = "▶   Enviar operação de teste para a API",
            Left = 178,
            Top = y,
            Width = 280,
            Height = 36,
            BackColor = Color.FromArgb(40, 167, 69),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            Font = new Font("Segoe UI", 9, FontStyle.Bold)
        };
        _btnTest.FlatAppearance.BorderSize = 0;
        _btnTest.Click += async (_, _) => await SendTestAsync();
        panel.Controls.Add(_btnTest);

        _btnReadCard = new Button
        {
            Text = "📖   Ler dados do cartão (local)",
            Left = 466,
            Top = y,
            Width = 264,
            Height = 36,
            BackColor = Color.FromArgb(0, 120, 212),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            Font = new Font("Segoe UI", 9, FontStyle.Bold)
        };
        _btnReadCard.FlatAppearance.BorderSize = 0;
        _btnReadCard.Click += async (_, _) => await ReadCardAsync();
        panel.Controls.Add(_btnReadCard);
        y += 50;

        panel.Controls.Add(new Label
        {
            Text = "Resposta da API:",
            Left = 20,
            Top = y,
            Width = 200,
            Height = 22,
            Font = new Font("Segoe UI", 9, FontStyle.Bold)
        });
        y += 24;

        _testResult = new RichTextBox
        {
            Left = 20,
            Top = y,
            Width = 710,
            Height = 160,
            ReadOnly = true,
            BackColor = Color.FromArgb(15, 17, 22),
            ForeColor = Color.FromArgb(180, 230, 180),
            Font = new Font("Consolas", 9),
            ScrollBars = RichTextBoxScrollBars.Vertical,
            Text = "Aguardando envio..."
        };
        panel.Controls.Add(_testResult);

        page.Controls.Add(panel);
        return page;
    }

    private async Task SendTestAsync()
    {
        if (_readingCard)
        {
            _testResult.ForeColor = Color.FromArgb(255, 185, 0);
            _testResult.Text = "⏳ Leitura de cartão em andamento. Aguarde terminar para enviar teste de API.";
            return;
        }

        if (_waitingTestCompletion || _testBatchInProgress)
        {
            _testResult.ForeColor = Color.FromArgb(255, 185, 0);
            _testResult.Text = "⏳ Já existe um teste em andamento. Aguarde o popup de aproximação do cartão.";
            return;
        }

        _btnTest.Enabled = false;
        _btnTest.Text = "Enviando...";
        _testResult.ForeColor = Color.FromArgb(180, 230, 180);
        _testResult.Text = "⏳ Conectando com a API...";

        try
        {
            var baseUrl = _txtBaseUrl.Text.Trim().TrimEnd('/');
            var hotelId = _txtHotelId.Text.Trim();
            var integrationKey = _txtIntegrationApiKey.Text.Trim();
            if (string.IsNullOrWhiteSpace(integrationKey))
            {
                integrationKey = _txtAgentApiKey.Text.Trim();
            }

            if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(hotelId) || string.IsNullOrWhiteSpace(integrationKey))
            {
                _testResult.ForeColor = Color.FromArgb(255, 100, 100);
                _testResult.Text = "❌ Preencha URL da API, Hotel ID e Integration API Key na aba Configuração.";
                return;
            }

            var opPath = _cboOperation.SelectedIndex switch
            {
                0 => "issue",
                1 => "extend",
                2 => "checkout",
                _ => "issue"
            };

            var roomValue = _txtRoom.Text.Trim();

            if (string.IsNullOrWhiteSpace(roomValue) || !IsValidRoomFormat(roomValue))
            {
                _testResult.ForeColor = Color.FromArgb(255, 100, 100);
                _testResult.Text = "❌ Informe o quarto no formato bloco.andar.numero, por exemplo 1.1.120.";
                return;
            }

            var qty = _cboOperation.SelectedIndex == 2 ? 1 : Math.Max(1, (int)_numCardQty.Value);

            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
            http.DefaultRequestHeaders.Add("x-api-key", integrationKey);
            _testBatchInProgress = true;
            _testBatchTotal = qty;
            _testBatchCurrent = 0;

            _testResult.ForeColor = Color.FromArgb(180, 230, 180);
            _testResult.Text = qty > 1
                ? $"⏳ Enviando {qty} operações..."
                : "⏳ Enviando operação...";

            for (var i = 0; i < qty; i++)
            {
                var body = new
                {
                    requestId = $"TESTE-UI-{DateTime.Now:yyyyMMddHHmmss}-{Random.Shared.Next(1000, 9999)}",
                    room      = roomValue,
                    checkin   = _dtpCheckIn.Value.ToUniversalTime(),
                    checkout  = _dtpCheckOut.Value.ToUniversalTime(),
                    waitMs    = (int)_numTimeout.Value * 1000,
                    hotelId   = hotelId
                };

                using var resp   = await http.PostAsJsonAsync($"{baseUrl}/operations/{opPath}", body);
                var responseBody = await resp.Content.ReadAsStringAsync();

                string formatted;
                try
                {
                    formatted = JsonSerializer.Serialize(
                        JsonDocument.Parse(responseBody.Length > 0 ? responseBody : "{}").RootElement,
                        new JsonSerializerOptions { WriteIndented = true });
                }
                catch
                {
                    formatted = responseBody;
                }

                _testResult.ForeColor = resp.IsSuccessStatusCode
                    ? Color.FromArgb(80, 220, 120)
                    : Color.FromArgb(255, 100, 100);

                var cartaoLabel = qty > 1 ? $"[Cartão {i + 1}/{qty}] " : "";
                _testResult.Text = $"{cartaoLabel}HTTP {(int)resp.StatusCode} {resp.ReasonPhrase}\n\n{formatted}";

                if (resp.IsSuccessStatusCode)
                {
                    _testBatchCurrent = i + 1;
                    _waitingTestCompletion = true;
                    _currentTestCompletion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                    _btnTest.Text = qty > 1
                        ? $"⏳   Cartão {i + 1}/{qty} — Aproxime o cartão..."
                        : "⏳   Aguardando aproximação do cartão...";
                    _btnTest.Enabled = false;
                    _requestFastPolling();
                    _testGuardTimer.Stop();
                    _testGuardTimer.Start();

                    _testResult.SelectionColor = Color.FromArgb(120, 200, 255);
                    _testResult.AppendText($"\n\nEnviado em: {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n");
                    _testResult.AppendText("Aguardando notificação para aproximar o cartão...\n");

                    var cardCompleted = await _currentTestCompletion.Task;
                    _currentTestCompletion = null;

                    if (!cardCompleted)
                    {
                        break;
                    }

                    if (qty > 1 && i < qty - 1)
                    {
                        _testResult.SelectionColor = Color.FromArgb(255, 215, 120);
                        _testResult.AppendText($"\nCartão {i + 1}/{qty} concluído. Prepare o cartão {i + 2}/{qty}.\n");
                        _btnTest.Text = $"⏳   Preparando cartão {i + 2}/{qty}...";
                        _requestFastPolling();
                    }
                }
                else
                {
                    break; // Para no primeiro erro
                }
            }
        }
        catch (Exception ex)
        {
            _testResult.ForeColor = Color.FromArgb(255, 100, 100);
            _testResult.Text = $"❌ Erro de conexão:\n{ex.Message}";
        }
        finally
        {
            _testBatchInProgress = false;
            _testBatchTotal = 0;
            _testBatchCurrent = 0;
            _currentTestCompletion = null;
            if (!_waitingTestCompletion)
            {
                _btnTest.Enabled = true;
                _btnTest.Text = "▶   Enviar operação de teste para a API";
            }
        }
    }

    private async Task ReadCardAsync()
    {
        if (_waitingTestCompletion)
        {
            _testResult.ForeColor = Color.FromArgb(255, 185, 0);
            _testResult.Text = "⏳ Já existe um teste de API em andamento. Aguarde concluir para ler o cartão.";
            return;
        }

        if (_readingCard)
        {
            _testResult.ForeColor = Color.FromArgb(255, 185, 0);
            _testResult.Text = "⏳ Leitura já em andamento.";
            return;
        }

        string executablePath;
        int commandTimeoutSeconds;
        try
        {
            var raw = await File.ReadAllTextAsync(_settingsPath);
            var doc = JsonDocument.Parse(raw);
            var cardWriter = doc.RootElement.GetProperty("CardWriter");
            var relativeExe = cardWriter.TryGetProperty("ExecutablePath", out var exeProp)
                ? exeProp.GetString() ?? "CardWriterTester-Demo\\CardWriterTester.exe"
                : "CardWriterTester-Demo\\CardWriterTester.exe";
            commandTimeoutSeconds = cardWriter.TryGetProperty("CommandTimeoutSeconds", out var timeoutProp)
                ? Math.Max(30, timeoutProp.GetInt32())
                : 220;
            executablePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, relativeExe));
        }
        catch (Exception ex)
        {
            _testResult.ForeColor = Color.FromArgb(255, 100, 100);
            _testResult.Text = $"❌ Erro ao ler configurações do CardWriter: {ex.Message}";
            return;
        }

        if (!File.Exists(executablePath))
        {
            _testResult.ForeColor = Color.FromArgb(255, 100, 100);
            _testResult.Text = $"❌ CardWriterTester não encontrado em:\n{executablePath}";
            return;
        }

        _readingCard = true;
        _btnReadCard.Enabled = false;
        _btnReadCard.Text = "Lendo...";
        _btnTest.Enabled = false;
        _testResult.ForeColor = Color.FromArgb(180, 230, 180);
        _testResult.Text = "⏳ Iniciando leitura local. Aproxime o cartão no gravador...";

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = executablePath,
                Arguments = "read",
                WorkingDirectory = Path.GetDirectoryName(executablePath) ?? AppContext.BaseDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            if (process is null)
            {
                _testResult.ForeColor = Color.FromArgb(255, 100, 100);
                _testResult.Text = "❌ Falha ao iniciar CardWriterTester.";
                return;
            }

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(commandTimeoutSeconds));

            var outTask = process.StandardOutput.ReadToEndAsync(cts.Token);
            var errTask = process.StandardError.ReadToEndAsync(cts.Token);
            await process.WaitForExitAsync(cts.Token);

            var stdout = await outTask;
            var stderr = await errTask;

            if (process.ExitCode == 0)
            {
                // Filtrar apenas as linhas de dados do cartão, ignorando mensagens de init do SDK
                var dataLines = (stdout + "\n" + stderr)
                    .Split('\n')
                    .Where(l =>
                    {
                        var t = l.Trim();
                        return t.StartsWith("CardSnr", StringComparison.OrdinalIgnoreCase)
                            || t.StartsWith("Quarto", StringComparison.OrdinalIgnoreCase)
                            || t.StartsWith("Check-in", StringComparison.OrdinalIgnoreCase)
                            || t.StartsWith("Check-out", StringComparison.OrdinalIgnoreCase);
                    })
                    .Select(l => l.Trim());

                var cardData = string.Join("\n", dataLines);

                _testResult.ForeColor = Color.FromArgb(80, 220, 120);
                _testResult.Text = $"✅ Leitura concluída ({DateTime.Now:yyyy-MM-dd HH:mm:ss})\n\n{cardData}";
            }
            else
            {
                // Para falha, filtrar mensagens úteis (remover ruído de lockType)
                var usefulLines = (stdout + "\n" + stderr)
                    .Split('\n')
                    .Where(l =>
                    {
                        var t = l.Trim();
                        return t.Length > 0
                            && !t.StartsWith("Tentando inicializar", StringComparison.OrdinalIgnoreCase)
                            && !t.StartsWith("lockType=", StringComparison.OrdinalIgnoreCase)
                            && !t.StartsWith("SDK inicializado", StringComparison.OrdinalIgnoreCase)
                            && !t.StartsWith("Aproxime", StringComparison.OrdinalIgnoreCase);
                    })
                    .Select(l => l.Trim());

                _testResult.ForeColor = Color.FromArgb(255, 100, 100);
                _testResult.Text = $"❌ Leitura falhou\n\n{string.Join("\n", usefulLines)}";
            }
        }
        catch (OperationCanceledException)
        {
            _testResult.ForeColor = Color.FromArgb(255, 185, 0);
            _testResult.Text = "⚠️ Tempo limite da leitura excedido. Verifique o timeout na aba Configuração.";
        }
        catch (Exception ex)
        {
            _testResult.ForeColor = Color.FromArgb(255, 100, 100);
            _testResult.Text = $"❌ Erro na leitura local do cartão:\n{ex.Message}";
        }
        finally
        {
            _readingCard = false;
            _btnReadCard.Enabled = true;
            _btnReadCard.Text = "📖   Ler dados do cartão (local)";
            if (!_waitingTestCompletion)
            {
                _btnTest.Enabled = true;
            }
        }
    }

    public void NotifyOperationCompleted(string message, bool success)
    {
        if (!_waitingTestCompletion)
        {
            return;
        }

        _waitingTestCompletion = false;
        _testGuardTimer.Stop();

        _testResult.SelectionColor = success ? Color.FromArgb(80, 220, 120) : Color.FromArgb(255, 100, 100);
        var prefix = _testBatchTotal > 1 && _testBatchCurrent > 0
            ? $"Cartão {_testBatchCurrent}/{_testBatchTotal}"
            : "Operação";
        _testResult.AppendText($"\n{prefix} finalizado em: {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n{message}\n");

        _currentTestCompletion?.TrySetResult(success);

        if (!_testBatchInProgress)
        {
            _btnTest.Enabled = true;
            _btnTest.Text = "▶   Enviar operação de teste para a API";
        }
    }

    private static bool IsValidRoomFormat(string room)
    {
        var parts = room.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return parts.Length == 3 && parts.All(static p => p.All(char.IsDigit));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _logRefreshTimer?.Stop();
            _logRefreshTimer?.Dispose();
            _testGuardTimer?.Stop();
            _testGuardTimer?.Dispose();
        }
        base.Dispose(disposing);
    }
}
