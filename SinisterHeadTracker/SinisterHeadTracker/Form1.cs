using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using SinisterHeadTracker.Core;

namespace SinisterHeadTracker
{
    /// <summary>
    /// Tela principal. Motor único: o opentrack oficial (NeuralNet Tracker +
    /// NaturalMovement), rodando escondido com a nossa interface por cima.
    ///
    /// Estados:
    ///  - PARADO: escolhe as opções; botões INICIAR e AJUSTAR CÂMERA.
    ///  - AJUSTE: a janela do opentrack aparece inteira dentro do nosso app pra
    ///    alinhar a câmera. SALVAR AJUSTE salva e volta pro PARADO.
    ///  - RODANDO: opentrack escondido, radar mostra a pose e ela vai pro jogo.
    ///
    /// Fechar (X) ou minimizar manda pra bandeja (com aviso). Sair de vez:
    /// botão SAIR DO PROGRAMA ou bandeja > Fechar.
    /// Pode iniciar com o Windows (fica na bandeja) e aparece sozinho, com aviso,
    /// quando o iRacing abre.
    /// </summary>
    public partial class Form1 : Form
    {
        private enum RunMode { Idle, Adjust, Running }

        private static readonly Color Brand = Color.FromArgb(229, 9, 20);
        private static readonly Color PanelBg = Color.FromArgb(28, 28, 28);
        private static readonly Color ButtonBg = Color.FromArgb(45, 45, 45);
        private static readonly Color SaveGreen = Color.FromArgb(39, 174, 96);
        private static readonly Color Warn = Color.FromArgb(241, 196, 15);

        private readonly AppSettings _settings = AppSettings.Load();
        private readonly OpenTrackEmbedder _openTrack = new OpenTrackEmbedder();
        private readonly FreeTrackSharedMemReader _poseReader = new FreeTrackSharedMemReader();
        private readonly IRacingWatcher _iracing = new IRacingWatcher();
        private System.Windows.Forms.Timer? _pollTimer;
        private uint _lastDataId;
        private DateTime _lastDataChange = DateTime.MinValue;
        private bool _live;
        private RunMode _mode = RunMode.Idle;

        // bandeja / janela
        private readonly bool _startInTray;
        private bool _allowVisible;
        private bool _reallyExit;
        private NotifyIcon _tray = null!;
        private ToolStripMenuItem _miOpen = null!, _miStatus = null!, _miStartStop = null!,
                                  _miCenter = null!, _miRestart = null!, _miExit = null!;

        // tela
        private Panel _panelControls = null!;
        private Panel _panelOpenTrackHost = null!;
        private Panel _panelHidden = null!;
        private Panel _banner = null!;
        private Label _bannerText = null!;
        private Button _bannerButton = null!;
        private HeadPoseGauge _gauge = null!;
        private Button _btnMain = null!;
        private Button _btnAdjust = null!;
        private Button _btnCalibrate = null!;
        private Label _lblHint = null!;
        private CheckBox _chkInvertYaw = null!;
        private CheckBox _chkInvertPitch = null!;
        private CheckBox _chkLockPitch = null!;
        private CheckBox _chkLockRoll = null!;
        private CheckBox _chkAdjustOnStartup = null!;
        private CheckBox _chkStartWithWindows = null!;
        private TrackBar _trackSens = null!;
        private TrackBar _trackDeadzone = null!;
        private Label _lblSens = null!;
        private Label _lblDeadzone = null!;
        private readonly System.Windows.Forms.Timer _applyTimer = new System.Windows.Forms.Timer { Interval = 800 };
        private bool _uiReady;
        private Label _lblTelemetry = null!;

        public Form1(bool startInTray = false)
        {
            _startInTray = startInTray;
            _allowVisible = !startInTray;

            InitializeComponentCustom();
            InitializeTray();
            ApplyIdleUi("Pronto. Clique em INICIAR.");

            WindowsStartup.RefreshPathIfEnabled();

            // Mudou alguma opção com o rastreamento ligado: aplica sozinho (reinicia
            // rapidinho o opentrack, que só lê o perfil ao começar).
            _applyTimer.Tick += (s, e) => { _applyTimer.Stop(); ApplyOptionsNow(); };
            _uiReady = true;

            _iracing.IRacingOpened += OnIRacingOpened;
            _iracing.SimStarted += OnSimStarted;
            _iracing.IRacingClosed += OnIRacingClosed;
            _iracing.Start();
        }

        // ==================================================================
        // Recursos (ícone e logo embutidos no .exe)
        // ==================================================================

        private static Stream? Resource(string name) =>
            Assembly.GetExecutingAssembly().GetManifestResourceStream(name);

        private static Icon LoadIcon(Size? size = null)
        {
            using Stream? s = Resource("Sinister.ico");
            if (s == null) return SystemIcons.Application;
            return size.HasValue ? new Icon(s, size.Value) : new Icon(s);
        }

        private static Image? LoadLogo()
        {
            using Stream? s = Resource("SinisterLogo.jpg");
            if (s == null) return null;
            using var tmp = Image.FromStream(s);
            return new Bitmap(tmp); // cópia independente do stream
        }

        // ==================================================================
        // Janela começando escondida (iniciou com o Windows)
        // ==================================================================

        protected override void SetVisibleCore(bool value)
        {
            if (!_allowVisible)
            {
                // cria a janela "por baixo" (timers, bandeja e o painel do
                // opentrack precisam dela) mas não mostra
                if (!IsHandleCreated) CreateHandle();
                value = false;
            }
            base.SetVisibleCore(value);
        }

        /// <summary>Traz a janela de volta (bandeja, outra instância, iRacing abriu).</summary>
        public void ShowFromTray()
        {
            _allowVisible = true;
            Show();
            if (WindowState == FormWindowState.Minimized)
                WindowState = FormWindowState.Normal;
            ShowInTaskbar = true;
            Activate();
            BringToFront();
        }

        private void HideToTray()
        {
            TopMost = false;
            Hide();

            string msg = _mode == RunMode.Running
                ? "Continua rodando e enviando pro iRacing. Botão direito no ícone: Centralizar, Parar, Reiniciar ou Fechar."
                : "Continua aqui na bandeja e abre sozinho quando o iRacing abrir. Pra sair de vez: botão direito no ícone > Fechar.";
            _tray.ShowBalloonTip(4000, "Sinister Head Tracker está na bandeja", msg, ToolTipIcon.Info);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            if (!OpenTrackEmbedder.IsAvailable)
            {
                ApplyIdleUi("OpenTrack não encontrado");
                MessageBox.Show(
                    "Não encontrei o opentrack em:\n" + OpenTrackEmbedder.ExpectedExePath +
                    "\n\nReinstale o Sinister Head Tracker.",
                    "OpenTrack não encontrado", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Aberto manualmente: já entra no ajuste (se marcado). Se abriu com o
            // Windows, o ajuste fica pra quando o iRacing abrir.
            if (!_startInTray && _settings.AdjustOnStartup)
                StartOpenTrack(RunMode.Adjust);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState == FormWindowState.Minimized && Visible && !_reallyExit)
            {
                if (_mode == RunMode.Adjust) FinishAdjust();
                HideToTray();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_reallyExit && e.CloseReason == CloseReason.UserClosing)
            {
                // X = vai pra bandeja (com aviso). Se estava ajustando, salva o ajuste.
                e.Cancel = true;
                if (_mode == RunMode.Adjust) FinishAdjust();
                HideToTray();
                return;
            }

            StopOpenTrack();
            _iracing.Dispose();
            _tray.Visible = false;
            _tray.Dispose();
            base.OnFormClosing(e);
        }

        private void ExitApp()
        {
            _reallyExit = true;
            Close();
        }

        // ==================================================================
        // Bandeja do sistema
        // ==================================================================

        private void InitializeTray()
        {
            var menu = new ContextMenuStrip();

            _miOpen = new ToolStripMenuItem("Abrir programa", null, (s, e) => ShowFromTray());
            _miOpen.Font = new Font(_miOpen.Font, FontStyle.Bold);
            _miStatus = new ToolStripMenuItem("Status: Parado") { Enabled = false };
            _miStartStop = new ToolStripMenuItem("Iniciar", null, (s, e) => TrayStartStop());
            _miCenter = new ToolStripMenuItem("Centralizar", null, (s, e) => _openTrack.Center());
            _miRestart = new ToolStripMenuItem("Reiniciar", null, (s, e) => RestartRunning());
            _miExit = new ToolStripMenuItem("Fechar", null, (s, e) => ExitApp());

            menu.Items.AddRange(new ToolStripItem[]
            {
                _miOpen,
                new ToolStripSeparator(),
                _miStatus,
                new ToolStripSeparator(),
                _miStartStop,
                _miCenter,
                _miRestart,
                new ToolStripSeparator(),
                _miExit,
            });
            menu.Opening += (s, e) => RefreshTray();

            _tray = new NotifyIcon
            {
                Icon = LoadIcon(SystemInformation.SmallIconSize),
                ContextMenuStrip = menu,
                Visible = true,
            };
            _tray.DoubleClick += (s, e) => ShowFromTray();
            _tray.BalloonTipClicked += (s, e) => ShowFromTray();
            RefreshTray();
        }

        private string StatusText => _mode switch
        {
            RunMode.Running when _live => "Rodando, enviando para o iRacing",
            RunMode.Running => "Iniciando... aguardando o OpenTrack",
            RunMode.Adjust => "Ajustando a câmera",
            _ => "Parado",
        };

        private void RefreshTray()
        {
            string status = StatusText;
            _miStatus.Text = "Status: " + status;
            _miStartStop.Text = _mode == RunMode.Idle ? "Iniciar" : "Parar";
            _miStartStop.Enabled = OpenTrackEmbedder.IsAvailable;
            _miCenter.Enabled = _mode != RunMode.Idle;
            _miRestart.Enabled = _mode == RunMode.Running;

            string tip = "Sinister Head Tracker - " + status;
            _tray.Text = tip.Length > 120 ? tip.Substring(0, 120) : tip;
        }

        private void TrayStartStop()
        {
            if (_mode == RunMode.Idle)
            {
                StartOpenTrack(RunMode.Running);
            }
            else if (_mode == RunMode.Adjust)
            {
                FinishAdjust();
            }
            else
            {
                StopOpenTrack();
                ApplyIdleUi("Parado. Clique em INICIAR.");
            }
        }

        private void RestartRunning()
        {
            if (_mode != RunMode.Running) return;
            StopOpenTrack();
            ApplyIdleUi("Reiniciando...");
            StartOpenTrack(RunMode.Running);
        }

        // ==================================================================
        // iRacing
        // ==================================================================

        private void OnIRacingOpened()
        {
            if (_mode == RunMode.Running) return; // já está tudo certo

            // Aparece na frente do iRacing com o aviso, e fica na frente até
            // você iniciar (ou o simulador abrir - aí sai da frente).
            ShowFromTray();
            TopMost = !_iracing.SimRunning;

            if (_mode == RunMode.Idle && _settings.AdjustOnStartup && OpenTrackEmbedder.IsAvailable)
                StartOpenTrack(RunMode.Adjust);

            UpdateBanner();
        }

        private void OnSimStarted()
        {
            // nunca ficar por cima do simulador
            TopMost = false;
            if (_mode != RunMode.Running)
            {
                _tray.ShowBalloonTip(6000, "ATENÇÃO: head tracker PARADO!",
                    "O simulador abriu e o Sinister Head Tracker não está rodando. Clique aqui ou no ícone > Iniciar.",
                    ToolTipIcon.Warning);
            }
            UpdateBanner();
        }

        private void OnIRacingClosed()
        {
            TopMost = false;
            UpdateBanner();
        }

        /// <summary>Faixa de aviso no topo: aparece com o iRacing aberto enquanto não estiver rodando.</summary>
        private void UpdateBanner()
        {
            bool show = _iracing.AnyRunning && _mode != RunMode.Running;
            _banner.Visible = show;
            if (!show)
            {
                TopMost = false;
                return;
            }

            if (_mode == RunMode.Adjust)
            {
                _bannerText.Text = "iRACING ABERTO!  Ajuste a câmera e clique em SALVAR AJUSTE e depois em INICIAR - antes de entrar na pista.";
                _bannerButton.Text = "SALVAR E INICIAR";
            }
            else
            {
                _bannerText.Text = "iRACING ABERTO!  Inicie o head tracker ANTES de entrar na pista.";
                _bannerButton.Text = "INICIAR AGORA";
            }
        }

        private void BannerButton_Click(object? sender, EventArgs e)
        {
            if (_mode == RunMode.Adjust)
                FinishAdjust();
            if (_mode == RunMode.Idle)
                StartOpenTrack(RunMode.Running);
        }

        // ==================================================================
        // Montagem da tela
        // ==================================================================

        private void InitializeComponentCustom()
        {
            this.Text = $"SINISTER RACE TEAM - Head Tracker v{Program.VersionText}";
            this.Icon = LoadIcon();
            this.Size = new Size(940, 700);
            this.MinimumSize = new Size(760, 640);
            this.BackColor = Color.FromArgb(18, 18, 18);
            this.ForeColor = Color.White;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.StartPosition = FormStartPosition.CenterScreen;

            Image? logo = LoadLogo();

            _panelControls = new Panel
            {
                Dock = DockStyle.Left,
                Width = 290,
                BackColor = PanelBg,
                AutoScroll = true
            };
            this.Controls.Add(_panelControls);

            // Faixa de aviso do iRacing (no topo, à direita do painel lateral).
            _banner = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Brand, Visible = false };
            _bannerText = new Label
            {
                Dock = DockStyle.Fill,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(14, 0, 8, 0),
            };
            _bannerButton = new Button
            {
                Dock = DockStyle.Right,
                Width = 170,
                BackColor = Color.White,
                ForeColor = Brand,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
            };
            _bannerButton.FlatAppearance.BorderSize = 0;
            _bannerButton.Click += BannerButton_Click;
            _banner.Controls.Add(_bannerText);
            _banner.Controls.Add(_bannerButton);
            this.Controls.Add(_banner);

            // Painel onde a janela do opentrack aparece inteira no modo AJUSTE.
            _panelOpenTrackHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.Black, Visible = false };
            this.Controls.Add(_panelOpenTrackHost);

            // Painel invisível onde a janela do opentrack fica presa no modo normal.
            _panelHidden = new Panel { Location = new Point(0, 0), Size = new Size(1, 1), Visible = false };
            this.Controls.Add(_panelHidden);

            // Nosso radar (visão de cima da cabeça), com o logo no centro.
            _gauge = new HeadPoseGauge { Dock = DockStyle.Fill, CenterLogo = logo };
            this.Controls.Add(_gauge);

            // Ordem do encaixe (Dock): painel lateral primeiro (altura toda),
            // depois a faixa do topo, depois o resto preenche.
            _banner.SendToBack();
            _panelControls.SendToBack();

            Panel p = _panelControls;

            // ---- cabeçalho com o logo ----
            var header = new Panel { Location = new Point(0, 0), Size = new Size(290, 76), BackColor = Color.Black };
            if (logo != null)
            {
                header.Controls.Add(new PictureBox
                {
                    Image = logo,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Location = new Point(14, 8),
                    Size = new Size(54, 60),
                    BackColor = Color.Black,
                });
            }
            header.Controls.Add(new Label
            {
                Text = "SINISTER",
                Location = new Point(78, 14),
                AutoSize = true,
                ForeColor = Brand,
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
            });
            header.Controls.Add(new Label
            {
                Text = $"HEAD TRACKER  v{Program.VersionText}",
                Location = new Point(81, 44),
                AutoSize = true,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
            });
            p.Controls.Add(header);

            int y = 90;

            _btnMain = MakeButton("INICIAR", y, 44, Brand, bold: true);
            _btnMain.Click += BtnMain_Click;
            p.Controls.Add(_btnMain);
            y += 52;

            _btnAdjust = MakeButton("AJUSTAR CÂMERA", y, 32, ButtonBg, bold: false);
            _btnAdjust.Click += (s, e) => StartOpenTrack(RunMode.Adjust);
            p.Controls.Add(_btnAdjust);
            y += 40;

            _btnCalibrate = MakeButton("CENTRALIZAR (CALIBRAR)", y, 32, ButtonBg, bold: false);
            _btnCalibrate.Click += (s, e) => _openTrack.Center();
            p.Controls.Add(_btnCalibrate);
            y += 42;

            _lblHint = new Label
            {
                Location = new Point(15, y),
                Size = new Size(260, 80),
                ForeColor = Color.Silver,
                Font = new Font("Segoe UI", 9),
            };
            p.Controls.Add(_lblHint);
            y += 88;

            p.Controls.Add(MakeSection("SENSIBILIDADE E ZONA MORTA", y));
            y += 20;
            _lblSens = new Label { Location = new Point(15, y), Size = new Size(265, 18), ForeColor = Color.White, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            p.Controls.Add(_lblSens);
            y += 18;
            _trackSens = new TrackBar
            {
                Location = new Point(10, y), Size = new Size(270, 40), AutoSize = false,
                Minimum = 0, Maximum = OpenTrackEmbedder.SensitivityLevels.Length - 1,
                Value = Math.Clamp(_settings.SensitivityLevel, 0, OpenTrackEmbedder.SensitivityLevels.Length - 1),
                TickFrequency = 1, LargeChange = 1, BackColor = PanelBg,
            };
            _trackSens.ValueChanged += (s, e) => OnOptionChanged();
            p.Controls.Add(_trackSens);
            y += 40;

            _lblDeadzone = new Label { Location = new Point(15, y), Size = new Size(265, 18), ForeColor = Color.White, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            p.Controls.Add(_lblDeadzone);
            y += 18;
            _trackDeadzone = new TrackBar
            {
                Location = new Point(10, y), Size = new Size(270, 40), AutoSize = false,
                Minimum = 0, Maximum = 30,
                Value = (int)Math.Round(Math.Clamp(_settings.DeadzoneSize, 0.0, 3.0) * 10),
                TickFrequency = 5, SmallChange = 1, LargeChange = 5, BackColor = PanelBg,
            };
            _trackDeadzone.ValueChanged += (s, e) => OnOptionChanged();
            p.Controls.Add(_trackDeadzone);
            y += 40;
            p.Controls.Add(new Label
            {
                Text = "Mais zona morta = segura as tremidinhas. Menos = responde a movimentos mínimos.",
                Location = new Point(15, y), Size = new Size(260, 30), ForeColor = Color.Gray, Font = new Font("Segoe UI", 8),
            });
            y += 36;
            UpdateTuningLabels();

            p.Controls.Add(MakeSection("EIXOS", y));
            y += 22;
            _chkLockPitch = MakeCheck("Travar Eixo Vertical (Só Lado a Lado)", y, _settings.LockPitch, red: true);
            y += 25;
            _chkLockRoll = MakeCheck("Travar Roll (recomendado - evita jogo \"torto\")", y, _settings.LockRoll, red: true);
            y += 25;
            _chkInvertYaw = MakeCheck("Inverter Yaw (Olhar Lados)", y, _settings.InvertYaw, red: false);
            y += 25;
            _chkInvertPitch = MakeCheck("Inverter Pitch (Cima/Baixo)", y, _settings.InvertPitch, red: false);
            y += 25;
            foreach (CheckBox c in new[] { _chkLockPitch, _chkLockRoll, _chkInvertYaw, _chkInvertPitch })
                c.CheckedChanged += (s, e) => OnOptionChanged();
            p.Controls.Add(new Label { Text = "Posição da cabeça no cockpit: sempre travada.", Location = new Point(15, y), Size = new Size(260, 18), ForeColor = Color.Gray, Font = new Font("Segoe UI", 8) });
            y += 30;

            p.Controls.Add(MakeSection("INICIALIZAÇÃO", y));
            y += 22;
            _chkStartWithWindows = MakeCheck("Iniciar junto com o Windows", y, WindowsStartup.IsEnabled, red: false);
            _chkStartWithWindows.CheckedChanged += (s, e) =>
            {
                try
                {
                    WindowsStartup.SetEnabled(_chkStartWithWindows.Checked);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Não consegui mudar a inicialização com o Windows:\n" + ex.Message,
                        "Erro", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            y += 22;
            p.Controls.Add(new Label { Text = "Fica na bandeja e aparece sozinho quando o iRacing abrir.", Location = new Point(33, y), Size = new Size(245, 30), ForeColor = Color.Gray, Font = new Font("Segoe UI", 8) });
            y += 32;

            _chkAdjustOnStartup = MakeCheck("Abrir o ajuste da câmera ao abrir", y, _settings.AdjustOnStartup, red: false);
            _chkAdjustOnStartup.CheckedChanged += (s, e) =>
            {
                _settings.AdjustOnStartup = _chkAdjustOnStartup.Checked;
                _settings.Save();
            };
            y += 22;
            p.Controls.Add(new Label { Text = "Ao abrir o programa ou o iRacing.", Location = new Point(33, y), Size = new Size(245, 18), ForeColor = Color.Gray, Font = new Font("Segoe UI", 8) });
            y += 30;

            _lblTelemetry = new Label { Location = new Point(15, y), Size = new Size(260, 40), ForeColor = Brand, Font = new Font("Consolas", 9, FontStyle.Bold) };
            p.Controls.Add(_lblTelemetry);
            y += 46;

            var btnAbout = MakeButton("SOBRE / CRÉDITOS", y, 30, ButtonBg, bold: false);
            btnAbout.Click += (s, e) => ShowAbout();
            p.Controls.Add(btnAbout);
            y += 38;

            var btnExit = MakeButton("SAIR DO PROGRAMA", y, 30, Color.FromArgb(35, 35, 35), bold: false);
            btnExit.ForeColor = Color.Gray;
            btnExit.Click += (s, e) => ExitApp();
            p.Controls.Add(btnExit);
            y += 40;
            p.Controls.Add(new Label { Location = new Point(15, y), Size = new Size(10, 10) }); // margem da rolagem
        }

        private static Label MakeSection(string text, int y) =>
            new Label { Text = text, Location = new Point(15, y), AutoSize = true, ForeColor = Color.Gray, Font = new Font("Segoe UI", 8, FontStyle.Bold) };

        private static Button MakeButton(string text, int y, int h, Color bg, bool bold)
        {
            var b = new Button
            {
                Text = text,
                Location = new Point(15, y),
                Size = new Size(260, h),
                BackColor = bg,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", bold ? 10 : 9, bold ? FontStyle.Bold : FontStyle.Regular),
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        private CheckBox MakeCheck(string text, int y, bool value, bool red)
        {
            var c = new CheckBox
            {
                Text = text,
                Location = new Point(15, y),
                Size = new Size(270, 22),
                Checked = value,
                ForeColor = red ? Brand : Color.White,
                Font = red ? new Font("Segoe UI", 9, FontStyle.Bold) : new Font("Segoe UI", 9),
            };
            _panelControls.Controls.Add(c);
            return c;
        }

        // ==================================================================
        // Estados
        // ==================================================================

        private void BtnMain_Click(object? sender, EventArgs e)
        {
            switch (_mode)
            {
                case RunMode.Idle:
                    StartOpenTrack(RunMode.Running);
                    break;
                case RunMode.Adjust:
                    FinishAdjust();
                    break;
                case RunMode.Running:
                    StopOpenTrack();
                    ApplyIdleUi("Parado. Clique em INICIAR.");
                    break;
            }
        }

        /// <summary>
        /// SALVAR AJUSTE: guarda as opções e fecha o opentrack (o que você mudou
        /// na janela dele, como a câmera escolhida, fica salvo no perfil dele).
        /// </summary>
        private void FinishAdjust()
        {
            if (_mode != RunMode.Adjust) return;
            SaveAxisOptions();
            StopOpenTrack();
            ApplyIdleUi("Ajuste salvo. Clique em INICIAR.");
        }

        private void SaveAxisOptions()
        {
            _settings.LockPitch = _chkLockPitch.Checked;
            _settings.LockRoll = _chkLockRoll.Checked;
            _settings.InvertYaw = _chkInvertYaw.Checked;
            _settings.InvertPitch = _chkInvertPitch.Checked;
            _settings.AdjustOnStartup = _chkAdjustOnStartup.Checked;
            _settings.SensitivityLevel = _trackSens.Value;
            _settings.DeadzoneSize = _trackDeadzone.Value / 10.0;
            _settings.Save();
        }

        private void UpdateTuningLabels()
        {
            var lvl = OpenTrackEmbedder.SensitivityLevels[_trackSens.Value];
            int view30 = (int)Math.Min(30 * lvl.Gain, 180);
            _lblSens.Text = $"Sensibilidade: {lvl.Gain:0.#}x  (cabeça 30° = visão {view30}°)";
            double dz = _trackDeadzone.Value / 10.0;
            _lblDeadzone.Text = $"Zona morta: {dz:0.0}" + (Math.Abs(dz - 1.0) < 0.05 ? "  (padrão)" : "");
        }

        /// <summary>Qualquer opção mudou: salva e, se estiver rodando/ajustando, aplica em seguida.</summary>
        private void OnOptionChanged()
        {
            if (!_uiReady) return;
            UpdateTuningLabels();
            _gauge.PitchLocked = _chkLockPitch.Checked;
            _gauge.RollLocked = _chkLockRoll.Checked;
            SaveAxisOptions();

            if (_mode != RunMode.Idle)
            {
                _lblTelemetry.Text = "aplicando ajuste...";
                _applyTimer.Stop();
                _applyTimer.Start(); // espera parar de mexer no controle
            }
        }

        /// <summary>Reinicia o opentrack no mesmo modo pra ele ler o perfil com as opções novas.</summary>
        private void ApplyOptionsNow()
        {
            if (_mode == RunMode.Idle) return;
            RunMode mode = _mode;
            StopOpenTrack();
            StartOpenTrack(mode);
        }

        private void StartOpenTrack(RunMode mode)
        {
            if (_mode != RunMode.Idle) return;

            if (!OpenTrackEmbedder.IsAvailable)
            {
                MessageBox.Show("Não encontrei o opentrack em:\n" + OpenTrackEmbedder.ExpectedExePath,
                    "OpenTrack não encontrado", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SaveAxisOptions();
            Cursor = Cursors.WaitCursor;
            try
            {
                string? foreign = OpenTrackEmbedder.CloseLeftoversAndFindForeign();
                if (foreign != null)
                {
                    ShowFromTray();
                    MessageBox.Show(
                        "Já existe outro OpenTrack aberto:\n" + foreign +
                        "\n\nFeche ele primeiro - dois OpenTrack ao mesmo tempo brigam pela câmera e pelo envio pro jogo.",
                        "Feche o outro OpenTrack", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                OpenTrackEmbedder.PrepareProfile(new OpenTrackOptions
                {
                    LockPitch = _chkLockPitch.Checked,
                    LockRoll = _chkLockRoll.Checked,
                    InvertYaw = _chkInvertYaw.Checked,
                    InvertPitch = _chkInvertPitch.Checked,
                    SensitivityLevel = _trackSens.Value,
                    DeadzoneSize = _trackDeadzone.Value / 10.0,
                });

                bool adjust = mode == RunMode.Adjust;
                if (adjust) ShowFromTray(); // o ajuste precisa da janela na tela
                // No AJUSTE o painel grande precisa estar visível ANTES de a janela ser presa nele.
                _panelOpenTrackHost.Visible = adjust;
                _gauge.Visible = !adjust;
                _openTrack.Start(_panelOpenTrackHost, _panelHidden, showFullPanel: adjust);
            }
            catch (Exception ex)
            {
                ShowFromTray();
                MessageBox.Show($"Erro ao iniciar o opentrack:\n{ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                _openTrack.Stop();
                ApplyIdleUi("Erro ao iniciar.");
                return;
            }
            finally
            {
                Cursor = Cursors.Default;
            }

            _mode = mode;
            _live = false;
            _lastDataId = 0;
            _lastDataChange = DateTime.MinValue;
            _pollTimer = new System.Windows.Forms.Timer { Interval = 33 };
            _pollTimer.Tick += PollTimer_Tick;
            _pollTimer.Start();

            _btnAdjust.Enabled = false;
            _btnCalibrate.Enabled = true;

            if (mode == RunMode.Adjust)
            {
                _btnMain.Text = "SALVAR AJUSTE";
                _btnMain.BackColor = SaveGreen;
                _lblHint.Text =
                    "MODO AJUSTE: posicione a câmera até o rosto ficar no centro do círculo, " +
                    "olhando reto pra tela. Câmera errada? Clique na ferramenta ao lado de " +
                    "\"NeuralNet Tracker\". Depois: SALVAR AJUSTE. As opções ao lado valem na hora.";
                _lblHint.ForeColor = Warn;
            }
            else
            {
                _btnMain.Text = "PARAR";
                _btnMain.BackColor = Color.FromArgb(60, 60, 60);
                _gauge.PitchLocked = _chkLockPitch.Checked;
                _gauge.RollLocked = _chkLockRoll.Checked;
                _gauge.SetPose(0, 0, 0);
                _gauge.SetStatus(HeadPoseGauge.GaugeState.Waiting, "INICIANDO OPENTRACK...");
                _lblHint.Text = "Olhe reto pra tela e clique em CENTRALIZAR quando quiser recentrar. " +
                                "Mexeu nas opções? Aplica sozinho. Pode fechar/minimizar: fica na bandeja.";
                _lblHint.ForeColor = Color.Silver;
                TopMost = false;
            }

            UpdateBanner();
            RefreshTray();
        }

        private void StopOpenTrack()
        {
            _applyTimer.Stop();
            if (_pollTimer != null)
            {
                _pollTimer.Stop();
                _pollTimer.Tick -= PollTimer_Tick;
                _pollTimer.Dispose();
                _pollTimer = null;
            }
            _openTrack.Stop();
            _poseReader.Dispose();
            _mode = RunMode.Idle;
            _live = false;
        }

        private void ApplyIdleUi(string status)
        {
            _mode = RunMode.Idle;
            _panelOpenTrackHost.Visible = false;
            _gauge.Visible = true;

            _btnMain.Text = "INICIAR";
            _btnMain.BackColor = Brand;
            _btnAdjust.Enabled = OpenTrackEmbedder.IsAvailable;
            _btnMain.Enabled = OpenTrackEmbedder.IsAvailable;
            _btnCalibrate.Enabled = false;
            _lblHint.Text = "AJUSTAR CÂMERA mostra a imagem da câmera pra alinhar. " +
                            "INICIAR roda escondido e manda a visão pro jogo.";
            _lblHint.ForeColor = Color.Silver;
            _lblTelemetry.Text = "";

            _gauge.PitchLocked = _chkLockPitch.Checked;
            _gauge.RollLocked = _chkLockRoll.Checked;
            _gauge.SetPose(0, 0, 0);
            _gauge.SetStatus(HeadPoseGauge.GaugeState.Stopped, status.ToUpperInvariant());

            if (_banner != null) UpdateBanner();
            if (_tray != null) RefreshTray();
        }

        private void PollTimer_Tick(object? sender, EventArgs e)
        {
            if (!_openTrack.IsRunning)
            {
                // opentrack fechou por fora
                StopOpenTrack();
                ApplyIdleUi("OpenTrack fechou - clique em INICIAR");
                return;
            }

            bool wasLive = _live;

            if (!_poseReader.TryRead(out uint dataId, out float yaw, out float pitch, out float roll))
            {
                _live = false;
                _lblTelemetry.Text = "aguardando o OpenTrack...";
                if (_mode == RunMode.Running)
                    _gauge.SetStatus(HeadPoseGauge.GaugeState.Waiting, "AGUARDANDO O OPENTRACK INICIAR O RASTREAMENTO...");
            }
            else
            {
                if (dataId != _lastDataId)
                {
                    _lastDataId = dataId;
                    _lastDataChange = DateTime.UtcNow;
                }
                _live = (DateTime.UtcNow - _lastDataChange).TotalMilliseconds < 500;

                string pitchText = _chkLockPitch.Checked ? "TRAVADO" : $"{pitch:F1}°";
                string rollText = _chkLockRoll.Checked ? "TRAVADO" : $"{roll:F1}°";
                _lblTelemetry.Text = $"YAW: {yaw:F1}° | PITCH: {pitchText}\nROLL: {rollText}";

                if (_mode == RunMode.Running)
                {
                    _gauge.SetPose(yaw, pitch, roll);
                    _gauge.SetStatus(
                        _live ? HeadPoseGauge.GaugeState.Live : HeadPoseGauge.GaugeState.Waiting,
                        _live ? "RASTREANDO - enviando pro jogo" : "AGUARDANDO O OPENTRACK INICIAR O RASTREAMENTO...");
                }
            }

            if (wasLive != _live)
                RefreshTray();
        }

        private void ShowAbout()
        {
            string text =
                $"SINISTER HEAD TRACKER v{Program.VersionText} - uso interno da Sinister Race Team\n" +
                "(sem fins comerciais, não distribuído publicamente)\n\n" +
                "MOTOR DE RASTREAMENTO\n" +
                "Este programa usa o opentrack (https://github.com/opentrack/opentrack)\n" +
                "sem modificações, incluindo o NeuralNet Tracker e o filtro NaturalMovement.\n" +
                "Copyright (c) 2012-2016 Stanislaw Halik e colaboradores do opentrack\n" +
                "(lista completa em AUTHORS.md do projeto). Licença ISC:\n" +
                "\"Permission to use, copy, modify, and/or distribute this software for any\n" +
                "purpose with or without fee is hereby granted, provided that the above\n" +
                "copyright notice and this permission notice appear in all copies.\"\n\n" +
                "Os componentes de terceiros que o opentrack usa (Qt, OpenCV, ONNX Runtime)\n" +
                "seguem as licenças listadas na pasta opentrack\\install.\n\n" +
                "Detalhes: THIRD_PARTY_NOTICES.txt na pasta do programa.";
            MessageBox.Show(text, "Sobre / Créditos", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
