using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Vortice.XInput;
using vJoyInterfaceWrap;

namespace ApexFilter
{
    public class ApexConfig
    {
        public float CurvaDirecao { get; set; } = 3.0f;
        public float SatDirecao { get; set; } = 0.85f;
        public bool EnableSatDirecao { get; set; } = false;

        public float CurvaFreio { get; set; } = 2.0f;
        public float SatFreio { get; set; } = 1.0f;
        public bool EnableSatFreio { get; set; } = false;

        public float CurvaAcel { get; set; } = 2.0f;
        public float SatAcel { get; set; } = 1.0f;
        public bool EnableSatAcel { get; set; } = false;

        public short MinDirecao { get; set; } = -32768;
        public short MaxDirecao { get; set; } = 32767;
        public byte MaxFreio { get; set; } = 255;
        public byte MaxAcelerador { get; set; } = 255;

        // Novos campos (retrocompatíveis: config antigo sem eles cai nos defaults abaixo)
        public float Deadzone { get; set; } = 0f;
        public float Suavizacao { get; set; } = 0.2f;
        public bool FilterActive { get; set; } = false;
        public float VelocidadeMaxMs { get; set; } = 120f; // ms mínimos p/ giro completo (centro→batente); 0 = sem limite
    }

    public class ApexForm : Form
    {
        // ==========================================
        // IMPORTAÇÃO DA DLL DO TECLADO DO WINDOWS
        // (Não usado mais - analógico direito voltou a ser eixo padrão)
        // ==========================================
        // [DllImport("user32.dll", SetLastError = true)]
        // private static extern void keybd_event(byte bVk, byte bScan, int dwFlags, int dwExtraInfo);

        // Teclas FANTASMA (F13-F16): não existem em teclados físicos, então nunca conflitam
        // com chat, Alt+Tab ou qualquer outro uso normal do teclado. Rebinde as ações
        // "Blackbox Próxima/Anterior" no iRacing para F13-F16 em vez de usar as setas reais.
        // (Não usado mais - analógico direito voltou a ser eixo padrão)
        // private const byte VK_F13 = 0x7C;
        // private const byte VK_F14 = 0x7D;
        // private const byte VK_F15 = 0x7E;
        // private const byte VK_F16 = 0x7F;
        // private const int KEYEVENTF_KEYUP = 0x0002;

        // Estado das teclas para não metralhar o comando e simular um aperto real
        // (Não usado mais - analógico direito voltou a ser eixo padrão)
        // private bool stateUp = false;
        // private bool stateDown = false;
        // private bool stateLeft = false;
        // private bool stateRight = false;
        // ==========================================

        private Label lblTitle = null!, lblStatus = null!;
        private Button btnCalibrate = null!, btnToggleFilter = null!, btnCalibratePedals = null!;
        private Panel barSteerRaw = null!, barSteerFiltered = null!;
        private Panel barBrakeRaw = null!, barBrakeFiltered = null!;
        private Panel barAccelRaw = null!, barAccelFiltered = null!;
        private NotifyIcon trayIcon = null!;
        private ContextMenuStrip trayMenu = null!;
        private Icon appIcon = null!;

        private TrackBar tbSteer = null!, tbBrake = null!, tbAccel = null!;
        private Label valSteer = null!, valBrake = null!, valAccel = null!;
        private TrackBar tbSatSteer = null!, tbSatBrake = null!, tbSatAccel = null!;
        private Label valSatSteer = null!, valSatBrake = null!, valSatAccel = null!;
        private CheckBox chkSatSteer = null!, chkSatBrake = null!, chkSatAccel = null!;

        // Preview ao vivo da curva de resposta de cada eixo
        private Panel graphSteer = null!, graphBrake = null!, graphAccel = null!;

        // Controles globais novos (deadzone, suavização e velocidade máxima de giro)
        private TrackBar tbDeadzone = null!, tbSuavizacao = null!, tbVelocidade = null!;
        private Label valDeadzone = null!, valSuavizacao = null!, valVelocidade = null!;

        private bool isRunning = false;
        private bool isCalibrating = false;
        private bool filterActive = false;
        private bool filterActiveCarregado = false; // valor lido do config, aplicado após o vJoy inicializar
        private bool controleConectado = false;
        private vJoy joystick = null!;
        private uint idVjoy = 1;

        // Debounce de auto-save: qualquer slider/checkbox mexido agenda um salvamento
        // ~600ms depois do último ajuste, sem gravar em disco a cada tick do slider.
        private System.Windows.Forms.Timer salvarDebounce = null!;

        // Caminho absoluto: independe do diretório de trabalho de onde o app é iniciado
        // (atalho de inicialização, tarefa agendada, "Executar como admin", etc.)
        private string configPath = Path.Combine(AppContext.BaseDirectory, "apex_config.json");

        private short minDirecao, maxDirecao;
        private byte maxFreio, maxAcelerador;
        private float curvaDirecao, curvaFreio, curvaAcel;
        private float satDirecao, satFreio, satAcel;
        private bool enableSatDirecao, enableSatFreio, enableSatAcel;
        private float deadzone = 0f;
        private float suavizacao = 0.2f;
        private float velocidadeMaxMs = 120f; // ms mínimos p/ giro completo (centro→batente); 0 = sem limite

        // Estado anterior filtrado, usado na suavização (EMA) para reduzir jitter do stick pequeno
        private float filXAnt = 0f, filBrakeAnt = 0f, filAccelAnt = 0f;

        // Estado do limitador de velocidade de giro (separado do EMA acima) — só se aplica à direção,
        // pedais continuam podendo ir a fundo instantaneamente (frenagem de emergência é assim mesmo)
        private float filXFinal = 0f;

        // Posição atual do físico (raw normalizado, mesmo domínio plotado no gráfico da curva),
        // usada para desenhar o marcador ao vivo em cima da curva de cada eixo.
        private float valorAtualSteer = 0f, valorAtualBrake = 0f, valorAtualAccel = 0f;

        private Color corFundo = Color.FromArgb(120, 15, 15);
        private Color corPreto = Color.FromArgb(25, 25, 25);
        private Color corBranco = Color.White;
        private Color corAtivo = Color.FromArgb(200, 200, 200);
        private Color corAviso = Color.FromArgb(255, 180, 60); // usado em status de erro/espera (contraste real sobre corFundo)

        public ApexForm()
        {
            CarregarConfiguracoes();
            ConstruirInterface();
            ConfigurarBandeja();

            this.FormClosing += ApexForm_FormClosing;
            this.Resize += ApexForm_Resize;

            InicializarVJoy();

            // Restaura o "modo atual" (filtro ativo/pausado) salvo da última sessão
            if (filterActiveCarregado && btnToggleFilter.Enabled) AlternarFiltro();

            IniciarThreadDeProcessamento();
        }

        private void CarregarConfiguracoes()
        {
            try
            {
                if (File.Exists(configPath))
                {
                    string json = File.ReadAllText(configPath);
                    var config = JsonSerializer.Deserialize<ApexConfig>(json);
                    if (config != null)
                    {
                        curvaDirecao = config.CurvaDirecao; satDirecao = config.SatDirecao; enableSatDirecao = config.EnableSatDirecao;
                        curvaFreio = config.CurvaFreio; satFreio = config.SatFreio; enableSatFreio = config.EnableSatFreio;
                        curvaAcel = config.CurvaAcel; satAcel = config.SatAcel; enableSatAcel = config.EnableSatAcel;
                        minDirecao = config.MinDirecao; maxDirecao = config.MaxDirecao;
                        maxFreio = config.MaxFreio; maxAcelerador = config.MaxAcelerador;
                        deadzone = config.Deadzone; suavizacao = config.Suavizacao;
                        filterActiveCarregado = config.FilterActive;
                        velocidadeMaxMs = config.VelocidadeMaxMs;
                        return;
                    }
                }
            }
            catch { }

            curvaDirecao = 3.0f; satDirecao = 0.85f; enableSatDirecao = false;
            curvaFreio = 2.0f; satFreio = 1.0f; enableSatFreio = false;
            curvaAcel = 2.0f; satAcel = 1.0f; enableSatAcel = false;
            minDirecao = -32768; maxDirecao = 32767;
            maxFreio = 255; maxAcelerador = 255;
            deadzone = 0f; suavizacao = 0.2f;
            filterActiveCarregado = false;
            velocidadeMaxMs = 120f;
        }

        private string FormatarVelocidade(int ms) => ms <= 0 ? "Sem limite" : ms + "ms";

        // Reinicia o timer de debounce a cada mexida em slider/checkbox: só grava em
        // disco ~600ms depois do último ajuste, evitando gravação a cada tick do drag.
        private void AgendarSalvamento()
        {
            salvarDebounce.Stop();
            salvarDebounce.Start();
        }

        private void SalvarConfiguracoes()
        {
            try
            {
                var config = new ApexConfig
                {
                    CurvaDirecao = curvaDirecao,
                    SatDirecao = satDirecao,
                    EnableSatDirecao = enableSatDirecao,
                    CurvaFreio = curvaFreio,
                    SatFreio = satFreio,
                    EnableSatFreio = enableSatFreio,
                    CurvaAcel = curvaAcel,
                    SatAcel = satAcel,
                    EnableSatAcel = enableSatAcel,
                    MinDirecao = minDirecao,
                    MaxDirecao = maxDirecao,
                    MaxFreio = maxFreio,
                    MaxAcelerador = maxAcelerador,
                    Deadzone = deadzone,
                    Suavizacao = suavizacao,
                    FilterActive = filterActive,
                    VelocidadeMaxMs = velocidadeMaxMs
                };
                File.WriteAllText(configPath, JsonSerializer.Serialize(config));
            }
            catch { }
        }

        private void ConstruirInterface()
        {
            this.Text = "Sinister Filter - Precision System";
            this.Size = new Size(590, 820);
            this.BackColor = corFundo;
            this.ForeColor = corBranco;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;

            appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath)!;
            this.Icon = appIcon;

            salvarDebounce = new System.Windows.Forms.Timer { Interval = 600 };
            salvarDebounce.Tick += (s, e) => { salvarDebounce.Stop(); SalvarConfiguracoes(); };

            lblTitle = new Label { Text = "SINISTER RACE TEAM", Font = new Font("Segoe UI", 16, FontStyle.Bold), ForeColor = corBranco, AutoSize = true, Location = new Point(20, 20) };
            this.Controls.Add(lblTitle);

            lblStatus = new Label { Text = "Status: Iniciando...", Font = new Font("Segoe UI", 10), AutoSize = true, Location = new Point(20, 55), ForeColor = corBranco };
            this.Controls.Add(lblStatus);

            btnCalibrate = CriarBotao("Calibrar Controle", 20, 90, corPreto);
            btnCalibrate.Click += (s, e) => IniciarCalibracao();
            this.Controls.Add(btnCalibrate);

            btnToggleFilter = CriarBotao("Ativar Filtro vJoy", 215, 90, corPreto);
            btnToggleFilter.Click += (s, e) => AlternarFiltro();
            this.Controls.Add(btnToggleFilter);

            btnCalibratePedals = CriarBotao("Calibrar Pedais", 400, 90, corPreto);
            btnCalibratePedals.Click += (s, e) => CalibrarPedais();
            this.Controls.Add(btnCalibratePedals);

            // ---------- Controles globais: Deadzone e Suavização ----------
            this.Controls.Add(new Label { Text = "Deadzone Central:", Location = new Point(20, 140), AutoSize = true, ForeColor = Color.LightGray });
            valDeadzone = new Label { Text = (deadzone * 100).ToString("0") + "%", Location = new Point(350, 140), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = corBranco };
            tbDeadzone = CriarSlider(170, 138, 160, 0, 30, (int)(deadzone * 100));
            tbDeadzone.Scroll += (s, e) =>
            {
                deadzone = tbDeadzone.Value / 100f;
                valDeadzone.Text = tbDeadzone.Value + "%";
                graphSteer.Invalidate(); graphBrake.Invalidate(); graphAccel.Invalidate();
                AgendarSalvamento();
            };
            this.Controls.Add(valDeadzone);
            this.Controls.Add(tbDeadzone);

            this.Controls.Add(new Label { Text = "Suavização (Anti-Jitter):", Location = new Point(20, 175), AutoSize = true, ForeColor = Color.LightGray });
            valSuavizacao = new Label { Text = (suavizacao * 100).ToString("0") + "%", Location = new Point(350, 175), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = corBranco };
            tbSuavizacao = CriarSlider(220, 173, 110, 0, 90, (int)(suavizacao * 100));
            tbSuavizacao.Scroll += (s, e) =>
            {
                suavizacao = tbSuavizacao.Value / 100f;
                valSuavizacao.Text = tbSuavizacao.Value + "%";
                AgendarSalvamento();
            };
            this.Controls.Add(valSuavizacao);
            this.Controls.Add(tbSuavizacao);

            this.Controls.Add(new Label { Text = "Velocidade Máx. de Giro:", Location = new Point(20, 210), AutoSize = true, ForeColor = Color.LightGray });
            valVelocidade = new Label { Text = FormatarVelocidade((int)velocidadeMaxMs), Location = new Point(350, 210), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = corBranco };
            tbVelocidade = CriarSlider(190, 208, 140, 0, 400, (int)velocidadeMaxMs, 40);
            tbVelocidade.Scroll += (s, e) =>
            {
                velocidadeMaxMs = tbVelocidade.Value;
                valVelocidade.Text = FormatarVelocidade(tbVelocidade.Value);
                AgendarSalvamento();
            };
            this.Controls.Add(valVelocidade);
            this.Controls.Add(tbVelocidade);

            // ---------- Blocos por eixo (com preview de curva ao lado) ----------
            CriarBlocoControle("DIREÇÃO (BMW M4 GT3)", 270, out barSteerRaw, out barSteerFiltered, out tbSteer, out valSteer, curvaDirecao, out tbSatSteer, out valSatSteer, satDirecao, out chkSatSteer, enableSatDirecao);
            graphSteer = CriarGrafico(410, 270, () => curvaDirecao, () => satDirecao, () => enableSatDirecao, () => valorAtualSteer, true);
            tbSteer.Scroll += (s, e) => { curvaDirecao = tbSteer.Value / 10f; valSteer.Text = curvaDirecao.ToString("F1"); graphSteer.Invalidate(); AgendarSalvamento(); };
            tbSatSteer.Scroll += (s, e) => { satDirecao = tbSatSteer.Value / 100f; valSatSteer.Text = tbSatSteer.Value.ToString() + "%"; graphSteer.Invalidate(); AgendarSalvamento(); };
            chkSatSteer.CheckedChanged += (s, e) => { enableSatDirecao = chkSatSteer.Checked; tbSatSteer.Enabled = enableSatDirecao; graphSteer.Invalidate(); AgendarSalvamento(); };
            tbSatSteer.Enabled = enableSatDirecao;

            CriarBlocoControle("FREIO (Trailbraking)", 440, out barBrakeRaw, out barBrakeFiltered, out tbBrake, out valBrake, curvaFreio, out tbSatBrake, out valSatBrake, satFreio, out chkSatBrake, enableSatFreio);
            graphBrake = CriarGrafico(410, 440, () => curvaFreio, () => satFreio, () => enableSatFreio, () => valorAtualBrake, false);
            tbBrake.Scroll += (s, e) => { curvaFreio = tbBrake.Value / 10f; valBrake.Text = curvaFreio.ToString("F1"); graphBrake.Invalidate(); AgendarSalvamento(); };
            tbSatBrake.Scroll += (s, e) => { satFreio = tbSatBrake.Value / 100f; valSatBrake.Text = tbSatBrake.Value.ToString() + "%"; graphBrake.Invalidate(); AgendarSalvamento(); };
            chkSatBrake.CheckedChanged += (s, e) => { enableSatFreio = chkSatBrake.Checked; tbSatBrake.Enabled = enableSatFreio; graphBrake.Invalidate(); AgendarSalvamento(); };
            tbSatBrake.Enabled = enableSatFreio;

            CriarBlocoControle("ACELERADOR (Tração)", 610, out barAccelRaw, out barAccelFiltered, out tbAccel, out valAccel, curvaAcel, out tbSatAccel, out valSatAccel, satAcel, out chkSatAccel, enableSatAcel);
            graphAccel = CriarGrafico(410, 610, () => curvaAcel, () => satAcel, () => enableSatAcel, () => valorAtualAccel, false);
            tbAccel.Scroll += (s, e) => { curvaAcel = tbAccel.Value / 10f; valAccel.Text = curvaAcel.ToString("F1"); graphAccel.Invalidate(); AgendarSalvamento(); };
            tbSatAccel.Scroll += (s, e) => { satAcel = tbSatAccel.Value / 100f; valSatAccel.Text = tbSatAccel.Value.ToString() + "%"; graphAccel.Invalidate(); AgendarSalvamento(); };
            chkSatAccel.CheckedChanged += (s, e) => { enableSatAcel = chkSatAccel.Checked; tbSatAccel.Enabled = enableSatAcel; graphAccel.Invalidate(); AgendarSalvamento(); };
            tbSatAccel.Enabled = enableSatAcel;
        }

        private void CriarBlocoControle(string titulo, int y, out Panel pnlRaw, out Panel pnlFiltro,
            out TrackBar tbCurva, out Label lblCurva, float valCurva,
            out TrackBar tbSat, out Label lblSat, float valSat,
            out CheckBox chkSat, bool valEnableSat)
        {
            this.Controls.Add(new Label { Text = titulo, Location = new Point(20, y), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = corBranco });
            pnlRaw = CriarBarra(y + 25, "Físico", Color.FromArgb(80, 80, 80));
            pnlFiltro = CriarBarra(y + 40, "Filtro", corBranco);

            this.Controls.Add(new Label { Text = "Curva (Suavidade):", Location = new Point(20, y + 65), AutoSize = true, ForeColor = Color.LightGray });
            lblCurva = new Label { Text = valCurva.ToString("F1"), Location = new Point(350, y + 65), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = corBranco };
            tbCurva = CriarSlider(130, y + 63, 150, 10, 150, Math.Clamp((int)(valCurva * 10), 10, 150), 10);
            this.Controls.Add(lblCurva);
            this.Controls.Add(tbCurva);

            this.Controls.Add(new Label { Text = "Saturação:", Location = new Point(20, y + 105), AutoSize = true, ForeColor = Color.LightGray });

            chkSat = new CheckBox { Text = "Ativar", Location = new Point(90, y + 104), AutoSize = true, Checked = valEnableSat, ForeColor = corBranco, Cursor = Cursors.Hand };
            this.Controls.Add(chkSat);

            lblSat = new Label { Text = (valSat * 100).ToString("0") + "%", Location = new Point(350, y + 105), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = corBranco };
            tbSat = CriarSlider(160, y + 103, 120, 40, 100, (int)(valSat * 100));
            this.Controls.Add(lblSat);
            this.Controls.Add(tbSat);
        }

        private TrackBar CriarSlider(int x, int y, int width, int min, int max, int atual, int tickFreq = 5)
        {
            return new TrackBar { Location = new Point(x, y), Size = new Size(width, 45), Minimum = min, Maximum = max, Value = atual, TickFrequency = tickFreq, AutoSize = false };
        }

        // ---------- Preview ao vivo da curva de resposta ----------
        // Desenha exatamente a mesma função (AplicarCurva) usada em tempo real no processamento,
        // então o gráfico reflete com precisão o que o filtro está fazendo.
        private void DesenharCurva(Graphics g, Rectangle area, float curva, float sat, bool usarSat, bool hasNegative, float valorAtual)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var fundo = new SolidBrush(corPreto);
            g.FillRectangle(fundo, area);
            using var penBorda = new Pen(Color.FromArgb(70, 70, 70));
            g.DrawRectangle(penBorda, area.Left, area.Top, area.Width - 1, area.Height - 1);

            using var penCurva = new Pen(corAtivo, 2);
            const int passos = 60;
            PointF? anterior = null;
            for (int i = 0; i <= passos; i++)
            {
                float x = hasNegative ? -1f + 2f * i / passos : (float)i / passos;
                float y = AplicarCurva(x, curva, deadzone, sat, usarSat, hasNegative);

                float xNorm = hasNegative ? (x + 1f) / 2f : x;
                float yNorm = hasNegative ? (y + 1f) / 2f : y;

                var ponto = new PointF(area.Left + xNorm * area.Width, area.Bottom - yNorm * area.Height);
                if (anterior.HasValue) g.DrawLine(penCurva, anterior.Value, ponto);
                anterior = ponto;
            }

            // Marcador ao vivo: onde o físico está agora, já na altura de saída correspondente
            float valorSaida = AplicarCurva(valorAtual, curva, deadzone, sat, usarSat, hasNegative);
            float mxNorm = Math.Clamp(hasNegative ? (valorAtual + 1f) / 2f : valorAtual, 0f, 1f);
            float myNorm = Math.Clamp(hasNegative ? (valorSaida + 1f) / 2f : valorSaida, 0f, 1f);
            var marcador = new PointF(area.Left + mxNorm * area.Width, area.Bottom - myNorm * area.Height);

            using (var penGuia = new Pen(Color.FromArgb(90, corAviso)) { DashStyle = DashStyle.Dot })
            {
                g.DrawLine(penGuia, marcador.X, area.Top, marcador.X, area.Bottom);
                g.DrawLine(penGuia, area.Left, marcador.Y, area.Right, marcador.Y);
            }

            using var pincelMarcador = new SolidBrush(corAviso);
            using var penMarcadorBorda = new Pen(corBranco, 1);
            const float raio = 4f;
            g.FillEllipse(pincelMarcador, marcador.X - raio, marcador.Y - raio, raio * 2, raio * 2);
            g.DrawEllipse(penMarcadorBorda, marcador.X - raio, marcador.Y - raio, raio * 2, raio * 2);
        }

        private Panel CriarGrafico(int x, int y, Func<float> getCurva, Func<float> getSat, Func<bool> getEnableSat, Func<float> getValorAtual, bool hasNegative)
        {
            var panel = new Panel { Location = new Point(x, y), Size = new Size(150, 110), BackColor = corPreto };
            panel.Paint += (s, e) => DesenharCurva(e.Graphics, panel.ClientRectangle, getCurva(), getSat(), getEnableSat(), hasNegative, getValorAtual());
            this.Controls.Add(panel);
            return panel;
        }

        private void ConfigurarBandeja()
        {
            trayMenu = new ContextMenuStrip();
            var mnuAbrir = new ToolStripMenuItem("Abrir Sinister Filter");
            mnuAbrir.Click += (s, e) => RestaurarJanela();

            var mnuStatus = new ToolStripMenuItem("Status: Rodando");
            mnuStatus.Enabled = false;

            var mnuReconectar = new ToolStripMenuItem("Reconectar vJoy/Controle");
            mnuReconectar.Click += (s, e) => Reconectar();

            var mnuSair = new ToolStripMenuItem("Sair do Sistema");
            mnuSair.Click += (s, e) => { trayIcon.Visible = false; this.Close(); };

            trayMenu.Items.Add(mnuAbrir);
            trayMenu.Items.Add(mnuStatus);
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add(mnuReconectar);
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add(mnuSair);

            trayIcon = new NotifyIcon { Icon = appIcon, ContextMenuStrip = trayMenu, Text = "Sinister Filter", Visible = true };
            trayIcon.MouseDoubleClick += (s, e) => { if (e.Button == MouseButtons.Left) RestaurarJanela(); };
        }

        // Força uma reconexão manual: solta e readquire o dispositivo vJoy do zero (útil se
        // o driver "engasgou" ou outro processo segurou o ID por um instante) e reseta o
        // estado de conexão pra thread de fundo reavaliar e reportar o GameSir do zero também.
        private void Reconectar()
        {
            try { joystick?.RelinquishVJD(idVjoy); } catch { }
            InicializarVJoy();
            controleConectado = false;
            AtualizarStatus("Reconectado manualmente.", corBranco);
        }

        private void ApexForm_Resize(object? sender, EventArgs e)
        {
            if (this.WindowState == FormWindowState.Minimized)
            {
                this.Hide();
                trayIcon.ShowBalloonTip(2000, "Sinister Filter", "Rodando em segundo plano.", ToolTipIcon.Info);
            }
        }

        private void RestaurarJanela()
        {
            this.Show();
            this.WindowState = FormWindowState.Normal;
            this.Activate();
            this.Focus();
        }

        private void InicializarVJoy()
        {
            joystick = new vJoy();
            if (!joystick.vJoyEnabled() || !joystick.AcquireVJD(idVjoy))
            {
                AtualizarStatus("Erro: vJoy não instalado ou ID 1 em uso.", corAviso);
                btnToggleFilter.Enabled = false;
            }
            else
            {
                joystick.ResetVJD(idVjoy);
                AtualizarStatus("vJoy Conectado. Aguardando GameSir...", corBranco);
            }
        }

        // Chama this.Invoke com proteção contra o form já ter sido fechado/disposed
        // (evita a exceção "invisível" clássica quando a thread de fundo ainda está
        // rodando no instante em que a janela fecha).
        private void ExecutarNaUI(Action acao)
        {
            if (!isRunning || this.IsDisposed || !this.IsHandleCreated) return;
            try { this.Invoke(acao); }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
        }

        private void IniciarThreadDeProcessamento()
        {
            isRunning = true;
            Task.Run(() =>
            {
                int loopCount = 0;
                while (isRunning)
                {
                    // Varre os 4 slots XInput em vez de travar no slot 0: se algum outro
                    // dispositivo XInput estiver conectado antes do GameSir, ele ainda é detectado.
                    bool isConnected = false;
                    State state = default;
                    for (uint slot = 0; slot < 4; slot++)
                    {
                        if (XInput.GetState(slot, out state)) { isConnected = true; break; }
                    }

                    if (isConnected != controleConectado)
                    {
                        controleConectado = isConnected;
                        ExecutarNaUI(() =>
                        {
                            if (controleConectado) AtualizarStatus("GameSir Conectado e Ativo.", corBranco);
                            else AtualizarStatus("Aguardando Controle GameSir...", corAviso);
                        });
                    }

                    if (isConnected) ProcessarControle(state, loopCount);

                    loopCount++;
                    Thread.Sleep(16);
                }
            });
        }

        private void ProcessarControle(State state, int loopCount)
        {
            short rawX = state.Gamepad.LeftThumbX;
            byte rawL = state.Gamepad.LeftTrigger;  // Gatilho esquerdo = Freio
            byte rawR = state.Gamepad.RightTrigger; // Gatilho direito = Acelerador

            if (isCalibrating)
            {
                if (rawX < minDirecao) minDirecao = rawX;
                if (rawX > maxDirecao) maxDirecao = rawX;
                if (rawL > maxFreio) maxFreio = rawL;
                if (rawR > maxAcelerador) maxAcelerador = rawR;
            }

            float normX = 0f;
            if (rawX < 0 && minDirecao < 0) normX = (float)rawX / Math.Abs((float)minDirecao);
            else if (rawX > 0 && maxDirecao > 0) normX = (float)rawX / maxDirecao;
            normX = Math.Clamp(normX, -1f, 1f);

            // Tratamento independente dos gatilhos para evitar interferência
            // LeftTrigger (LT) = Freio, RightTrigger (RT) = Acelerador
            float normBrake = maxFreio > 0 ? (float)rawL / maxFreio : 0f;
            normBrake = Math.Clamp(normBrake, 0f, 1f);

            float normAccel = maxAcelerador > 0 ? (float)rawR / maxAcelerador : 0f;
            normAccel = Math.Clamp(normAccel, 0f, 1f);

            // Verificação de segurança: garante que os gatilhos sejam independentes
            // Não deve haver anulação mútua entre acelerador e freio
            // Se ambos estiverem acima de deadzone, ambos devem ser enviados
            
            // Debug: Mostrar valores brutos para identificar problemas
            if (loopCount % 60 == 0) // A cada ~1 segundo
            {
                ExecutarNaUI(() =>
                {
                    AtualizarStatus($"LT(Freio): {rawL}/{maxFreio} ({normBrake:P0}) | RT(Acel): {rawR}/{maxAcelerador} ({normAccel:P0})", corBranco);
                });
            }

            // Guarda a posição atual do físico para o marcador ao vivo nos gráficos de curva
            valorAtualSteer = normX;
            valorAtualBrake = normBrake;
            valorAtualAccel = normAccel;

            float filX = AplicarCurva(normX, curvaDirecao, deadzone, satDirecao, enableSatDirecao, true);
            float filBrake = AplicarCurva(normBrake, curvaFreio, deadzone, satFreio, enableSatFreio, false);
            float filAccel = AplicarCurva(normAccel, curvaAcel, deadzone, satAcel, enableSatAcel, false);

            // Suavização (EMA): reduz o jitter que a curva amplifica perto do centro,
            // já que o stick do GameSir tem um curso físico bem menor que o de uma G29.
            filX = filXAnt + (filX - filXAnt) * (1f - suavizacao);
            filBrake = filBrakeAnt + (filBrake - filBrakeAnt) * (1f - suavizacao);
            filAccel = filAccelAnt + (filAccel - filAccelAnt) * (1f - suavizacao);
            filXAnt = filX; filBrakeAnt = filBrake; filAccelAnt = filAccel;

            // Limitador de velocidade de giro: mesmo que o stick físico bata de encosto a
            // encosto em poucos ms (curso curto, sem inércia real), a SAÍDA não pode virar
            // mais rápido que "velocidadeMaxMs" para ir de centro a 100%. Só na direção —
            // pedal continua indo a fundo instantaneamente (frenagem de emergência é assim).
            if (velocidadeMaxMs > 0f)
            {
                float maxDeltaPorFrame = 16f / velocidadeMaxMs;
                float delta = Math.Clamp(filX - filXFinal, -maxDeltaPorFrame, maxDeltaPorFrame);
                filXFinal += delta;
            }
            else
            {
                filXFinal = filX;
            }
            filX = filXFinal;

            if (filterActive)
            {
                if (joystick != null)
                {
                    const float MAX_VJ = 32767.0f;
                    
                    // Direção (eixo X)
                    joystick.SetAxis((int)(((filX + 1f) / 2f) * MAX_VJ), idVjoy, HID_USAGES.HID_USAGE_X);
                    
                    // Pedais: RT = Acelerador (eixo Y), LT = Freio (eixo Z) - completamente independentes
                    // Importante: Enviar ambos sempre, mesmo que um seja 0
                    joystick.SetAxis((int)(filAccel * MAX_VJ), idVjoy, HID_USAGES.HID_USAGE_Y);
                    joystick.SetAxis((int)(filBrake * MAX_VJ), idVjoy, HID_USAGES.HID_USAGE_Z);

                    // Analógico direito como eixo padrão (Rx e Ry)
                    short rightX = state.Gamepad.RightThumbX;
                    short rightY = state.Gamepad.RightThumbY;

                    // Normaliza o analógico direito (-32768 a 32767) para (0 a 32767)
                    float normRightX = (rightX + 32768f) / 65535f * MAX_VJ;
                    float normRightY = (rightY + 32768f) / 65535f * MAX_VJ;

                    joystick.SetAxis((int)normRightX, idVjoy, HID_USAGES.HID_USAGE_RX);
                    joystick.SetAxis((int)normRightY, idVjoy, HID_USAGES.HID_USAGE_RY);
                }
            }

            if (loopCount % 3 == 0)
            {
                ExecutarNaUI(() =>
                {
                    AtualizarBarraDirecao(barSteerRaw, normX);
                    AtualizarBarraDirecao(barSteerFiltered, filX);
                    AtualizarBarraGatilho(barBrakeRaw, normBrake);
                    AtualizarBarraGatilho(barBrakeFiltered, filBrake);
                    AtualizarBarraGatilho(barAccelRaw, normAccel);
                    AtualizarBarraGatilho(barAccelFiltered, filAccel);
                    graphSteer.Invalidate();
                    graphBrake.Invalidate();
                    graphAccel.Invalidate();
                });
            }
        }

        private float AplicarCurva(float val, float pow, float dz, float sat, bool usarSaturacao, bool hasNegative)
        {
            float abs = Math.Abs(val);
            if (abs < dz) return 0f;

            float limiteMaximo = usarSaturacao ? sat : 1.0f;
            if (abs >= limiteMaximo) return hasNegative ? 1.0f * Math.Sign(val) : 1.0f;

            float intervaloAtivo = limiteMaximo - dz;
            if (intervaloAtivo <= 0) return 0f;

            float adj = (abs - dz) / intervaloAtivo;
            adj = Math.Clamp(adj, 0f, 1f);

            float res = (float)Math.Pow(adj, pow);
            return hasNegative ? res * Math.Sign(val) : res;
        }

        private void IniciarCalibracao()
        {
            if (!isCalibrating)
            {
                isCalibrating = true;
                minDirecao = 0; maxDirecao = 0; maxFreio = 0; maxAcelerador = 0;
                btnCalibrate.Text = "Salvar Calibração";
                btnCalibrate.ForeColor = Color.Orange;
                AtualizarStatus("Gire tudo e aperte os gatilhos...", corBranco);
            }
            else
            {
                isCalibrating = false;
                btnCalibrate.Text = "Calibrar Controle";
                btnCalibrate.ForeColor = corBranco;
                SalvarConfiguracoes();
                AtualizarStatus("Calibração Salva!", corAtivo);
            }
        }

        private void CalibrarPedais()
        {
            // Recalibra apenas os pedais para garantir funcionamento independente
            maxFreio = 255;
            maxAcelerador = 255;
            SalvarConfiguracoes();
            AtualizarStatus("Pedais recalibrados para valores padrão!", corAtivo);
        }

        private void AlternarFiltro()
        {
            filterActive = !filterActive;
            btnToggleFilter.Text = filterActive ? "Desativar Filtro" : "Ativar Filtro vJoy";
            btnToggleFilter.ForeColor = filterActive ? corFundo : corBranco;
            btnToggleFilter.BackColor = filterActive ? corBranco : corPreto;
            AtualizarStatus(filterActive ? "Filtro ATIVO e enviando para o vJoy" : "Filtro Pausado.", filterActive ? corAtivo : corAviso);

            SalvarConfiguracoes();
        }

        private void AtualizarStatus(string texto, Color cor)
        {
            lblStatus.Text = $"Status: {texto}";
            lblStatus.ForeColor = cor;
            if (trayMenu != null && trayMenu.Items.Count > 1) trayMenu.Items[1].Text = $"Status: {texto}";
        }

        private Button CriarBotao(string text, int x, int y, Color corFundoBtn)
        {
            var btn = new Button { Text = text, Location = new Point(x, y), Size = new Size(185, 40), FlatStyle = FlatStyle.Flat, BackColor = corFundoBtn, ForeColor = corBranco, Font = new Font("Segoe UI", 9, FontStyle.Bold), Cursor = Cursors.Hand };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private Panel CriarBarra(int y, string labelText, Color color)
        {
            this.Controls.Add(new Label { Text = labelText, Location = new Point(20, y), Size = new Size(50, 15), ForeColor = Color.LightGray });
            var bg = new Panel { Location = new Point(70, y), Size = new Size(320, 10), BackColor = corPreto };
            var fill = new Panel { Size = new Size(0, 10), BackColor = color };
            bg.Controls.Add(fill);
            this.Controls.Add(bg);
            return fill;
        }

        private void AtualizarBarraDirecao(Panel fill, float valor)
        {
            int px = (int)(Math.Abs(valor) * 160);
            fill.Width = px;
            fill.Left = valor < 0 ? 160 - px : 160;
        }

        private void AtualizarBarraGatilho(Panel fill, float valor)
        {
            fill.Width = (int)(valor * 320);
            fill.Left = 0;
        }

        private void ApexForm_FormClosing(object? sender, FormClosingEventArgs e)
        {
            isRunning = false;
            salvarDebounce?.Stop();
            salvarDebounce?.Dispose();
            SalvarConfiguracoes();
            if (trayIcon != null) { trayIcon.Visible = false; trayIcon.Dispose(); }
            if (joystick != null) joystick.RelinquishVJD(idVjoy);
            appIcon?.Dispose();
        }
    }
}
