using System.Drawing;
using System.Net;
using System.Net.Sockets;
using System.Windows.Forms;

namespace DashSinister.Server;

public class ServidorUI : Form
{
    private readonly Label _lblStatus;
    private readonly TextBox _txtLog;
    private readonly Button _btnIniciar;
    private readonly Button _btnParar;
    private readonly Label _lblInfo;
    private readonly NotifyIcon _trayIcon;
    private bool _saindoDeVerdade;

    public event EventHandler? OnIniciarClick;
    public event EventHandler? OnPararClick;

    public ServidorUI()
    {
        Text = "Sinister Dashboard Server";
        Size = new Size(640, 520);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = Color.FromArgb(5, 5, 5);

        // Ícone puxado direto do próprio .exe (definido via <ApplicationIcon> no .csproj) -
        // não depende de nenhum arquivo .ico solto do lado, funciona onde quer que o exe esteja.
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        var panelStatus = new Panel
        {
            Dock = DockStyle.Top,
            Height = 80,
            BackColor = Color.FromArgb(10, 10, 10)
        };

        var lblTitulo = new Label
        {
            Text = "SINISTER DASHBOARD SERVER",
            Font = new Font("Arial", 16, FontStyle.Bold),
            ForeColor = Color.FromArgb(204, 0, 0),
            AutoSize = true,
            Location = new Point(20, 15)
        };

        _lblStatus = new Label
        {
            Text = "Aguardando iniciar...",
            Font = new Font("Arial", 12),
            ForeColor = Color.Yellow,
            AutoSize = true,
            Location = new Point(20, 45)
        };

        panelStatus.Controls.Add(lblTitulo);
        panelStatus.Controls.Add(_lblStatus);

        _btnIniciar = new Button
        {
            Text = "INICIAR",
            Size = new Size(120, 40),
            Location = new Point(20, 100),
            BackColor = Color.FromArgb(0, 204, 68),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Arial", 10, FontStyle.Bold)
        };
        _btnIniciar.FlatAppearance.BorderSize = 0;
        _btnIniciar.Click += (_, _) =>
        {
            _btnIniciar.Enabled = false;
            _btnParar.Enabled = true;
            OnIniciarClick?.Invoke(this, EventArgs.Empty);
        };

        _btnParar = new Button
        {
            Text = "PARAR",
            Size = new Size(120, 40),
            Location = new Point(150, 100),
            BackColor = Color.FromArgb(204, 0, 0),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Arial", 10, FontStyle.Bold),
            Enabled = false
        };
        _btnParar.FlatAppearance.BorderSize = 0;
        _btnParar.Click += (_, _) =>
        {
            _btnIniciar.Enabled = true;
            _btnParar.Enabled = false;
            OnPararClick?.Invoke(this, EventArgs.Empty);
        };

        var lblLogTitulo = new Label
        {
            Text = "LOG:",
            Font = new Font("Arial", 10, FontStyle.Bold),
            ForeColor = Color.White,
            Location = new Point(20, 160),
            AutoSize = true
        };

        _txtLog = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Location = new Point(20, 185),
            Size = new Size(580, 250),
            BackColor = Color.FromArgb(20, 20, 20),
            ForeColor = Color.FromArgb(200, 200, 200),
            Font = new Font("Consolas", 9),
            BorderStyle = BorderStyle.FixedSingle
        };

        _lblInfo = new Label
        {
            Text = $"Porta {Config.WebSocketPort} | {ListLocalIpv4()}",
            Font = new Font("Arial", 8),
            ForeColor = Color.FromArgb(160, 160, 160),
            AutoSize = true,
            Location = new Point(280, 112)
        };

        Controls.Add(panelStatus);
        Controls.Add(_btnIniciar);
        Controls.Add(_btnParar);
        Controls.Add(lblLogTitulo);
        Controls.Add(_txtLog);
        Controls.Add(_lblInfo);

        // --- Bandeja do sistema (perto do relógio) ---
        var trayMenu = new ContextMenuStrip();
        trayMenu.Items.Add("Status", null, (_, _) => MostrarJanela());
        trayMenu.Items.Add("Recarregar", null, (_, _) => Recarregar());
        trayMenu.Items.Add(new ToolStripSeparator());
        trayMenu.Items.Add("Sair", null, (_, _) => SairDeVerdade());

        _trayIcon = new NotifyIcon
        {
            Icon = Icon,
            Text = "Sinister Dashboard Server",
            ContextMenuStrip = trayMenu,
            Visible = true
        };
        _trayIcon.DoubleClick += (_, _) => MostrarJanela();

        // Fechar pelo X só minimiza pra bandeja - só sai de verdade pelo menu da bandeja.
        FormClosing += (_, e) =>
        {
            if (!_saindoDeVerdade)
            {
                e.Cancel = true;
                Hide();
            }
        };
    }

    private void MostrarJanela()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    private void Recarregar()
    {
        LogComando("Recarregando (bandeja)...");
        _btnParar.Enabled = false;
        _btnIniciar.Enabled = false;
        OnPararClick?.Invoke(this, EventArgs.Empty);
        OnIniciarClick?.Invoke(this, EventArgs.Empty);
        _btnParar.Enabled = true;
    }

    private void SairDeVerdade()
    {
        _saindoDeVerdade = true;
        _trayIcon.Visible = false;
        OnPararClick?.Invoke(this, EventArgs.Empty);
        Application.Exit();
    }

    public void AtualizarStatus(string mensagem, Color cor)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => AtualizarStatus(mensagem, cor));
            return;
        }
        _lblStatus.Text = mensagem;
        _lblStatus.ForeColor = cor;
    }

    public void LogComando(string comando)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => LogComando(comando));
            return;
        }
        _txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {comando}{Environment.NewLine}");
        _txtLog.ScrollToCaret();
    }

    public static string ListLocalIpv4()
    {
        try
        {
            var ips = Dns.GetHostEntry(Dns.GetHostName()).AddressList
                .Where(a => a.AddressFamily == AddressFamily.InterNetwork)
                .Select(a => a.ToString())
                .Where(s => !s.StartsWith("127."))
                .ToArray();
            return ips.Length == 0 ? "IP local não encontrado" : "IP: " + string.Join("  ", ips);
        }
        catch
        {
            return "IP local indisponível";
        }
    }
}
