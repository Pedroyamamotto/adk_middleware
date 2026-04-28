namespace CardOpsTrayAgent;

public class CardPromptForm : Form
{
    private readonly Label _title;
    private readonly Label _countdown;
    private readonly Button _cancelButton;
    private readonly System.Windows.Forms.Timer _timer;
    private int _remaining;

    public bool Cancelled { get; private set; }

    public CardPromptForm(string message, int timeoutSeconds)
    {
        _remaining = Math.Max(1, timeoutSeconds);
        var safeMessage = string.IsNullOrWhiteSpace(message) ? "Aproxime o cartao" : message;

        Text = "CardOps - Aproxime o cartao";
        ClientSize = new Size(500, 230);
        StartPosition = FormStartPosition.CenterScreen;
        TopMost = true;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        ControlBox = false;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        Icon = AppIconProvider.GetAppIcon();
        BackColor = Color.White;

        _timer = new System.Windows.Forms.Timer { Interval = 1000 };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(18, 16, 18, 16)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));

        _title = new Label
        {
            Text = safeMessage,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 12, FontStyle.Bold),
            ForeColor = Color.FromArgb(34, 34, 34)
        };

        _countdown = new Label
        {
            Text = GetCountdownText(),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 10, FontStyle.Regular),
            ForeColor = Color.FromArgb(70, 70, 70)
        };

        _cancelButton = new Button
        {
            Text = "Cancelar operacao",
            Width = 190,
            Height = 34,
            Anchor = AnchorStyles.None,
            UseVisualStyleBackColor = false,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(240, 240, 240),
            ForeColor = Color.FromArgb(50, 50, 50),
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        _cancelButton.FlatAppearance.BorderSize = 1;
        _cancelButton.FlatAppearance.BorderColor = Color.FromArgb(200, 200, 200);
        _cancelButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(220, 220, 220);
        _cancelButton.Click += (_, _) =>
        {
            Cancelled = true;
            _timer.Stop();
            Close();
        };

        layout.Controls.Add(_title, 0, 0);
        layout.Controls.Add(_countdown, 0, 1);
        layout.Controls.Add(new Panel { Dock = DockStyle.Fill, Height = 1 }, 0, 2);
        layout.Controls.Add(_cancelButton, 0, 3);
        Controls.Add(layout);

        _timer.Tick += (_, _) =>
        {
            _remaining--;
            _countdown.Text = GetCountdownText();
            if (_remaining <= 0)
            {
                _timer.Stop();
                Close();
            }
        };

        FormClosing += (_, e) =>
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                Cancelled = true;
            }
        };

        Shown += (_, _) => _timer.Start();
        FormClosed += (_, _) => _timer.Stop();
    }

    private string GetCountdownText()
    {
        var m = _remaining / 60;
        var s = _remaining % 60;
        return m > 0
            ? $"Tempo restante: {m}m {s:D2}s"
            : $"Tempo restante: {s}s";
    }
}
