namespace CardOpsTrayAgent;

/// <summary>
/// Aparece automaticamente na primeira vez que o agente é instalado,
/// pedindo ao operador que identifique o cliente e o computador.
/// </summary>
public class FirstRunSetupForm : Form
{
    private readonly TextBox _txtHotelId;
    private readonly TextBox _txtAgentId;
    private readonly TextBox _txtAgentApiKey;
    private readonly TextBox _txtIntegrationApiKey;
    private readonly Label   _lblError;

    public string HotelId  { get; private set; } = "";
    public string AgentId  { get; private set; } = "";
    public string AgentApiKey { get; private set; } = "";
    public string IntegrationApiKey { get; private set; } = "";

    public FirstRunSetupForm(string currentAgentApiKey, string currentIntegrationApiKey)
    {
        Text = "CardOps — Configuração inicial";
        Width = 760;
        Height = 560;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Icon = AppIconProvider.GetAppIcon();
        Font = new Font("Segoe UI", 9);
        BackColor = Color.White;

        // ── Header ────────────────────────────────────────────────
        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 70,
            BackColor = Color.FromArgb(0, 84, 166)
        };
        header.Controls.Add(new Label
        {
            Text = "Bem-vindo ao CardOps Agent",
            Font = new Font("Segoe UI", 13, FontStyle.Bold),
            ForeColor = Color.White,
            Left = 16,
            Top = 8,
            Width = 450,
            Height = 28
        });
        header.Controls.Add(new Label
        {
            Text = "Preencha os dados abaixo para identificar esta instalação.",
            Font = new Font("Segoe UI", 9),
            ForeColor = Color.FromArgb(190, 220, 255),
            Left = 16,
            Top = 38,
            Width = 470,
            Height = 20
        });

        // ── Form body ─────────────────────────────────────────────
        var body = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(20, 14, 20, 12)
        };

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 0
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 235));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        Label MakeLabel(string text) => new Label
        {
            Text = text,
            TextAlign = ContentAlignment.MiddleRight,
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            Margin = new Padding(0, 8, 10, 0),
            Height = 30
        };

        Label MakeHint(string text) => new Label
        {
            Text = text,
            Dock = DockStyle.Fill,
            ForeColor = Color.Gray,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
            Margin = new Padding(0, 4, 0, 8),
            Height = 20
        };

        _txtHotelId = new TextBox
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 6, 0, 0),
            PlaceholderText = "Ex: HOTEL-CENTRAL, POUSADA-MAR"
        };
        grid.Controls.Add(MakeLabel("Nome do cliente / hotel:"), 0, grid.RowCount);
        grid.Controls.Add(_txtHotelId, 1, grid.RowCount++);
        grid.Controls.Add(new Label(), 0, grid.RowCount);
        grid.Controls.Add(MakeHint("Identifica o cliente. Deve ser igual ao cadastrado na API."), 1, grid.RowCount++);

        _txtAgentId = new TextBox
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 6, 0, 0),
            Text = $"AGENT-{Environment.MachineName.ToUpperInvariant()}"
        };
        grid.Controls.Add(MakeLabel("Nome deste computador:"), 0, grid.RowCount);
        grid.Controls.Add(_txtAgentId, 1, grid.RowCount++);
        grid.Controls.Add(new Label(), 0, grid.RowCount);
        grid.Controls.Add(MakeHint("Identifica esta maquina quando houver mais de um agent no mesmo cliente."), 1, grid.RowCount++);

        _txtAgentApiKey = new TextBox
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 6, 0, 0),
            Text = currentAgentApiKey,
            PlaceholderText = "agent_prod_2026_..."
        };
        grid.Controls.Add(MakeLabel("Chave Agent (x-agent-key):"), 0, grid.RowCount);
        grid.Controls.Add(_txtAgentApiKey, 1, grid.RowCount++);
        grid.Controls.Add(new Label(), 0, grid.RowCount);
        grid.Controls.Add(MakeHint("Usada pelo agente para heartbeat e polling."), 1, grid.RowCount++);

        _txtIntegrationApiKey = new TextBox
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 6, 0, 0),
            Text = string.IsNullOrWhiteSpace(currentIntegrationApiKey) ? currentAgentApiKey : currentIntegrationApiKey,
            PlaceholderText = "desbravador_prod_2026_..."
        };
        grid.Controls.Add(MakeLabel("Chave Integration (x-api-key):"), 0, grid.RowCount);
        grid.Controls.Add(_txtIntegrationApiKey, 1, grid.RowCount++);
        grid.Controls.Add(new Label(), 0, grid.RowCount);
        grid.Controls.Add(MakeHint("Usada na aba Teste para criar operacoes na API."), 1, grid.RowCount++);

        _lblError = new Label
        {
            Dock = DockStyle.Top,
            ForeColor = Color.Red,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            Height = 24,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0, 8, 0, 0)
        };

        body.Controls.Add(_lblError);
        body.Controls.Add(grid);

        // ── Botões ────────────────────────────────────────────────
        var footer = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 56,
            BackColor = Color.FromArgb(245, 245, 245)
        };

        var btnOk = new Button
        {
            Text = "Salvar e iniciar agente",
            Width = 220, Height = 36,
            Left = 500, Top = 10,
            BackColor = Color.FromArgb(0, 120, 212),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnOk.FlatAppearance.BorderSize = 0;
        btnOk.Click += (_, _) => TryConfirm();
        AcceptButton = btnOk;

        var btnCancel = new Button
        {
            Text = "Cancelar",
            Width = 120, Height = 36,
            Left = 370, Top = 10,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };
        btnCancel.FlatAppearance.BorderColor = Color.FromArgb(200, 200, 200);
        btnCancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        CancelButton = btnCancel;

        footer.Controls.Add(btnOk);
        footer.Controls.Add(btnCancel);

        // Ordem importa no WinForms com Dock: primeiro Fill, depois Bottom, por ultimo Top.
        Controls.Add(body);
        Controls.Add(footer);
        Controls.Add(header);
    }

    private void TryConfirm()
    {
        var hotel  = _txtHotelId.Text.Trim();
        var agent  = _txtAgentId.Text.Trim();
        var agentApiKey = _txtAgentApiKey.Text.Trim();
        var integrationApiKey = _txtIntegrationApiKey.Text.Trim();

        if (hotel.Length < 3)
        {
            _lblError.Text = "⚠  Informe o nome do cliente / hotel (mínimo 3 caracteres).";
            _txtHotelId.Focus();
            return;
        }

        if (agent.Length < 3)
        {
            _lblError.Text = "⚠  Informe o nome do computador (mínimo 3 caracteres).";
            _txtAgentId.Focus();
            return;
        }

        if (agentApiKey.Length < 8)
        {
            _lblError.Text = "⚠  Informe a chave Agent (x-agent-key).";
            _txtAgentApiKey.Focus();
            return;
        }

        if (integrationApiKey.Length < 8)
        {
            _lblError.Text = "⚠  Informe a chave Integration (x-api-key).";
            _txtIntegrationApiKey.Focus();
            return;
        }

        HotelId  = hotel;
        AgentId  = agent;
        AgentApiKey = agentApiKey;
        IntegrationApiKey = integrationApiKey;

        DialogResult = DialogResult.OK;
        Close();
    }
}
