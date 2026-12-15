#nullable disable
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace SinisterSetupManager
{
    public partial class Form1 : Form
    {
        // Controles Globais para Tradução Dinâmica e Escopo
        private MenuStrip menuSuperior;
        private ToolStripMenuItem menuIdioma;
        private ToolStripMenuItem menuSobre;

        private GroupBox grpOrganizar;
        private Label lblOrigem;
        private TextBox txtCaminhoOrigem;
        private Button btnProcurar;
        private Label lblPreset;
        private ComboBox cmbPresets;
        private Button btnGerenciarPresets;
        private RadioButton rdoMover;
        private RadioButton rdoCopiar;
        private CheckBox chkLoja;
        private CheckBox chkSeason;
        private Button btnEscanear;
        private Button btnOrganizar;
        private Button btnUndo;
        private Button btnRedo;

        private GroupBox grpRenomear;
        private Label lblInfoRen;
        private CheckBox chkRenLoja;
        private CheckBox chkRenCarro;
        private CheckBox chkRenPista;
        private CheckBox chkRenSeason;
        private CheckBox chkRenType;
        private Button btnExecutarRenomeacao;

        private GroupBox grpLimpeza;
        private Button btnBuscarSeasons;
        private CheckedListBox chkListSeasons;
        private Button btnApagarSeasons;
        private Button btnExportarSeasons;
        private Button btnExportarDiscord;
        private ComboBox cmbSeasonFiltro;
        /// <summary>Chaves season/semana marcadas - sobrevive a troca do filtro de season.</summary>
        private readonly HashSet<string> _seasonsMarcadas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private bool _preenchendoListaSeasons;

        // 4. Limpeza avancada (terceira linha da barra)
        private Button btnCorrigirTrackTitan;
        private Button btnListarDuplicatas;
        private Button btnVerificarBackups;
        private Button btnApagarPastasVaziasAgora;

        private Panel pnlFiltros;
        private CheckBox chkApenasIdentificados;
        private CheckBox chkFiltroNaoIdentificados;
        private Button btnCorrigirSelecionados;
        private CheckBox chkBackup;
        private CheckBox chkApagarBlapRpy;
        private CheckBox chkExportarLog;
        private Button btnTestarData;
        private Button btnImportarCatalogo;
        private Button btnExportarNaoIdentificados;
        private CheckBox chkCopiarStoNoPacote;
        private Button btnPadronizarPastas;
        private Button btnApagarSelecionados;
        private CheckBox chkApagarPastasVazias;
        private CheckBox chkRemoverDuplicatas;
        private TextBox txtPastaEnvio;
        private Button btnProcurarEnvio;
        private CheckBox chkOrganizarEnvio;
        private Label lblEnvio;

        private DataGridView gridSetups;
        private SetupScanner scanner;
        private List<SetupItem> ultimosResultados = new List<SetupItem>();
        private bool sortAscending = true;

        // Novos sistemas
        private PresetManager _presetManager;
        private SetupOrganizador _organizador;
        private ConfiguracaoUsuario _config;
        private OrganizacaoPreset _presetAtual;
        private AprendizadoAutomatico _aprendizado;
        private AmbiguityResolver _ambiguityResolver;
        private ArchiveProcessor _archiveProcessor;

        // Idioma atual: "PT" ou "EN"
        private string idiomaAtual = "PT";
        private string configPath => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.txt");

        public Form1()
        {
            InitializeComponent();
            scanner = new SetupScanner();
            _config = ConfiguracaoUsuario.Carregar();
            _presetManager = new PresetManager();
            _organizador = new SetupOrganizador(_config);
            _presetAtual = _presetManager.Presets.FirstOrDefault() ?? new OrganizacaoPreset();
            _aprendizado = new AprendizadoAutomatico();
            _ambiguityResolver = new AmbiguityResolver();
            _archiveProcessor = new ArchiveProcessor(scanner.Catalog);

            VerificarOuPedirIdioma();
            ConfigurarJanelaEIcons();
            DesenharTela();
            AtualizarTextosIdioma();
            CarregarPresetAtual();
            AtualizarPastaExportacaoAuto();
        }

        private void AtualizarPastaExportacaoAuto()
        {
            // Atualizar pasta de exportação com nome baseado na data atual
            string nomePastaExportacao = IRacingCalendar.GerarNomePastaExportacao();
            string pastaDownloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            txtPastaEnvio.Text = Path.Combine(pastaDownloads, nomePastaExportacao);
        }

        private void VerificarOuPedirIdioma()
        {
            try
            {
                if (File.Exists(configPath))
                {
                    string lido = File.ReadAllText(configPath).Trim();
                    if (lido == "EN" || lido == "PT")
                    {
                        idiomaAtual = lido;
                        return;
                    }
                }
            }
            catch { }

            // Primeira execução: Janela de escolha de idioma
            using (Form frmLang = new Form())
            {
                frmLang.Text = "Select Language / Selecione o Idioma";
                frmLang.Size = new Size(440, 210);
                frmLang.StartPosition = FormStartPosition.CenterScreen;
                frmLang.FormBorderStyle = FormBorderStyle.FixedDialog;
                frmLang.MaximizeBox = false; frmLang.MinimizeBox = false;
                frmLang.BackColor = Color.FromArgb(30, 30, 38);
                frmLang.ForeColor = Color.White;

                Label lbl = new Label { Text = "Choose your preferred language / Escolha seu idioma:", Location = new Point(25, 20), Size = new Size(380, 30), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
                frmLang.Controls.Add(lbl);

                Button btnPT = new Button { Text = "[ BR / PT ]  Português (Brasil)", Location = new Point(25, 65), Size = new Size(180, 55), BackColor = Color.FromArgb(40, 40, 50), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
                btnPT.Click += (s, e) => { idiomaAtual = "PT"; frmLang.Close(); };
                frmLang.Controls.Add(btnPT);

                Button btnEN = new Button { Text = "[ US / GB ]  English", Location = new Point(220, 65), Size = new Size(180, 55), BackColor = Color.FromArgb(40, 40, 50), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
                btnEN.Click += (s, e) => { idiomaAtual = "EN"; frmLang.Close(); };
                frmLang.Controls.Add(btnEN);

                frmLang.ShowDialog();
            }

            try
            {
                File.WriteAllText(configPath, idiomaAtual);
            }
            catch { }
        }

        private void ConfigurarJanelaEIcons()
        {
            this.Text = "Sinister Setup Manager";
            this.Size = new Size(1600, 1000);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(20, 20, 25);
            this.ForeColor = Color.White;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MinimumSize = new Size(1200, 800);

            try
            {
                string iconePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Sinister.ico");
                if (File.Exists(iconePath)) this.Icon = new Icon(iconePath);
            }
            catch { }
        }

        private void DesenharTela()
        {
            // MENU SUPERIOR (ABAS)
            menuSuperior = new MenuStrip();
            menuSuperior.BackColor = Color.FromArgb(25, 25, 32);
            menuSuperior.ForeColor = Color.White;
            this.MainMenuStrip = menuSuperior;
            this.Controls.Add(menuSuperior);

            menuIdioma = new ToolStripMenuItem("🌐 Language / Idioma");
            ToolStripMenuItem subPT = new ToolStripMenuItem("🇧🇷 Português (Brasil)", null, (s, e) => AlterarIdioma("PT"));
            ToolStripMenuItem subEN = new ToolStripMenuItem("🇺🇸 English", null, (s, e) => AlterarIdioma("EN"));
            menuIdioma.DropDownItems.Add(subPT);
            menuIdioma.DropDownItems.Add(subEN);
            menuSuperior.Items.Add(menuIdioma);

            ToolStripMenuItem menuAprendizado = new ToolStripMenuItem("🧠 Aprendizado / Learning");
            ToolStripMenuItem subEnsinar = new ToolStripMenuItem("📚 Ensinar Variações", null, AbrirJanelaEnsinar);
            ToolStripMenuItem subExportar = new ToolStripMenuItem("📤 Exportar Aprendizado", null, ExportarAprendizado);
            ToolStripMenuItem subImportar = new ToolStripMenuItem("📥 Importar Aprendizado", null, ImportarAprendizado);
            ToolStripMenuItem subLimpar = new ToolStripMenuItem("🗑️ Limpar Aprendizado", null, LimparAprendizado);
            menuAprendizado.DropDownItems.Add(subEnsinar);
            menuAprendizado.DropDownItems.Add(subExportar);
            menuAprendizado.DropDownItems.Add(subImportar);
            menuAprendizado.DropDownItems.Add(subLimpar);
            menuSuperior.Items.Add(menuAprendizado);

            menuSobre = new ToolStripMenuItem("ℹ️ Sobre / About", null, AbrirJanelaSobre);
            menuSuperior.Items.Add(menuSobre);

            // PAINEL SUPERIOR
            Panel painelTopo = new Panel { Dock = DockStyle.Top, Height = 380, BackColor = Color.FromArgb(30, 30, 38) };
            this.Controls.Add(painelTopo);

            // 1. ORGANIZAR
            lblOrigem = new Label { Location = new Point(15, 25), AutoSize = true, ForeColor = Color.White };
            txtCaminhoOrigem = new TextBox { Location = new Point(15, 45), Size = new Size(300, 25), BackColor = Color.FromArgb(40, 40, 40), ForeColor = Color.White, Text = _config.CaminhoOrigemPadrao };
            btnProcurar = new Button { Location = new Point(325, 44), Size = new Size(80, 27), BackColor = Color.FromArgb(60, 60, 60), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnProcurar.Click += BtnProcurar_Click;

            lblEnvio = new Label { Location = new Point(15, 80), AutoSize = true, ForeColor = Color.Cyan, Text = "📤 Export Folder (for Discord):" };
            txtPastaEnvio = new TextBox { Location = new Point(15, 100), Size = new Size(300, 25), BackColor = Color.FromArgb(40, 40, 40), ForeColor = Color.White, Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "Setups_Envio") };
            btnProcurarEnvio = new Button { Location = new Point(325, 99), Size = new Size(80, 27), BackColor = Color.FromArgb(60, 60, 60), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnProcurarEnvio.Click += BtnProcurarEnvio_Click;

            chkOrganizarEnvio = new CheckBox { Location = new Point(15, 130), AutoSize = true, Checked = false, ForeColor = Color.Cyan, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };

            lblPreset = new Label { Location = new Point(15, 160), AutoSize = true, ForeColor = Color.White };
            cmbPresets = new ComboBox { Location = new Point(15, 180), Size = new Size(300, 25), DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Color.FromArgb(40, 40, 40), ForeColor = Color.White };
            cmbPresets.SelectedIndexChanged += CmbPresets_SelectedIndexChanged;
            btnGerenciarPresets = new Button { Location = new Point(325, 179), Size = new Size(80, 27), BackColor = Color.FromArgb(60, 60, 60), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnGerenciarPresets.Click += BtnGerenciarPresets_Click;

            rdoMover = new RadioButton { Location = new Point(15, 215), AutoSize = true, Checked = false, ForeColor = Color.White };
            rdoCopiar = new RadioButton { Location = new Point(15, 240), AutoSize = true, Checked = true, ForeColor = Color.White };
            chkLoja = new CheckBox { Location = new Point(200, 216), AutoSize = true, Checked = false, ForeColor = Color.White };
            chkSeason = new CheckBox { Location = new Point(200, 241), AutoSize = true, Checked = false, ForeColor = Color.White };

            btnEscanear = new Button { Location = new Point(15, 280), Size = new Size(180, 35), BackColor = Color.FromArgb(37, 99, 235), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnEscanear.Click += BtnEscanear_Click;

            btnOrganizar = new Button { Location = new Point(205, 280), Size = new Size(200, 35), BackColor = Color.FromArgb(215, 25, 32), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnOrganizar.Click += BtnOrganizar_Click;

            grpOrganizar = new GroupBox { Location = new Point(15, 40), Size = new Size(450, 380), ForeColor = Color.LightGray, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
            grpOrganizar.Controls.AddRange(new Control[] { lblOrigem, txtCaminhoOrigem, btnProcurar, lblEnvio, txtPastaEnvio, btnProcurarEnvio, chkOrganizarEnvio, lblPreset, cmbPresets, btnGerenciarPresets, rdoMover, rdoCopiar, chkLoja, chkSeason, btnEscanear, btnOrganizar });
            painelTopo.Controls.Add(grpOrganizar);

            // 2. RENOMEAR NO LOCAL
            lblInfoRen = new Label { Location = new Point(20, 30), Size = new Size(380, 45), ForeColor = Color.Silver, Font = new Font("Segoe UI", 8.5f) };
            chkRenLoja = new CheckBox { Location = new Point(20, 90), AutoSize = true, Checked = true, ForeColor = Color.White };
            chkRenCarro = new CheckBox { Location = new Point(20, 120), AutoSize = true, Checked = true, ForeColor = Color.White };
            chkRenPista = new CheckBox { Location = new Point(20, 150), AutoSize = true, Checked = true, ForeColor = Color.White };
            chkRenSeason = new CheckBox { Location = new Point(220, 90), AutoSize = true, Checked = false, ForeColor = Color.White };
            chkRenType = new CheckBox { Location = new Point(220, 120), AutoSize = true, Checked = true, ForeColor = Color.White };
            btnExecutarRenomeacao = new Button { Location = new Point(20, 215), Size = new Size(380, 35), BackColor = Color.FromArgb(60, 120, 60), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnExecutarRenomeacao.Click += BtnExecutarRenomeacao_Click;

            grpRenomear = new GroupBox { Location = new Point(475, 40), Size = new Size(420, 280), ForeColor = Color.LightGray, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
            grpRenomear.Controls.AddRange(new Control[] { lblInfoRen, chkRenLoja, chkRenCarro, chkRenPista, chkRenSeason, chkRenType, btnExecutarRenomeacao });
            painelTopo.Controls.Add(grpRenomear);

            // 3. LIMPEZA DE SEASONS
            btnBuscarSeasons = new Button { Location = new Point(15, 30), Size = new Size(250, 30), BackColor = Color.FromArgb(60, 60, 60), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnBuscarSeasons.Click += BtnBuscarSeasons_Click;
            // Seletor de season: filtra as semanas mostradas na lista abaixo
            cmbSeasonFiltro = new ComboBox { Location = new Point(275, 33), Size = new Size(160, 25), DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Color.FromArgb(40, 40, 40), ForeColor = Color.White };
            cmbSeasonFiltro.SelectedIndexChanged += (s, ev) => PreencherListaSeasons();
            chkListSeasons = new CheckedListBox { Location = new Point(15, 70), Size = new Size(420, 95), BackColor = Color.FromArgb(40, 40, 40), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle, CheckOnClick = true };
            chkListSeasons.ItemCheck += ChkListSeasons_ItemCheck;
            btnExportarDiscord = new Button { Location = new Point(15, 172), Size = new Size(420, 32), BackColor = Color.FromArgb(88, 101, 242), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnExportarDiscord.Click += BtnExportarDiscord_Click;
            btnApagarSeasons = new Button { Location = new Point(15, 210), Size = new Size(205, 35), BackColor = Color.DarkRed, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnApagarSeasons.Click += BtnApagarSeasons_Click;
            btnExportarSeasons = new Button { Location = new Point(230, 210), Size = new Size(205, 35), BackColor = Color.FromArgb(30, 110, 60), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnExportarSeasons.Click += BtnExportarSeasons_Click;

            grpLimpeza = new GroupBox { Location = new Point(930, 40), Size = new Size(450, 280), ForeColor = Color.LightGray, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
            grpLimpeza.Controls.AddRange(new Control[] { btnBuscarSeasons, cmbSeasonFiltro, chkListSeasons, btnExportarDiscord, btnApagarSeasons, btnExportarSeasons });
            painelTopo.Controls.Add(grpLimpeza);

            // PAINEL DE FILTROS DA GRID
            pnlFiltros = new Panel { Dock = DockStyle.Top, Height = 84, BackColor = Color.FromArgb(45, 45, 55), BorderStyle = BorderStyle.FixedSingle };
            this.Controls.Add(pnlFiltros);

            chkApenasIdentificados = new CheckBox { Location = new Point(15, 15), AutoSize = true, Checked = false, ForeColor = Color.White, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
            chkFiltroNaoIdentificados = new CheckBox { Location = new Point(350, 15), AutoSize = true, Checked = false, ForeColor = Color.White, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
            chkFiltroNaoIdentificados.CheckedChanged += ChkFiltroNaoIdentificados_CheckedChanged;

            btnCorrigirSelecionados = new Button { Location = new Point(650, 10), Size = new Size(200, 30), BackColor = Color.FromArgb(60, 60, 0), ForeColor = Color.Yellow, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
            btnCorrigirSelecionados.Click += BtnCorrigirSelecionados_Click;

            btnUndo = new Button { Location = new Point(870, 10), Size = new Size(90, 30), BackColor = Color.FromArgb(100, 100, 100), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
            btnUndo.Click += BtnUndo_Click;

            btnRedo = new Button { Location = new Point(970, 10), Size = new Size(90, 30), BackColor = Color.FromArgb(100, 100, 100), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
            btnRedo.Click += BtnRedo_Click;

            chkBackup = new CheckBox { Location = new Point(1070, 15), AutoSize = true, Checked = _config.SempreCriarBackup, ForeColor = Color.LightGreen, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
            chkBackup.CheckedChanged += ChkBackup_CheckedChanged;

            chkApagarBlapRpy = new CheckBox { Location = new Point(1200, 15), AutoSize = true, Checked = true, ForeColor = Color.Orange, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };

            chkExportarLog = new CheckBox { Location = new Point(1330, 15), AutoSize = true, Checked = false, ForeColor = Color.Cyan, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };

            btnTestarData = new Button { Location = new Point(1450, 10), Size = new Size(100, 25), BackColor = Color.FromArgb(60, 60, 60), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnTestarData.Click += BtnTestarData_Click;

            // ---- segunda linha da barra ----
            btnImportarCatalogo = new Button
            {
                Text = "📥 Catálogo iRacing",
                Location = new Point(15, 48),
                Size = new Size(170, 26),
                BackColor = Color.FromArgb(40, 90, 40),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnImportarCatalogo.Click += BtnImportarCatalogo_Click;

            btnExportarNaoIdentificados = new Button
            {
                Text = "📤 Exportar não identificados",
                Location = new Point(195, 48),
                Size = new Size(230, 26),
                BackColor = Color.FromArgb(120, 80, 0),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnExportarNaoIdentificados.Click += BtnExportarNaoIdentificados_Click;

            btnPadronizarPastas = new Button
            {
                Text = "🧹 Padronizar pastas",
                Location = new Point(435, 48),
                Size = new Size(175, 26),
                BackColor = Color.FromArgb(70, 60, 110),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnPadronizarPastas.Click += BtnPadronizarPastas_Click;

            chkApagarPastasVazias = new CheckBox
            {
                Text = "apagar pastas vazias ao final",
                Location = new Point(820, 51),
                AutoSize = true,
                Checked = true,
                ForeColor = Color.Gainsboro
            };

            btnApagarSelecionados = new Button
            {
                Text = "🗑️ Apagar selecionados",
                Location = new Point(620, 48),
                Size = new Size(190, 26),
                BackColor = Color.FromArgb(120, 30, 30),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnApagarSelecionados.Click += BtnApagarSelecionados_Click;

            chkRemoverDuplicatas = new CheckBox
            {
                Text = "remover duplicatas exatas",
                Location = new Point(1030, 51),
                AutoSize = true,
                Checked = false,
                ForeColor = Color.Gainsboro
            };

            chkCopiarStoNoPacote = new CheckBox
            {
                Text = "copiar os .sto no pacote",
                Location = new Point(1220, 51),
                AutoSize = true,
                Checked = true,
                ForeColor = Color.Gainsboro
            };

            // ---- terceira linha: limpeza avancada ----
            btnCorrigirTrackTitan = new Button
            {
                Text = "🏁 Corrigir Track Titan",
                Location = new Point(15, 82),
                Size = new Size(190, 26),
                BackColor = Color.FromArgb(30, 110, 60),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnCorrigirTrackTitan.Click += BtnCorrigirTrackTitan_Click;

            btnListarDuplicatas = new Button
            {
                Text = "👯 Duplicatas",
                Location = new Point(215, 82),
                Size = new Size(170, 26),
                BackColor = Color.FromArgb(70, 60, 110),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnListarDuplicatas.Click += BtnListarDuplicatas_Click;

            btnVerificarBackups = new Button
            {
                Text = "🗄️ Backups",
                Location = new Point(395, 82),
                Size = new Size(170, 26),
                BackColor = Color.FromArgb(120, 80, 0),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnVerificarBackups.Click += BtnVerificarBackups_Click;

            btnApagarPastasVaziasAgora = new Button
            {
                Text = "📁 Apagar pastas vazias",
                Location = new Point(575, 82),
                Size = new Size(200, 26),
                BackColor = Color.FromArgb(60, 60, 60),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnApagarPastasVaziasAgora.Click += BtnApagarPastasVaziasAgora_Click;

            pnlFiltros.Height = 118;
            pnlFiltros.Controls.AddRange(new Control[] { chkApenasIdentificados, chkFiltroNaoIdentificados, btnCorrigirSelecionados, btnUndo, btnRedo, chkBackup, chkApagarBlapRpy, chkExportarLog, btnTestarData, btnImportarCatalogo, btnExportarNaoIdentificados, btnPadronizarPastas, btnApagarSelecionados, chkApagarPastasVazias, chkRemoverDuplicatas, chkCopiarStoNoPacote,
                btnCorrigirTrackTitan, btnListarDuplicatas, btnVerificarBackups, btnApagarPastasVaziasAgora });

            // GRID INFERIOR
            gridSetups = new DataGridView();
            gridSetups.Dock = DockStyle.Fill;
            gridSetups.AllowUserToAddRows = false;
            gridSetups.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            gridSetups.ReadOnly = true;
            gridSetups.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            gridSetups.RowHeadersVisible = false;
            gridSetups.BackgroundColor = Color.FromArgb(25, 25, 30);
            gridSetups.CellFormatting += GridSetups_CellFormatting;
            gridSetups.ColumnHeaderMouseClick += GridSetups_ColumnHeaderMouseClick;

            this.Controls.Add(gridSetups);
            gridSetups.BringToFront();
        }

        private void AlterarIdioma(string novoIdioma)
        {
            idiomaAtual = novoIdioma;
            try { File.WriteAllText(configPath, idiomaAtual); } catch { }
            AtualizarTextosIdioma();
        }

        private void AtualizarTextosIdioma()
        {
            if (idiomaAtual == "EN")
            {
                grpOrganizar.Text = "1. SCAN & ORGANIZE";
                lblOrigem.Text = "Source Path:";
                btnProcurar.Text = "Browse";
                lblEnvio.Text = "📤 Export Folder (for Discord):";
                btnProcurarEnvio.Text = "Browse";
                chkOrganizarEnvio.Text = "Organize for Discord export";
                lblPreset.Text = "Organization Preset:";
                btnGerenciarPresets.Text = "Manage";
                rdoMover.Text = "Move (Clean source)";
                rdoCopiar.Text = "Copy";
                chkLoja.Text = "Create \\Store\\ folder";
                chkSeason.Text = "Create \\Season\\ folder";
                btnEscanear.Text = "1. SCAN";
                btnOrganizar.Text = "2. ORGANIZE FILES";
                btnUndo.Text = "↶ UNDO";
                btnRedo.Text = "↷ REDO";

                grpRenomear.Text = "2. RENAME IN PLACE";
                lblInfoRen.Text = "Applies standard nomenclature to items in the table, keeping them in their current folders.";
                chkRenLoja.Text = "Include Store";
                chkRenCarro.Text = "Include Car";
                chkRenPista.Text = "Include Track";
                chkRenSeason.Text = "Include Season";
                chkRenType.Text = "Include Type (Q/R)";
                btnExecutarRenomeacao.Text = "EXECUTE RENAME";

                grpLimpeza.Text = "3. SEASONS / WEEKS";
                btnBuscarSeasons.Text = "1. LIST SEASONS";
                btnExportarDiscord.Text = "📦 PACKAGE FOR DISCORD (.zip + message)";
                btnApagarSeasons.Text = "2. DELETE SELECTED";
                btnExportarSeasons.Text = "3. EXPORT SELECTED";
                btnCorrigirTrackTitan.Text = "🏁 Fix Track Titan";
                btnListarDuplicatas.Text = "👯 Duplicates";
                btnVerificarBackups.Text = "🗄️ Backups";
                btnApagarPastasVaziasAgora.Text = "📁 Delete empty folders";

                chkApenasIdentificados.Text = "Organize/Rename ONLY Identified";
                chkFiltroNaoIdentificados.Text = "Show ONLY Unidentified on screen";
                btnCorrigirSelecionados.Text = "FIX SELECTED";
                chkBackup.Text = "Auto Backup";
                chkApagarBlapRpy.Text = idiomaAtual == "EN" ? "Delete .blap/.rpy" : "Apagar .blap/.rpy";
                chkExportarLog.Text = idiomaAtual == "EN" ? "Export Log" : "Exportar Log";
                btnTestarData.Text = idiomaAtual == "EN" ? "Test Date" : "Testar Data";
            }
            else
            {
                grpOrganizar.Text = "1. ESCANEAR E ORGANIZAR";
                lblOrigem.Text = "Caminho de Origem:";
                btnProcurar.Text = "Procurar";
                lblEnvio.Text = "📤 Pasta de Exportação (para Discord):";
                btnProcurarEnvio.Text = "Procurar";
                chkOrganizarEnvio.Text = "Organizar para exportação Discord";
                lblPreset.Text = "Preset de Organização:";
                btnGerenciarPresets.Text = "Gerenciar";
                rdoMover.Text = "Mover (Limpar origem)";
                rdoCopiar.Text = "Copiar";
                chkLoja.Text = "Criar subpasta \\Loja\\";
                chkSeason.Text = "Criar subpasta \\Season\\";
                btnEscanear.Text = "1. ESCANEAR";
                btnOrganizar.Text = "2. ORGANIZAR ARQUIVOS";
                btnUndo.Text = "↶ DESFAZER";
                btnRedo.Text = "↷ REFAZER";

                grpRenomear.Text = "2. RENOMEAR NO LOCAL";
                lblInfoRen.Text = "Aplica a nomenclatura padrão aos arquivos encontrados na tabela, mantendo-os EXATAMENTE nas pastas atuais.";
                chkRenLoja.Text = "Incluir Loja (Ex: HYMO)";
                chkRenCarro.Text = "Incluir Carro";
                chkRenPista.Text = "Incluir Pista";
                chkRenSeason.Text = "Incluir Season";
                chkRenType.Text = "Incluir Tipo (Q/R)";
                btnExecutarRenomeacao.Text = "EXECUTAR RENOMEAÇÃO";

                grpLimpeza.Text = "3. SEASONS / SEMANAS";
                btnBuscarSeasons.Text = "1. LISTAR SEASONS";
                btnExportarDiscord.Text = "📦 PACOTE PARA DISCORD (.zip + mensagem)";
                btnApagarSeasons.Text = "2. APAGAR SELECIONADAS";
                btnExportarSeasons.Text = "3. EXPORTAR SELECIONADAS";
                btnCorrigirTrackTitan.Text = "🏁 Corrigir Track Titan";
                btnListarDuplicatas.Text = "👯 Duplicatas";
                btnVerificarBackups.Text = "🗄️ Backups";
                btnApagarPastasVaziasAgora.Text = "📁 Apagar pastas vazias";

                chkApenasIdentificados.Text = "Organizar/Renomear APENAS Identificados";
                chkFiltroNaoIdentificados.Text = "Mostrar SÓ Não Identificados na tela";
                btnCorrigirSelecionados.Text = "CORRIGIR SELECIONADOS";
                chkBackup.Text = "Auto Backup";
                chkApagarBlapRpy.Text = idiomaAtual == "EN" ? "Delete .blap/.rpy" : "Apagar .blap/.rpy";
                chkExportarLog.Text = idiomaAtual == "EN" ? "Export Log" : "Exportar Log";
                btnTestarData.Text = idiomaAtual == "EN" ? "Test Date" : "Testar Data";
            }

            CarregarPresetsComboBox();
        }

        private void AbrirJanelaSobre(object sender, EventArgs e)
        {
            using (Form frmSobre = new Form())
            {
                frmSobre.Text = idiomaAtual == "EN" ? "About - Sinister Setup Manager" : "Sobre - Sinister Setup Manager";
                frmSobre.Size = new Size(500, 320);
                frmSobre.StartPosition = FormStartPosition.CenterParent;
                frmSobre.FormBorderStyle = FormBorderStyle.FixedDialog;
                frmSobre.MaximizeBox = false; frmSobre.MinimizeBox = false;
                frmSobre.BackColor = Color.FromArgb(30, 30, 38);
                frmSobre.ForeColor = Color.White;

                Label lblTitulo = new Label { Text = "Sinister Setup Manager", Font = new Font("Segoe UI", 13, FontStyle.Bold), ForeColor = Color.FromArgb(215, 25, 32), Location = new Point(25, 20), AutoSize = true };

                string textoDescricao = idiomaAtual == "EN"
                    ? "Developed to organize, clean, and manage your racing simulator setup files efficiently and automatically, optimizing your garage for peak performance."
                    : "Desenvolvido para organizar, limpar e gerenciar seus arquivos de setup de simuladores de corrida com máxima eficiência, mantendo sua garagem pronta para a pista.";

                Label lblDesc = new Label { Text = textoDescricao, Location = new Point(25, 60), Size = new Size(430, 50), Font = new Font("Segoe UI", 9.5f) };

                Label lblAutor = new Label { Text = "Developed by Rene Oliveira | Sinister Race Team", Location = new Point(25, 120), Size = new Size(430, 25), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = Color.Yellow };

                string textoCoffee = idiomaAtual == "EN" ? "☕ Feel free to buy me a coffee:" : "☕ Sinta-se livre para pagar um café:";
                Label lblCoffee = new Label { Text = textoCoffee, Location = new Point(25, 165), Size = new Size(430, 20), Font = new Font("Segoe UI", 9.5f) };

                LinkLabel lnkCoffee = new LinkLabel { Text = "https://www.buymeacoffee.com/seuusuario", Location = new Point(25, 190), Size = new Size(430, 25), LinkColor = Color.Cyan, Font = new Font("Segoe UI", 9.5f, FontStyle.Underline) };
                lnkCoffee.LinkClicked += (s, ev) => {
                    try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(lnkCoffee.Text) { UseShellExecute = true }); } catch { }
                };

                Button btnFechar = new Button { Text = idiomaAtual == "EN" ? "Close" : "Fechar", Location = new Point(350, 230), Size = new Size(100, 35), BackColor = Color.FromArgb(60, 60, 60), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
                btnFechar.Click += (s, ev) => frmSobre.Close();

                frmSobre.Controls.AddRange(new Control[] { lblTitulo, lblDesc, lblAutor, lblCoffee, lnkCoffee, btnFechar });
                frmSobre.ShowDialog();
            }
        }

        private void BtnProcurar_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dlg = new FolderBrowserDialog())
            {
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    txtCaminhoOrigem.Text = dlg.SelectedPath;
                    _config.CaminhoOrigemPadrao = dlg.SelectedPath;
                    _config.Salvar();
                }
            }
        }

        private void BtnProcurarEnvio_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dlg = new FolderBrowserDialog())
            {
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    txtPastaEnvio.Text = dlg.SelectedPath;
                }
            }
        }

        private void BtnEscanear_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtCaminhoOrigem.Text) || !Directory.Exists(txtCaminhoOrigem.Text))
            {
                MessageBox.Show(idiomaAtual == "EN" ? "Invalid source path." : "Caminho de origem inválido.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Limpar log anterior
            scanner.Logger.LimparLog();

            ultimosResultados = scanner.EscanearPasta(txtCaminhoOrigem.Text);
            chkFiltroNaoIdentificados.Checked = false;
            gridSetups.DataSource = new BindingList<SetupItem>(ultimosResultados);

            var naoIdentificados = ultimosResultados.Where(x => string.IsNullOrEmpty(x.Carro) || string.IsNullOrEmpty(x.Pista)).ToList();

            // Salvar log automaticamente se checkbox marcado
            if (chkExportarLog.Checked)
            {
                scanner.Logger.SalvarLog();
                string logRelatorio = scanner.Logger.GerarRelatorioTexto();
                string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "detection_log.txt");
                File.WriteAllText(logPath, logRelatorio);
                MessageBox.Show(idiomaAtual == "EN" ? $"Scan completed!\n{ultimosResultados.Count} setups found.\nLog saved to: {logPath}" : $"Escanear concluído!\n{ultimosResultados.Count} setups encontrados.\nLog salvo em: {logPath}", "Sucesso", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else if (naoIdentificados.Count > 0)
            {
                MessageBox.Show(idiomaAtual == "EN" ? $"Scan completed!\nFound {naoIdentificados.Count} unidentified files." : $"Escaneamento concluído!\nForam encontrados {naoIdentificados.Count} arquivos não identificados.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            else
            {
                MessageBox.Show(idiomaAtual == "EN" ? $"Scan completed with success!\nFound and identified: {ultimosResultados.Count} setups." : $"Escaneamento concluído com sucesso!\nEncontrados e identificados: {ultimosResultados.Count} setups.", "Sucesso", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            // Re-escaneamentos internos (depois de organizar, apagar...) nao perguntam de novo
            if (sender == btnEscanear)
                SugerirLimpezaAposEscanear(txtCaminhoOrigem.Text);
        }

        // 1. ORGANIZAR
        private void BtnOrganizar_Click(object sender, EventArgs e)
        {
            if (ultimosResultados.Count == 0)
            {
                MessageBox.Show(idiomaAtual == "EN" ? "No setups scanned. Click Scan first." : "Nenhum setup escanado para organizar.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Atualizar preset com estado atual dos controles
            AtualizarPresetDosControles();

            var lista = chkApenasIdentificados.Checked
                ? ultimosResultados.Where(x => !string.IsNullOrEmpty(x.Carro) && !string.IsNullOrEmpty(x.Pista)).ToList()
                : ultimosResultados;

            if (lista.Count == 0) return;

            try
            {
                string pastaDestinoBase = null;

                // Se marcado para organizar para envio, usa a pasta de envio
                if (chkOrganizarEnvio.Checked)
                {
                    pastaDestinoBase = txtPastaEnvio.Text;
                    if (string.IsNullOrEmpty(pastaDestinoBase))
                    {
                        MessageBox.Show(idiomaAtual == "EN" ? "Please specify an export folder." : "Por favor, especifique uma pasta de exportação.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    // Criar pasta automaticamente se não existir
                    if (!Directory.Exists(pastaDestinoBase))
                    {
                        try
                        {
                            Directory.CreateDirectory(pastaDestinoBase);
                            Console.WriteLine($"Pasta de exportação criada automaticamente: {pastaDestinoBase}");
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show(idiomaAtual == "EN" ? $"Error creating export folder: {ex.Message}" : $"Erro ao criar pasta de exportação: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return;
                        }
                    }
                }
                else
                {
                    pastaDestinoBase = _presetAtual.ModoDestino == 1 ? txtCaminhoOrigem.Text : null;
                }

                _organizador.OrganizarArquivos(lista, _presetAtual, pastaDestinoBase, chkApagarBlapRpy.Checked);
                var resumoOrg = _organizador.Resultado;

                // Mover deixa pastas vazias para tras
                int vaziasRemovidas = 0;
                if (chkApagarPastasVazias.Checked && _presetAtual.MoverArquivos)
                {
                    string raizLimpeza = pastaDestinoBase ?? txtCaminhoOrigem.Text;
                    if (!string.IsNullOrWhiteSpace(raizLimpeza) && Directory.Exists(raizLimpeza))
                        vaziasRemovidas = NormalizadorPastas.RemoverPastasVazias(raizLimpeza, simular: false).Removidas;
                }

                string mensagem = chkOrganizarEnvio.Checked
                    ? (idiomaAtual == "EN" ? $"Export completed!\n{lista.Count} setups ready for Discord." : $"Exportação concluída!\n{lista.Count} setups prontos para Discord.")
                    : (idiomaAtual == "EN" ? $"Organization completed with success!\n{lista.Count} setups were allocated." : $"Organização concluída com êxito!\n{lista.Count} setups foram alocados em suas respectivas pastas.");

                mensagem += "\n\n" + resumoOrg.Resumo();
                if (vaziasRemovidas > 0) mensagem += $"\n{vaziasRemovidas} pasta(s) vazia(s) removida(s)";
                if (resumoOrg.Erros > 0)
                    mensagem += "\n\nErros:\n  " + string.Join("\n  ", resumoOrg.MensagensErro.Take(5));

                MessageBox.Show(mensagem, "Sucesso", MessageBoxButtons.OK,
                    resumoOrg.Erros > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);

                AtualizarBotoesUndoRedo();
                BtnEscanear_Click(sender, e);
            }
            catch (Exception ex)
            {
                MessageBox.Show(idiomaAtual == "EN" ? $"Error during organization: {ex.Message}" : $"Erro durante organização: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // 2. RENOMEAR NO LOCAL
        private void BtnExecutarRenomeacao_Click(object sender, EventArgs e)
        {
            if (ultimosResultados.Count == 0)
            {
                MessageBox.Show(idiomaAtual == "EN" ? "No setups scanned to rename." : "Nenhum setup escanado para renomear.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var lista = chkApenasIdentificados.Checked
                ? ultimosResultados.Where(x => !string.IsNullOrEmpty(x.Carro) && !string.IsNullOrEmpty(x.Pista)).ToList()
                : ultimosResultados;

            if (lista.Count == 0) return;

            try
            {
                // Criar preset temporário para renomeação
                var presetRenomeacao = new OrganizacaoPreset
                {
                    CriarPastaLoja = chkRenLoja.Checked,
                    CriarPastaSeason = chkRenSeason.Checked,
                    LojaPadrao = _presetAtual.LojaPadrao,
                    SeasonPadrao = _presetAtual.SeasonPadrao
                };

                _organizador.RenomearArquivos(lista, presetRenomeacao);

                MessageBox.Show(idiomaAtual == "EN" ? $"Rename completed with success!\n{lista.Count} files renamed." : $"Renomeação limpa concluída com êxito!\n{lista.Count} arquivos receberam a nova nomenclatura.", "Sucesso", MessageBoxButtons.OK, MessageBoxIcon.Information);

                AtualizarBotoesUndoRedo();
                BtnEscanear_Click(sender, e);
            }
            catch (Exception ex)
            {
                MessageBox.Show(idiomaAtual == "EN" ? $"Error during rename: {ex.Message}" : $"Erro durante renomeação: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // 3. SEASONS / SEMANAS: listar, filtrar por season, marcar semanas
        private class ItemSeason
        {
            public string Chave { get; set; }
            public int Quantidade { get; set; }
            public override string ToString() => $"{Chave}    ({Quantidade} setup{(Quantidade == 1 ? "" : "s")})";
        }

        private const string FiltroTodas = "— todas —";

        private void BtnBuscarSeasons_Click(object sender, EventArgs e)
        {
            if (ultimosResultados.Count == 0)
            {
                MessageBox.Show(idiomaAtual == "EN" ? "Scan first to load setups." : "Escaneie a pasta primeiro para carregar os setups.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // Marcacoes antigas de chaves que nao existem mais saem
            var existentes = new HashSet<string>(ultimosResultados.Select(x => x.SeasonSemanaChave), StringComparer.OrdinalIgnoreCase);
            _seasonsMarcadas.RemoveWhere(k => !existentes.Contains(k));

            var seasons = ultimosResultados
                .Where(x => !string.IsNullOrEmpty(x.Season))
                .Select(x => x.Season)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(x => x)
                .ToList();

            cmbSeasonFiltro.Items.Clear();
            cmbSeasonFiltro.Items.Add(FiltroTodas);
            foreach (var s in seasons) cmbSeasonFiltro.Items.Add(s);
            cmbSeasonFiltro.SelectedIndex = seasons.Count > 0 ? 1 : 0;   // abre na season mais recente
            PreencherListaSeasons();

            int chaves = ultimosResultados.Select(x => x.SeasonSemanaChave).Where(k => !string.IsNullOrEmpty(k)).Distinct().Count();
            int semSeason = ultimosResultados.Count(x => string.IsNullOrEmpty(x.SeasonSemanaChave));

            if (chaves == 0)
                MessageBox.Show(idiomaAtual == "EN" ? "No seasons detected." : "Nenhuma marcação de Season foi detectada.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            else if (semSeason > 0)
                MessageBox.Show(
                    idiomaAtual == "EN"
                        ? $"{chaves} season/week combination(s) in {seasons.Count} season(s).\n{semSeason} setup(s) have no season in the name or folder and never show up here."
                        : $"{chaves} combinação(ões) de season/semana em {seasons.Count} season(s).\n{semSeason} setup(s) não têm season no nome nem na pasta e nunca entram nesta lista.",
                    "Seasons", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        /// <summary>Mostra as semanas da season escolhida no filtro, mantendo as marcas.</summary>
        private void PreencherListaSeasons()
        {
            string filtro = cmbSeasonFiltro.SelectedItem?.ToString() ?? FiltroTodas;

            var grupos = ultimosResultados
                .Where(x => !string.IsNullOrEmpty(x.SeasonSemanaChave))
                .Where(x => filtro == FiltroTodas || string.Equals(x.Season, filtro, StringComparison.OrdinalIgnoreCase))
                .GroupBy(x => x.SeasonSemanaChave, StringComparer.OrdinalIgnoreCase)
                .OrderBy(g => g.Key)
                .ToList();

            _preenchendoListaSeasons = true;
            try
            {
                chkListSeasons.BeginUpdate();
                chkListSeasons.Items.Clear();
                foreach (var g in grupos)
                {
                    int idx = chkListSeasons.Items.Add(new ItemSeason { Chave = g.Key, Quantidade = g.Count() });
                    if (_seasonsMarcadas.Contains(g.Key)) chkListSeasons.SetItemChecked(idx, true);
                }
            }
            finally
            {
                chkListSeasons.EndUpdate();
                _preenchendoListaSeasons = false;
            }
        }

        private void ChkListSeasons_ItemCheck(object sender, ItemCheckEventArgs e)
        {
            if (_preenchendoListaSeasons) return;
            if (chkListSeasons.Items[e.Index] is not ItemSeason item) return;

            if (e.NewValue == CheckState.Checked) _seasonsMarcadas.Add(item.Chave);
            else _seasonsMarcadas.Remove(item.Chave);
        }

        /// <summary>Itens escaneados cuja chave season/semana esta marcada (em qualquer filtro).</summary>
        private List<SetupItem> ItensDasSeasonsMarcadas()
        {
            return ultimosResultados.Where(x => _seasonsMarcadas.Contains(x.SeasonSemanaChave)).ToList();
        }

        private void BtnApagarSeasons_Click(object sender, EventArgs e)
        {
            if (_seasonsMarcadas.Count == 0)
            {
                MessageBox.Show(idiomaAtual == "EN" ? "Check at least one season." : "Marque pelo menos uma Season na lista.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var itens = ItensDasSeasonsMarcadas().Where(i => File.Exists(i.CaminhoOriginal)).ToList();

            if (itens.Count == 0)
            {
                MessageBox.Show(idiomaAtual == "EN" ? "None of the matching files exist on disk anymore." : "Nenhum dos arquivos correspondentes existe mais no disco.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var confirm = MessageBox.Show(
                (idiomaAtual == "EN"
                    ? $"WARNING: This will permanently delete {itens.Count} setup(s) from the selected season(s)/week(s). Continue?"
                    : $"AVISO: Isso vai APAGAR PERMANENTEMENTE {itens.Count} setup(s) das season(s)/semana(s) selecionadas. Deseja continuar?"),
                "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Error, MessageBoxDefaultButton.Button2);
            if (confirm != DialogResult.Yes) return;

            string backup = "";
            try { backup = new BackupManager().CriarBackupArquivos(itens.Select(i => i.CaminhoOriginal).ToArray()); }
            catch { /* segue mesmo sem backup, ja avisado pelo fluxo padrao de apagar selecionados */ }

            int apagados = 0;
            var erros = new List<string>();

            foreach (var item in itens)
            {
                try
                {
                    File.Delete(item.CaminhoOriginal);
                    apagados++;
                    ultimosResultados.Remove(item);
                }
                catch (Exception ex)
                {
                    erros.Add($"{item.NomeArquivo}: {ex.Message}");
                }
            }

            gridSetups.DataSource = new BindingList<SetupItem>(ultimosResultados);
            _seasonsMarcadas.Clear();
            PreencherListaSeasons();

            if (chkApagarPastasVazias.Checked && Directory.Exists(txtCaminhoOrigem.Text))
                NormalizadorPastas.RemoverPastasVazias(txtCaminhoOrigem.Text, simular: false);

            string msg = $"{apagados} arquivo(s) apagado(s).";
            if (!string.IsNullOrEmpty(backup)) msg += $"\n\nBackup: {backup}";
            if (erros.Count > 0) msg += "\n\nNão foi possível apagar:\n  " + string.Join("\n  ", erros.Take(5));

            MessageBox.Show(msg, "Sucesso", MessageBoxButtons.OK, erros.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }

        /// <summary>
        /// Exporta (SEMPRE copia, nunca move nem apaga a origem) os setups das
        /// season(s)/semana(s) marcadas para carro\pista\arquivo.sto, sem pasta de
        /// loja nem de season - o padrão que o Rene pediu para a pasta definitiva.
        /// </summary>
        private void BtnExportarSeasons_Click(object sender, EventArgs e)
        {
            if (_seasonsMarcadas.Count == 0)
            {
                MessageBox.Show(idiomaAtual == "EN" ? "Check at least one season." : "Marque pelo menos uma Season/Semana na lista.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var todos = ItensDasSeasonsMarcadas();
            var prontos = todos.Where(i => !string.IsNullOrEmpty(i.Carro) && !string.IsNullOrEmpty(i.Pista) && File.Exists(i.CaminhoOriginal)).ToList();
            int semCarroPista = todos.Count - prontos.Count;

            if (prontos.Count == 0)
            {
                MessageBox.Show(
                    idiomaAtual == "EN" ? "None of the matching setups have both car and track identified." : "Nenhum dos setups marcados tem carro e pista identificados.",
                    "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string destinoPadrao = _config.CaminhoOrigemPadrao;
            using var fbd = new FolderBrowserDialog
            {
                Description = idiomaAtual == "EN"
                    ? "Select the destination iRacing setups folder (car\\track structure)"
                    : "Selecione a pasta destino (estrutura carro\\pista)",
                SelectedPath = Directory.Exists(destinoPadrao) ? destinoPadrao : ""
            };
            if (fbd.ShowDialog() != DialogResult.OK) return;
            string destinoBase = fbd.SelectedPath;

            string aviso = semCarroPista > 0
                ? (idiomaAtual == "EN"
                    ? $"\n\n{semCarroPista} setup(s) skipped (missing car or track - fix them first)."
                    : $"\n\n{semCarroPista} setup(s) ficarão de fora (sem carro ou pista - corrija antes pelo botão Corrigir Selecionados).")
                : "";

            var confirm = MessageBox.Show(
                (idiomaAtual == "EN"
                    ? $"Copy {prontos.Count} setup(s) to:\n{destinoBase}\n\nStructure: car\\track\\file.sto (no store or season folders).{aviso}\n\nContinue?"
                    : $"Copiar {prontos.Count} setup(s) para:\n{destinoBase}\n\nEstrutura: carro\\pista\\arquivo.sto (sem pasta de loja nem de season).{aviso}\n\nContinuar?"),
                "Exportar seasons selecionadas", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            int copiados = 0, jaExistiam = 0, comHash = 0;
            var erros = new List<string>();

            foreach (var item in prontos)
            {
                try
                {
                    string pastaDestino = Path.Combine(destinoBase, item.Carro.Replace('\\', Path.DirectorySeparatorChar), item.Pista.Replace('\\', Path.DirectorySeparatorChar));
                    Directory.CreateDirectory(pastaDestino);

                    string nomeArquivo = !string.IsNullOrEmpty(item.NovoNome) ? item.NovoNome : Path.GetFileName(item.CaminhoOriginal);
                    string caminhoDestino = Path.Combine(pastaDestino, nomeArquivo);

                    if (SetupOrganizador.MesmoArquivo(item.CaminhoOriginal, caminhoDestino))
                    {
                        jaExistiam++;
                        continue;
                    }

                    if (File.Exists(caminhoDestino))
                    {
                        if (SetupOrganizador.ArquivosIdenticos(item.CaminhoOriginal, caminhoDestino))
                        {
                            jaExistiam++;
                            continue;
                        }

                        caminhoDestino = SetupOrganizador.CaminhoComHash(caminhoDestino, item.CaminhoOriginal);
                        if (File.Exists(caminhoDestino)) { jaExistiam++; continue; }
                        comHash++;
                    }

                    File.Copy(item.CaminhoOriginal, caminhoDestino);
                    copiados++;
                }
                catch (Exception ex)
                {
                    erros.Add($"{item.NomeArquivo}: {ex.Message}");
                }
            }

            string msg =
                $"{copiados} arquivo(s) copiado(s).\n" +
                (jaExistiam > 0 ? $"{jaExistiam} já existiam (idênticos, pulados).\n" : "") +
                (comHash > 0 ? $"{comHash} com nome repetido (sufixo de conteúdo aplicado).\n" : "") +
                (semCarroPista > 0 ? $"{semCarroPista} ficaram de fora (sem carro ou pista).\n" : "");
            if (erros.Count > 0) msg += "\nErros:\n  " + string.Join("\n  ", erros.Take(5));

            MessageBox.Show(msg, "Exportação concluída", MessageBoxButtons.OK, erros.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }


        // =====================================================================
        // PACOTE PARA DISCORD
        // =====================================================================
        private void BtnExportarDiscord_Click(object sender, EventArgs e)
        {
            if (_seasonsMarcadas.Count == 0)
            {
                MessageBox.Show(idiomaAtual == "EN" ? "List the seasons and check at least one week." : "Liste as seasons e marque pelo menos uma semana.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var itens = ItensDasSeasonsMarcadas();
            string pastaSaida = !string.IsNullOrWhiteSpace(txtPastaEnvio.Text)
                ? txtPastaEnvio.Text
                : Path.Combine(ExportadorNaoIdentificados.PastaDownloads(), "SinisterSetupManager");

            ExportadorDiscord.Resultado r;
            try
            {
                Cursor = Cursors.WaitCursor;
                r = ExportadorDiscord.Exportar(itens, _seasonsMarcadas.OrderBy(k => k), pastaSaida);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao montar o pacote: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            finally
            {
                Cursor = Cursors.Default;
            }

            if (r.Arquivos == 0)
            {
                MessageBox.Show(
                    idiomaAtual == "EN" ? "None of the checked setups have both car and track identified."
                                        : "Nenhum dos setups marcados tem carro e pista identificados.",
                    "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            bool copiado = false;
            try { Clipboard.SetText(r.TextoMensagem); copiado = true; } catch { }

            var msg = new System.Text.StringBuilder();
            msg.AppendLine($"Pacote pronto: {r.Arquivos} setup(s), {r.Carros} carro(s), {r.Pistas} pista(s).");
            msg.AppendLine();
            msg.AppendLine($"📦 {Path.GetFileName(r.CaminhoZip)}  ({r.TamanhoZip / 1024} KB)");
            msg.AppendLine($"📝 {Path.GetFileName(r.CaminhoTexto)}");
            msg.AppendLine($"em {Path.GetDirectoryName(r.CaminhoZip)}");
            msg.AppendLine();
            msg.AppendLine(copiado
                ? "A mensagem já está copiada: no Discord é só colar (Ctrl+V) e arrastar o .zip."
                : "Abra o .txt para copiar a mensagem.");
            if (r.PassaDoLimiteDoDiscord)
                msg.AppendLine("\n⚠️ O zip passa de 10 MB - o limite de anexo da conta gratuita do Discord. Marque menos semanas.");
            if (r.SemCarroOuPista > 0)
                msg.AppendLine($"\n{r.SemCarroOuPista} setup(s) ficaram de fora (sem carro ou pista).");
            if (r.DuplicadosIgnorados > 0)
                msg.AppendLine($"{r.DuplicadosIgnorados} cópia(s) idêntica(s) entraram uma vez só.");
            if (r.Erros.Count > 0)
                msg.AppendLine("\nErros:\n  " + string.Join("\n  ", r.Erros.Take(5)));

            MessageBox.Show(msg.ToString(), "Discord", MessageBoxButtons.OK, MessageBoxIcon.Information);
            AbrirNoExplorer(r.CaminhoZip);
        }

        // =====================================================================
        // UTILITARIOS DOS DIALOGOS
        // =====================================================================
        private static void AbrirNoExplorer(string caminho)
        {
            try
            {
                if (File.Exists(caminho) || Directory.Exists(caminho))
                    System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{caminho}\"");
            }
            catch { }
        }

        private Form CriarDialogo(string titulo, int largura, int altura)
        {
            return new Form
            {
                Text = titulo,
                Size = new Size(largura, altura),
                MinimumSize = new Size(700, 450),
                StartPosition = FormStartPosition.CenterParent,
                BackColor = Color.FromArgb(30, 30, 38),
                ForeColor = Color.White,
                FormBorderStyle = FormBorderStyle.Sizable,
                MinimizeBox = false,
                ShowInTaskbar = false
            };
        }

        /// <summary>Grade com coluna de marcar na frente; so a caixa de marcar e editavel.</summary>
        private static DataGridView CriarGradeDialogo(string cabecalhoMarcar)
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                RowHeadersVisible = false,
                BackgroundColor = Color.FromArgb(25, 25, 30),
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                EditMode = DataGridViewEditMode.EditOnEnter
            };
            grid.DefaultCellStyle.BackColor = Color.FromArgb(35, 35, 42);
            grid.DefaultCellStyle.ForeColor = Color.White;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(60, 70, 110);
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(45, 45, 55);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.EnableHeadersVisualStyles = false;

            grid.Columns.Add(new DataGridViewCheckBoxColumn
            {
                Name = "Sel",
                HeaderText = cabecalhoMarcar,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                Width = 60
            });

            // Confirma o clique na caixa na hora (senao o valor so muda ao sair da celula)
            grid.CurrentCellDirtyStateChanged += (s, e) =>
            {
                if (grid.IsCurrentCellDirty) grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            return grid;
        }

        private static DataGridViewTextBoxColumn ColunaTexto(string nome, string cabecalho, int peso)
        {
            return new DataGridViewTextBoxColumn { Name = nome, HeaderText = cabecalho, ReadOnly = true, FillWeight = peso };
        }

        private static bool Marcada(DataGridViewRow row) => row.Cells["Sel"].Value is bool b && b;

        private static Button BotaoDialogo(string texto, Color cor, int largura = 180)
        {
            return new Button { Text = texto, Size = new Size(largura, 34), BackColor = cor, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Margin = new Padding(0, 0, 10, 0) };
        }

        private string RaizOuPerguntar()
        {
            string raiz = txtCaminhoOrigem.Text;
            if (!string.IsNullOrWhiteSpace(raiz) && Directory.Exists(raiz)) return raiz;

            using var fbd = new FolderBrowserDialog
            {
                Description = idiomaAtual == "EN" ? "Select your iRacing setups folder" : "Selecione a sua pasta setups do iRacing"
            };
            return fbd.ShowDialog() == DialogResult.OK ? fbd.SelectedPath : null;
        }

        private static string Relativo(string raiz, string caminho)
        {
            try { return Path.GetRelativePath(raiz, caminho); } catch { return caminho; }
        }

        private static string Tamanho(long bytes) =>
            bytes >= 1024 * 1024 ? $"{bytes / 1024.0 / 1024.0:0.0} MB" : $"{Math.Max(1, bytes / 1024)} KB";

        // =====================================================================
        // TRACK TITAN
        // =====================================================================
        private void BtnCorrigirTrackTitan_Click(object sender, EventArgs e)
        {
            string raiz = RaizOuPerguntar();
            if (raiz == null) return;

            List<NormalizadorPastas.AcaoTrackTitan> acoes;
            try
            {
                Cursor = Cursors.WaitCursor;
                acoes = new NormalizadorPastas(scanner.Catalog).DetectarTrackTitan(raiz);
            }
            finally { Cursor = Cursors.Default; }

            AbrirDialogoTrackTitan(raiz, acoes);
        }

        private void AbrirDialogoTrackTitan(string raiz, List<NormalizadorPastas.AcaoTrackTitan> acoes)
        {
            if (acoes == null || acoes.Count == 0)
            {
                MessageBox.Show(
                    idiomaAtual == "EN" ? "No Track Titan folders (car\\Track Titan\\year\\Season\\Week\\track) found."
                                        : "Nenhuma pasta no formato Track Titan (carro\\Track Titan\\ano\\Season\\Week\\pista) encontrada.",
                    "Track Titan", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int totalSto = acoes.Sum(a => a.ArquivosSto.Count);
            int totalConflitos = acoes.Sum(a => a.Conflitos.Count);

            using var dlg = CriarDialogo(idiomaAtual == "EN" ? "Fix Track Titan folders" : "Corrigir pastas do Track Titan", 1100, 650);

            var lblInfo = new Label
            {
                Dock = DockStyle.Top,
                Height = 62,
                ForeColor = Color.Silver,
                Padding = new Padding(10, 8, 10, 0),
                Text = idiomaAtual == "EN"
                    ? $"{acoes.Count} folder(s), {totalSto} setup(s). Checked folders go to car\\track\\file.sto - year, Season, Week and Track Titan folders are dropped, file names are kept. " +
                      "Red = car or track not identified (not touched). Non-.sto files (.blap) stay where they are." +
                      (totalConflitos > 0 ? $"\n{totalConflitos} setup(s) whose name points to a different track than the folder stay in place (see the 'Conflicts' column)." : "")
                    : $"{acoes.Count} pasta(s), {totalSto} setup(s). As marcadas vão para carro\\pista\\arquivo.sto - somem as pastas de ano, Season, Week e Track Titan; o nome do arquivo não muda. " +
                      "Vermelho = carro ou pista não identificados (não mexe). Arquivos que não são .sto (.blap) ficam onde estão." +
                      (totalConflitos > 0 ? $"\n{totalConflitos} setup(s) cujo nome indica outra pista que a da pasta ficam no lugar (coluna 'Conflitos')." : "")
            };

            var grid = CriarGradeDialogo(idiomaAtual == "EN" ? "Fix" : "Corrigir");
            grid.Columns.Add(ColunaTexto("Carro", idiomaAtual == "EN" ? "Car" : "Carro", 90));
            grid.Columns.Add(ColunaTexto("Pista", idiomaAtual == "EN" ? "Track" : "Pista", 90));
            grid.Columns.Add(ColunaTexto("PastaTT", idiomaAtual == "EN" ? "Track Titan folder" : "Pasta do Track Titan", 150));
            grid.Columns.Add(ColunaTexto("Semana", "Season/Week", 55));
            grid.Columns.Add(ColunaTexto("Qtd", ".sto", 30));
            grid.Columns.Add(ColunaTexto("Conf", idiomaAtual == "EN" ? "Conflicts" : "Conflitos", 100));

            foreach (var a in acoes)
            {
                string conflitos = a.Conflitos.Count == 0 ? ""
                    : $"{a.Conflitos.Count}: " + string.Join(", ", a.Conflitos.Values.Distinct());
                int idx = grid.Rows.Add(a.Selecionada,
                    string.IsNullOrEmpty(a.CarroOficial) ? $"??? ({a.CarroPasta})" : a.CarroOficial,
                    string.IsNullOrEmpty(a.PistaOficial) ? "???" : a.PistaOficial,
                    a.PistaTexto, a.SeasonSemana, a.ArquivosSto.Count, conflitos);
                grid.Rows[idx].Tag = a;
                grid.Rows[idx].Cells["PastaTT"].ToolTipText = a.PastaOrigem;
                if (a.Conflitos.Count > 0)
                    grid.Rows[idx].Cells["Conf"].ToolTipText = string.Join("\n", a.Conflitos.Select(kv => $"{Path.GetFileName(kv.Key)}  →  {kv.Value}"));

                if (!a.Identificada || a.ArquivosSto.Count == 0)
                {
                    grid.Rows[idx].DefaultCellStyle.ForeColor = Color.OrangeRed;
                    grid.Rows[idx].Cells["Sel"].ReadOnly = true;
                }
            }
            grid.CellDoubleClick += (s, ev) =>
            {
                if (ev.RowIndex >= 0 && grid.Rows[ev.RowIndex].Tag is NormalizadorPastas.AcaoTrackTitan a)
                    AbrirNoExplorer(a.PastaOrigem);
            };

            var rdoCopiarTT = new RadioButton { Text = idiomaAtual == "EN" ? "Copy (keep Track Titan folders)" : "Copiar (mantém as pastas do Track Titan)", AutoSize = true, ForeColor = Color.White, Margin = new Padding(0, 8, 20, 0) };
            var rdoMoverTT = new RadioButton { Text = idiomaAtual == "EN" ? "Move (empties the Track Titan folders)" : "Mover (esvazia as pastas do Track Titan)", AutoSize = true, ForeColor = Color.White, Checked = true, Margin = new Padding(0, 8, 20, 0) };

            var btnExecutar = BotaoDialogo(idiomaAtual == "EN" ? "Fix checked" : "Corrigir marcadas", Color.FromArgb(30, 110, 60), 200);
            var btnFechar = BotaoDialogo(idiomaAtual == "EN" ? "Close" : "Fechar", Color.FromArgb(60, 60, 60), 120);
            btnFechar.Click += (s, ev) => dlg.Close();

            btnExecutar.Click += (s, ev) =>
            {
                foreach (DataGridViewRow row in grid.Rows)
                    if (row.Tag is NormalizadorPastas.AcaoTrackTitan a) a.Selecionada = Marcada(row) && a.Identificada;

                var marcadas = acoes.Where(a => a.Selecionada).ToList();
                if (marcadas.Count == 0)
                {
                    MessageBox.Show(idiomaAtual == "EN" ? "Check at least one folder." : "Marque pelo menos uma pasta.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Destino: a propria pasta de setups (o normal) ou outra que o usuario escolher
                string destino = raiz;
                var escolha = MessageBox.Show(
                    idiomaAtual == "EN"
                        ? $"Put the setups in car\\track inside the same setups folder?\n\n{raiz}\n\nYes = same folder   No = choose another   Cancel = give up"
                        : $"Colocar os setups em carro\\pista dentro da mesma pasta de setups?\n\n{raiz}\n\nSim = mesma pasta   Não = escolher outra   Cancelar = desistir",
                    "Track Titan", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (escolha == DialogResult.Cancel) return;
                if (escolha == DialogResult.No)
                {
                    using var fbd = new FolderBrowserDialog { Description = idiomaAtual == "EN" ? "Destination (car\\track structure)" : "Pasta destino (estrutura carro\\pista)" };
                    if (fbd.ShowDialog() != DialogResult.OK) return;
                    destino = fbd.SelectedPath;
                }

                bool mover = rdoMoverTT.Checked;
                int qtd = marcadas.Sum(a => a.ArquivosSto.Count);
                if (MessageBox.Show(
                        (idiomaAtual == "EN" ? (mover ? "Move" : "Copy") : (mover ? "Mover" : "Copiar")) +
                        $" {qtd} setup(s) de {marcadas.Count} pasta(s) para\n{destino}\\carro\\pista ?\n\n" +
                        "Nada é sobrescrito: nome repetido com conteúdo diferente ganha um sufixo; cópia idêntica é reaproveitada.",
                        "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                    return;

                NormalizadorPastas.ResultadoTrackTitan res;
                try
                {
                    Cursor = Cursors.WaitCursor;
                    res = NormalizadorPastas.ExecutarTrackTitan(acoes, destino, mover);
                }
                finally { Cursor = Cursors.Default; }

                int vazias = 0;
                if (mover && chkApagarPastasVazias.Checked)
                    vazias = NormalizadorPastas.RemoverPastasVazias(raiz, simular: false).Removidas;

                try
                {
                    string log = Path.Combine(ExportadorNaoIdentificados.PastaDownloads(), "SinisterSetupManager",
                        "track_titan_" + DateTime.Now.ToString("yyyy-MM-dd_HHmm") + ".txt");
                    Directory.CreateDirectory(Path.GetDirectoryName(log));
                    var sb = new System.Text.StringBuilder();
                    sb.AppendLine("CORRECAO TRACK TITAN - " + DateTime.Now.ToString("dd/MM/yyyy HH:mm"));
                    sb.AppendLine(res.Resumo());
                    sb.AppendLine();
                    foreach (var a in acoes.Where(x => x.Conflitos.Count > 0))
                        foreach (var kv in a.Conflitos)
                            sb.AppendLine($"CONFLITO (ficou no lugar): {kv.Key}   pasta={a.PistaOficial}  nome={kv.Value}");
                    foreach (var linha in res.Log) sb.AppendLine(linha);
                    foreach (var erro in res.MensagensErro) sb.AppendLine("ERRO " + erro);
                    File.WriteAllText(log, sb.ToString(), new System.Text.UTF8Encoding(true));
                }
                catch { }

                MessageBox.Show(res.Resumo() + (vazias > 0 ? $"\n{vazias} pasta(s) vazia(s) removida(s)" : "") +
                                (res.Erros > 0 ? "\n\nErros:\n  " + string.Join("\n  ", res.MensagensErro.Take(5)) : "") +
                                "\n\nRelatório em Downloads\\SinisterSetupManager.",
                    "Track Titan", MessageBoxButtons.OK, res.Erros > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);

                dlg.Close();
                if (string.Equals(raiz, txtCaminhoOrigem.Text, StringComparison.OrdinalIgnoreCase))
                    BtnEscanear_Click(this, EventArgs.Empty);
            };

            var rodape = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 52, Padding = new Padding(10, 8, 10, 0), BackColor = Color.FromArgb(30, 30, 38) };
            rodape.Controls.AddRange(new Control[] { rdoMoverTT, rdoCopiarTT, btnExecutar, btnFechar });

            dlg.Controls.Add(grid);
            dlg.Controls.Add(rodape);
            dlg.Controls.Add(lblInfo);
            dlg.ShowDialog(this);
        }

        // =====================================================================
        // DUPLICATAS - ESCOLHA MANUAL
        // =====================================================================
        private void BtnListarDuplicatas_Click(object sender, EventArgs e)
        {
            string raiz = RaizOuPerguntar();
            if (raiz == null) return;

            List<NormalizadorPastas.GrupoDuplicata> grupos;
            try
            {
                Cursor = Cursors.WaitCursor;
                grupos = NormalizadorPastas.AgruparDuplicatas(raiz);
            }
            finally { Cursor = Cursors.Default; }

            if (grupos.Count == 0)
            {
                MessageBox.Show(idiomaAtual == "EN" ? "No duplicates: every .sto has unique content." : "Nenhuma duplicata: todo .sto tem conteúdo único.", "Duplicatas", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int total = grupos.Sum(g => g.Arquivos.Count);
            long sobra = grupos.Sum(g => g.Tamanho * (g.Arquivos.Count - 1));

            using var dlg = CriarDialogo(idiomaAtual == "EN" ? "Duplicate setups" : "Setups duplicados", 1100, 650);

            var lblInfo = new Label
            {
                Dock = DockStyle.Top,
                Height = 48,
                ForeColor = Color.Silver,
                Padding = new Padding(10, 8, 10, 0),
                Text = idiomaAtual == "EN"
                    ? $"{grupos.Count} group(s), {total} files with byte-for-byte identical content (~{Tamanho(sobra)} in extra copies). Suggestion: keep the shortest name of each group. Check what you want to DELETE. Double-click opens the folder."
                    : $"{grupos.Count} grupo(s), {total} arquivos com conteúdo idêntico byte a byte (~{Tamanho(sobra)} em cópias extras). Sugestão: manter o de nome mais curto de cada grupo. Marque o que quer APAGAR. Duplo clique abre a pasta."
            };

            var grid = CriarGradeDialogo(idiomaAtual == "EN" ? "Delete" : "Apagar");
            grid.Columns.Add(ColunaTexto("Grupo", idiomaAtual == "EN" ? "Group" : "Grupo", 22));
            grid.Columns.Add(ColunaTexto("Arquivo", idiomaAtual == "EN" ? "File" : "Arquivo", 110));
            grid.Columns.Add(ColunaTexto("Pasta", idiomaAtual == "EN" ? "Folder" : "Pasta", 110));
            grid.Columns.Add(ColunaTexto("Data", idiomaAtual == "EN" ? "Modified" : "Modificado", 38));
            grid.Columns.Add(ColunaTexto("Tam", idiomaAtual == "EN" ? "Size" : "Tamanho", 22));

            var corA = Color.FromArgb(35, 35, 42);
            var corB = Color.FromArgb(42, 42, 52);
            for (int g = 0; g < grupos.Count; g++)
            {
                foreach (var arq in grupos[g].Arquivos)
                {
                    int idx = grid.Rows.Add(arq.Selecionado, $"#{g + 1}", Path.GetFileName(arq.Caminho),
                        Relativo(raiz, Path.GetDirectoryName(arq.Caminho)),
                        arq.DataModificacao.ToString("dd/MM/yyyy HH:mm"), Tamanho(arq.Tamanho));
                    grid.Rows[idx].Tag = (g, arq.Caminho);
                    grid.Rows[idx].DefaultCellStyle.BackColor = g % 2 == 0 ? corA : corB;
                }
            }
            grid.CellDoubleClick += (s, ev) =>
            {
                if (ev.RowIndex >= 0 && grid.Rows[ev.RowIndex].Tag is ValueTuple<int, string> t) AbrirNoExplorer(t.Item2);
            };

            var btnSugestao = BotaoDialogo(idiomaAtual == "EN" ? "Restore suggestion" : "Voltar à sugestão", Color.FromArgb(60, 60, 60));
            btnSugestao.Click += (s, ev) =>
            {
                var sugeridos = new HashSet<string>(grupos.SelectMany(x => x.Arquivos).Where(a => a.Selecionado).Select(a => a.Caminho));
                foreach (DataGridViewRow row in grid.Rows)
                    if (row.Tag is ValueTuple<int, string> t) row.Cells["Sel"].Value = sugeridos.Contains(t.Item2);
            };
            var btnNenhum = BotaoDialogo(idiomaAtual == "EN" ? "Uncheck all" : "Desmarcar tudo", Color.FromArgb(60, 60, 60), 140);
            btnNenhum.Click += (s, ev) => { foreach (DataGridViewRow row in grid.Rows) row.Cells["Sel"].Value = false; };

            var btnApagar = BotaoDialogo(idiomaAtual == "EN" ? "Delete checked" : "Apagar marcados", Color.DarkRed, 200);
            var btnFechar = BotaoDialogo(idiomaAtual == "EN" ? "Close" : "Fechar", Color.FromArgb(60, 60, 60), 120);
            btnFechar.Click += (s, ev) => dlg.Close();

            btnApagar.Click += (s, ev) =>
            {
                var marcados = new List<string>();
                var marcadosPorGrupo = new Dictionary<int, int>();
                foreach (DataGridViewRow row in grid.Rows)
                {
                    if (row.Tag is not ValueTuple<int, string> t || !Marcada(row)) continue;
                    marcados.Add(t.Item2);
                    marcadosPorGrupo[t.Item1] = marcadosPorGrupo.TryGetValue(t.Item1, out int n) ? n + 1 : 1;
                }

                if (marcados.Count == 0)
                {
                    MessageBox.Show(idiomaAtual == "EN" ? "Check at least one file." : "Marque pelo menos um arquivo.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Grupo com TODAS as copias marcadas = aquele setup some de vez
                var gruposInteiros = marcadosPorGrupo.Where(kv => kv.Value >= grupos[kv.Key].Arquivos.Count).Select(kv => "#" + (kv.Key + 1)).ToList();
                string avisoInteiro = gruposInteiros.Count == 0 ? ""
                    : $"\n\n⚠️ ATENÇÃO: no(s) grupo(s) {string.Join(", ", gruposInteiros.Take(10))} TODAS as cópias estão marcadas - esse setup deixa de existir.";

                if (MessageBox.Show(
                        $"Apagar {marcados.Count} arquivo(s)?\nUm backup compactado é criado antes.{avisoInteiro}",
                        "Confirmar", MessageBoxButtons.YesNo, gruposInteiros.Count > 0 ? MessageBoxIcon.Error : MessageBoxIcon.Warning,
                        MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                    return;

                string backup = "";
                try { backup = _organizador.Backup.CriarBackupArquivos(marcados.ToArray()); }
                catch (Exception ex)
                {
                    if (MessageBox.Show($"Não consegui criar o backup: {ex.Message}\n\nApagar mesmo assim?", "Backup falhou",
                            MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                        return;
                }

                var (apagados, bytes, erros) = NormalizadorPastas.ApagarArquivos(marcados);
                int vazias = chkApagarPastasVazias.Checked ? NormalizadorPastas.RemoverPastasVazias(raiz, simular: false).Removidas : 0;

                string msg = $"{apagados} arquivo(s) apagado(s), {Tamanho(bytes)} liberados.";
                if (vazias > 0) msg += $"\n{vazias} pasta(s) vazia(s) removida(s).";
                if (!string.IsNullOrEmpty(backup)) msg += $"\n\nBackup: {backup}";
                if (erros.Count > 0) msg += "\n\nNão foi possível apagar:\n  " + string.Join("\n  ", erros.Take(5));
                MessageBox.Show(msg, "Pronto", MessageBoxButtons.OK, erros.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);

                dlg.Close();
                if (string.Equals(raiz, txtCaminhoOrigem.Text, StringComparison.OrdinalIgnoreCase) && ultimosResultados.Count > 0)
                    BtnEscanear_Click(this, EventArgs.Empty);
            };

            var rodape = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 52, Padding = new Padding(10, 8, 10, 0), BackColor = Color.FromArgb(30, 30, 38) };
            rodape.Controls.AddRange(new Control[] { btnApagar, btnSugestao, btnNenhum, btnFechar });

            dlg.Controls.Add(grid);
            dlg.Controls.Add(rodape);
            dlg.Controls.Add(lblInfo);
            dlg.ShowDialog(this);
        }

        // =====================================================================
        // BACKUPS
        // =====================================================================
        private void BtnVerificarBackups_Click(object sender, EventArgs e)
        {
            string raiz = RaizOuPerguntar();
            if (raiz == null) return;
            AbrirDialogoBackups(raiz, null, null);
        }

        /// <summary>
        /// Duas origens na mesma lista:
        ///  - "Programa": os zips/pastas que o proprio app cria em setups_backup a cada
        ///    apagar/mover. Sugestao: apagar os com mais de 7 dias, sempre guardando os 3 mais novos.
        ///  - "Na pasta": arquivos e pastas dentro da arvore de setups com cara de backup
        ///    (ver BackupDetector). Sugestao so quando a versao atual ao lado e mais nova.
        /// </summary>
        private void AbrirDialogoBackups(string raiz, List<BackupManager.InfoBackup> doApp, List<BackupDetector.CandidatoBackup> naArvore)
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                doApp ??= _organizador.Backup.ListarBackups();
                naArvore = SemBackupsDoPrograma(naArvore ?? BackupDetector.Detectar(raiz));
            }
            finally { Cursor = Cursors.Default; }

            if (doApp.Count == 0 && naArvore.Count == 0)
            {
                MessageBox.Show(idiomaAtual == "EN" ? "No backups found." : "Nenhum backup encontrado.", "Backups", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // Data do setup mais novo da arvore = "setups atuais"
            DateTime? atualMaisNovo = null;
            try
            {
                var backupsEmPastas = naArvore.Where(c => c.EhPasta).Select(c => c.Caminho).ToList();
                foreach (var f in Directory.EnumerateFiles(raiz, "*.sto", SearchOption.AllDirectories))
                {
                    if (backupsEmPastas.Any(p => f.StartsWith(p + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))) continue;
                    var d = File.GetLastWriteTime(f);
                    if (atualMaisNovo == null || d > atualMaisNovo) atualMaisNovo = d;
                }
            }
            catch { }

            var limiteApp = DateTime.Now.AddDays(-7);
            var tresMaisNovos = new HashSet<string>(doApp.OrderByDescending(b => b.Data).Take(3).Select(b => b.Caminho));

            using var dlg = CriarDialogo(idiomaAtual == "EN" ? "Backups found" : "Backups encontrados", 1150, 650);

            long totalApp = doApp.Sum(b => b.TamanhoBytes);
            var lblInfo = new Label
            {
                Dock = DockStyle.Top,
                Height = 66,
                ForeColor = Color.Silver,
                Padding = new Padding(10, 8, 10, 0),
                Text =
                    (atualMaisNovo.HasValue ? $"Setups atuais: o mais recente é de {atualMaisNovo:dd/MM/yyyy HH:mm}.   " : "") +
                    $"Backups do programa: {doApp.Count} ({Tamanho(totalApp)}) em {_organizador.Backup.PastaBackups}.   " +
                    $"Com cara de backup dentro da pasta de setups: {naArvore.Count}.\n" +
                    "Pré-marcado: backups do programa com mais de 7 dias (os 3 mais novos ficam sempre), pastas chamadas backup/old, " +
                    "e arquivos cuja versão atual ao lado é mais nova. O resto fica desmarcado - você decide. Duplo clique abre a pasta."
            };

            var grid = CriarGradeDialogo(idiomaAtual == "EN" ? "Delete" : "Apagar");
            grid.Columns.Add(ColunaTexto("Origem", idiomaAtual == "EN" ? "Source" : "Origem", 30));
            grid.Columns.Add(ColunaTexto("Item", "Item", 120));
            grid.Columns.Add(ColunaTexto("Data", idiomaAtual == "EN" ? "Date" : "Data", 40));
            grid.Columns.Add(ColunaTexto("Tam", idiomaAtual == "EN" ? "Size" : "Tamanho", 25));
            grid.Columns.Add(ColunaTexto("Motivo", idiomaAtual == "EN" ? "Why" : "Por quê", 130));

            foreach (var b in doApp)
            {
                bool sugere = b.Data < limiteApp && !tresMaisNovos.Contains(b.Caminho);
                string idade = (DateTime.Now - b.Data).TotalDays >= 1 ? $"{(int)(DateTime.Now - b.Data).TotalDays} dia(s)" : "hoje";
                int idx = grid.Rows.Add(sugere, "Programa", b.Nome, b.Data.ToString("dd/MM/yyyy HH:mm"), Tamanho(b.TamanhoBytes),
                    (b.EhZip ? "zip" : "pasta") + $" de backup do programa, {idade}" + (tresMaisNovos.Contains(b.Caminho) ? " - um dos 3 mais novos" : ""));
                grid.Rows[idx].Tag = b;
            }

            foreach (var c in naArvore)
            {
                string motivo = c.Motivo + (c.DataAtual.HasValue ? $"  (atual: {c.DataAtual:dd/MM/yyyy HH:mm})" : "");
                int idx = grid.Rows.Add(c.Selecionado, c.EhPasta ? "Pasta" : "Arquivo", Relativo(raiz, c.Caminho),
                    c.Data == DateTime.MinValue ? "" : c.Data.ToString("dd/MM/yyyy HH:mm"), Tamanho(c.TamanhoBytes), motivo);
                grid.Rows[idx].Tag = c;
                if (!c.EhPasta && c.DataAtual.HasValue && c.DataAtual < c.Data)
                    grid.Rows[idx].DefaultCellStyle.ForeColor = Color.Orange;   // "backup" mais novo que o atual
            }

            grid.CellDoubleClick += (s, ev) =>
            {
                if (ev.RowIndex < 0) return;
                var tag = grid.Rows[ev.RowIndex].Tag;
                if (tag is BackupManager.InfoBackup b) AbrirNoExplorer(b.Caminho);
                else if (tag is BackupDetector.CandidatoBackup c) AbrirNoExplorer(c.Caminho);
            };

            var btnTodos = BotaoDialogo(idiomaAtual == "EN" ? "Check all" : "Marcar todos", Color.FromArgb(60, 60, 60), 140);
            btnTodos.Click += (s, ev) => { foreach (DataGridViewRow row in grid.Rows) row.Cells["Sel"].Value = true; };
            var btnNenhum = BotaoDialogo(idiomaAtual == "EN" ? "Uncheck all" : "Desmarcar todos", Color.FromArgb(60, 60, 60), 140);
            btnNenhum.Click += (s, ev) => { foreach (DataGridViewRow row in grid.Rows) row.Cells["Sel"].Value = false; };

            var btnApagar = BotaoDialogo(idiomaAtual == "EN" ? "Delete checked" : "Apagar marcados", Color.DarkRed, 200);
            var btnApagarTudo = BotaoDialogo(idiomaAtual == "EN" ? "Delete ALL backups" : "Apagar TODOS os backups", Color.FromArgb(150, 20, 20), 220);
            var btnFechar = BotaoDialogo(idiomaAtual == "EN" ? "Close" : "Fechar", Color.FromArgb(60, 60, 60), 120);
            btnFechar.Click += (s, ev) => dlg.Close();

            void Apagar(bool todos)
            {
                var app = new List<BackupManager.InfoBackup>();
                var arquivos = new List<string>();
                var pastas = new List<BackupDetector.CandidatoBackup>();

                foreach (DataGridViewRow row in grid.Rows)
                {
                    if (!todos && !Marcada(row)) continue;
                    if (row.Tag is BackupManager.InfoBackup b) app.Add(b);
                    else if (row.Tag is BackupDetector.CandidatoBackup c)
                    {
                        if (c.EhPasta) pastas.Add(c); else arquivos.Add(c.Caminho);
                    }
                }

                int total = app.Count + arquivos.Count + pastas.Count;
                if (total == 0)
                {
                    MessageBox.Show(idiomaAtual == "EN" ? "Check at least one item." : "Marque pelo menos um item.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int setupsNaArvore = arquivos.Count + pastas.Sum(p => p.ArquivosSto);
                var conf = new System.Text.StringBuilder();
                conf.AppendLine(todos ? "Apagar TODOS os backups listados?" : $"Apagar {total} item(ns) marcado(s)?");
                conf.AppendLine();
                if (app.Count > 0) conf.AppendLine($"• {app.Count} backup(s) do programa ({Tamanho(app.Sum(b => b.TamanhoBytes))}) - somem de vez");
                if (pastas.Count > 0) conf.AppendLine($"• {pastas.Count} pasta(s) de backup dentro de setups ({pastas.Sum(p => p.ArquivosSto)} setup(s))");
                if (arquivos.Count > 0) conf.AppendLine($"• {arquivos.Count} arquivo(s) com cara de backup");
                if (setupsNaArvore > 0) conf.AppendLine("\nOs setups de dentro da pasta de setups vão antes para um zip de segurança.");

                if (MessageBox.Show(conf.ToString(), "Confirmar", MessageBoxButtons.YesNo,
                        todos ? MessageBoxIcon.Error : MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                    return;

                // Zip de seguranca so do que esta na arvore de setups (os do programa ja SAO backup)
                if (setupsNaArvore > 0)
                {
                    try
                    {
                        var paraZip = new List<string>(arquivos);
                        foreach (var p in pastas)
                            paraZip.AddRange(Directory.GetFiles(p.Caminho, "*.sto", SearchOption.AllDirectories));
                        _organizador.Backup.CriarBackupArquivos(paraZip.ToArray());
                    }
                    catch (Exception ex)
                    {
                        if (MessageBox.Show($"Não consegui criar o zip de segurança: {ex.Message}\n\nApagar mesmo assim?", "Backup falhou",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                            return;
                    }
                }

                int apagados = 0;
                long bytes = 0;
                var erros = new List<string>();

                // O zip de seguranca que acabou de ser criado NAO entra na lista 'app' (foi montada antes)
                var (a1, b1, e1) = BackupManager.ApagarBackups(app);
                apagados += a1; bytes += b1; erros.AddRange(e1);

                var (a2, b2, e2) = NormalizadorPastas.ApagarArquivos(arquivos);
                apagados += a2; bytes += b2; erros.AddRange(e2);

                foreach (var p in pastas)
                {
                    try
                    {
                        if (!Directory.Exists(p.Caminho)) continue;
                        Directory.Delete(p.Caminho, true);
                        apagados++;
                        bytes += p.TamanhoBytes;
                    }
                    catch (Exception ex) { erros.Add($"{Path.GetFileName(p.Caminho)}: {ex.Message}"); }
                }

                int vazias = chkApagarPastasVazias.Checked ? NormalizadorPastas.RemoverPastasVazias(raiz, simular: false).Removidas : 0;

                string msg = $"{apagados} item(ns) apagado(s), {Tamanho(bytes)} liberados.";
                if (vazias > 0) msg += $"\n{vazias} pasta(s) vazia(s) removida(s).";
                if (erros.Count > 0) msg += "\n\nNão foi possível apagar:\n  " + string.Join("\n  ", erros.Take(5));
                MessageBox.Show(msg, "Pronto", MessageBoxButtons.OK, erros.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);

                dlg.Close();
                if (setupsNaArvore > 0 && string.Equals(raiz, txtCaminhoOrigem.Text, StringComparison.OrdinalIgnoreCase) && ultimosResultados.Count > 0)
                    BtnEscanear_Click(this, EventArgs.Empty);
            }

            btnApagar.Click += (s, ev) => Apagar(todos: false);
            btnApagarTudo.Click += (s, ev) => Apagar(todos: true);

            var rodape = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 52, Padding = new Padding(10, 8, 10, 0), BackColor = Color.FromArgb(30, 30, 38) };
            rodape.Controls.AddRange(new Control[] { btnApagar, btnApagarTudo, btnTodos, btnNenhum, btnFechar });

            dlg.Controls.Add(grid);
            dlg.Controls.Add(rodape);
            dlg.Controls.Add(lblInfo);
            dlg.ShowDialog(this);
        }

        /// <summary>
        /// Se a pasta escaneada contem a setups_backup do proprio programa (ex.: escaneou
        /// Documentos\iRacing), ela ja aparece como "Programa". Listar de novo como pasta
        /// levaria junto o zip de seguranca criado logo antes de apagar.
        /// </summary>
        private List<BackupDetector.CandidatoBackup> SemBackupsDoPrograma(List<BackupDetector.CandidatoBackup> lista)
        {
            string pastaApp;
            try { pastaApp = Path.GetFullPath(_organizador.Backup.PastaBackups).TrimEnd('\\', '/'); }
            catch { return lista; }

            return lista.Where(c =>
            {
                string cam;
                try { cam = Path.GetFullPath(c.Caminho).TrimEnd('\\', '/'); } catch { return true; }
                return !(cam.Equals(pastaApp, StringComparison.OrdinalIgnoreCase)
                      || pastaApp.StartsWith(cam + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                      || cam.StartsWith(pastaApp + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
            }).ToList();
        }

        // =====================================================================
        // PASTAS VAZIAS (botao proprio)
        // =====================================================================
        private void BtnApagarPastasVaziasAgora_Click(object sender, EventArgs e)
        {
            string raiz = RaizOuPerguntar();
            if (raiz == null) return;

            var previa = NormalizadorPastas.RemoverPastasVazias(raiz, simular: true);
            if (previa.Removidas == 0)
            {
                MessageBox.Show(idiomaAtual == "EN" ? "No empty folders." : "Nenhuma pasta vazia.", "Pastas vazias", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"{previa.Removidas} pasta(s) sem nenhum arquivo dentro:");
            sb.AppendLine();
            foreach (var p in previa.Pastas.OrderBy(p => p).Take(20)) sb.AppendLine("  " + p);
            if (previa.Pastas.Count > 20) sb.AppendLine($"  ... e mais {previa.Pastas.Count - 20}");
            sb.AppendLine();
            sb.AppendLine("Só sai pasta que não tem NENHUM arquivo, de nenhum tipo. Apagar?");

            if (MessageBox.Show(sb.ToString(), "Pastas vazias", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            var r = NormalizadorPastas.RemoverPastasVazias(raiz, simular: false);
            MessageBox.Show($"{r.Removidas} pasta(s) vazia(s) removida(s)." + (r.Erros > 0 ? $"\n{r.Erros} não puderam ser removidas." : ""),
                "Pastas vazias", MessageBoxButtons.OK, r.Erros > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }

        // =====================================================================
        // SUGESTAO AO ESCANEAR
        // =====================================================================
        /// <summary>
        /// Depois de um escaneamento feito pelo botao, olha se ha Track Titan para
        /// arrumar e backups para limpar, e oferece abrir as telas. Nunca apaga nada
        /// sozinha. Erro aqui nao pode atrapalhar o escaneamento.
        /// </summary>
        private void SugerirLimpezaAposEscanear(string raiz)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(raiz) || !Directory.Exists(raiz)) return;

                var tt = new NormalizadorPastas(scanner.Catalog).DetectarTrackTitan(raiz);
                var naArvore = SemBackupsDoPrograma(BackupDetector.Detectar(raiz));
                var doApp = _organizador.Backup.ListarBackups();

                int ttSto = tt.Sum(a => a.ArquivosSto.Count);
                int backupsSugeridos = naArvore.Count(c => c.Selecionado);
                var limite = DateTime.Now.AddDays(-7);
                int appVelhos = doApp.OrderByDescending(b => b.Data).Skip(3).Count(b => b.Data < limite);

                bool temTT = tt.Count > 0;
                bool temBackup = backupsSugeridos > 0 || appVelhos > 0;
                if (!temTT && !temBackup) return;

                var sb = new System.Text.StringBuilder();
                if (temTT)
                {
                    sb.AppendLine($"🏁 {tt.Count} pasta(s) no formato Track Titan ({ttSto} setups):");
                    sb.AppendLine("    carro\\Track Titan\\ano\\Season\\Week\\pista  →  pode virar carro\\pista");
                    sb.AppendLine();
                }
                if (temBackup)
                {
                    sb.AppendLine("🗄️ Backups que dá para limpar:");
                    if (backupsSugeridos > 0) sb.AppendLine($"    {backupsSugeridos} dentro da pasta de setups (versão atual mais nova ao lado, ou pasta backup/old)");
                    if (appVelhos > 0) sb.AppendLine($"    {appVelhos} zip(s) de backup do programa com mais de 7 dias");
                    sb.AppendLine();
                }
                sb.AppendLine("Quer revisar agora? (nada é apagado ou movido sem você confirmar)");

                if (MessageBox.Show(sb.ToString(), idiomaAtual == "EN" ? "Cleanup suggestions" : "Sugestões de limpeza",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;

                if (temTT) AbrirDialogoTrackTitan(raiz, tt);
                if (temBackup) AbrirDialogoBackups(raiz, null, null);   // relista: o Track Titan pode ter mudado a arvore
            }
            catch { }
        }

        private void BtnCorrigirSelecionados_Click(object sender, EventArgs e)
        {
            if (gridSetups.SelectedRows.Count == 0) return;

            List<SetupItem> selecionados = new List<SetupItem>();
            foreach (DataGridViewRow row in gridSetups.SelectedRows)
            {
                if (row.DataBoundItem is SetupItem item) selecionados.Add(item);
            }

            using (Form dlg = new Form())
            {
                dlg.Text = idiomaAtual == "EN" ? "Fix Selected Setups" : "Corrigir Setup(s) Selecionado(s)";
                dlg.Size = new Size(500, 230);
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.BackColor = Color.FromArgb(30, 30, 38);
                dlg.ForeColor = Color.White;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;

                Label lblCarro = new Label { Text = idiomaAtual == "EN" ? "Official Car:" : "Carro Oficial:", Location = new Point(20, 20), AutoSize = true, ForeColor = Color.LightGray };
                ComboBox cmbCarros = new ComboBox { Location = new Point(20, 45), Size = new Size(440, 25), DropDownStyle = ComboBoxStyle.DropDownList };
                cmbCarros.Items.AddRange(scanner.Catalog.CarrosMap.Values.Distinct().OrderBy(c => c).ToArray());

                Label lblPista = new Label { Text = idiomaAtual == "EN" ? "Official Track:" : "Pista Oficial:", Location = new Point(20, 85), AutoSize = true, ForeColor = Color.LightGray };
                ComboBox cmbPistas = new ComboBox { Location = new Point(20, 110), Size = new Size(440, 25), DropDownStyle = ComboBoxStyle.DropDownList };
                cmbPistas.Items.AddRange(scanner.Catalog.PistasMap.Values.Distinct().OrderBy(p => p).ToArray());

                Button btnSalvar = new Button { Text = idiomaAtual == "EN" ? "Apply" : "Aplicar", Location = new Point(260, 150), Size = new Size(200, 35), BackColor = Color.FromArgb(215, 25, 32), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
                btnSalvar.Click += (s, ev) => { dlg.DialogResult = DialogResult.OK; dlg.Close(); };

                dlg.Controls.AddRange(new Control[] { lblCarro, cmbCarros, lblPista, cmbPistas, btnSalvar });

                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    string carro = cmbCarros.SelectedItem?.ToString();
                    string pista = cmbPistas.SelectedItem?.ToString();
                    foreach (var item in selecionados)
                    {
                        if (!string.IsNullOrEmpty(carro)) item.Carro = carro;
                        if (!string.IsNullOrEmpty(pista)) item.Pista = pista;
                    }
                    gridSetups.Refresh();
                }
            }
        }

        private void ChkFiltroNaoIdentificados_CheckedChanged(object sender, EventArgs e)
        {
            if (chkFiltroNaoIdentificados.Checked)
            {
                var naoIdentificados = ultimosResultados.Where(x => string.IsNullOrWhiteSpace(x.Carro) || string.IsNullOrWhiteSpace(x.Pista)).ToList();
                gridSetups.DataSource = new BindingList<SetupItem>(naoIdentificados);
            }
            else
            {
                gridSetups.DataSource = new BindingList<SetupItem>(ultimosResultados);
            }
        }

        private void GridSetups_ColumnHeaderMouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            string propName = gridSetups.Columns[e.ColumnIndex].DataPropertyName;
            if (string.IsNullOrEmpty(propName)) return;

            var currentList = gridSetups.DataSource as BindingList<SetupItem>;
            if (currentList == null) return;

            sortAscending = !sortAscending;
            var sortedList = sortAscending
                ? currentList.OrderBy(x => x.GetType().GetProperty(propName)?.GetValue(x, null)).ToList()
                : currentList.OrderByDescending(x => x.GetType().GetProperty(propName)?.GetValue(x, null)).ToList();

            gridSetups.DataSource = new BindingList<SetupItem>(sortedList);
        }

        private void GridSetups_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex >= 0 && gridSetups.Rows[e.RowIndex].DataBoundItem is SetupItem item)
            {
                if (string.IsNullOrWhiteSpace(item.Carro) || string.IsNullOrWhiteSpace(item.Pista))
                {
                    e.CellStyle.BackColor = Color.FromArgb(100, 30, 30);
                    e.CellStyle.ForeColor = Color.White;
                }
                else
                {
                    e.CellStyle.BackColor = Color.FromArgb(30, 30, 35);
                    e.CellStyle.ForeColor = Color.White;
                }
            }
        }

        // NOVOS MÉTODOS PARA PRESETS
        private void CarregarPresetsComboBox()
        {
            cmbPresets.Items.Clear();
            foreach (var preset in _presetManager.Presets)
            {
                cmbPresets.Items.Add(preset.Nome);
            }
            if (cmbPresets.Items.Count > 0)
                cmbPresets.SelectedIndex = 0;
        }

        private void CarregarPresetAtual()
        {
            if (cmbPresets.SelectedIndex >= 0)
            {
                _presetAtual = _presetManager.ObterPreset(cmbPresets.SelectedIndex);
                AplicarPresetAosControles();
            }
        }

        private void AplicarPresetAosControles()
        {
            if (_presetAtual == null) return;

            rdoMover.Checked = _presetAtual.MoverArquivos;
            rdoCopiar.Checked = !_presetAtual.MoverArquivos;
            chkLoja.Checked = _presetAtual.CriarPastaLoja;
            chkSeason.Checked = _presetAtual.CriarPastaSeason;
        }

        private void AtualizarPresetDosControles()
        {
            if (_presetAtual == null) return;

            _presetAtual.MoverArquivos = rdoMover.Checked;
            _presetAtual.CriarPastaLoja = chkLoja.Checked;
            _presetAtual.CriarPastaSeason = chkSeason.Checked;
            _presetAtual.AtualizarTimestamp();

            try
            {
                _presetManager.AtualizarPreset(cmbPresets.SelectedIndex, _presetAtual);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao atualizar preset: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CmbPresets_SelectedIndexChanged(object sender, EventArgs e)
        {
            CarregarPresetAtual();
        }

        private void BtnGerenciarPresets_Click(object sender, EventArgs e)
        {
            using (Form dlg = new Form())
            {
                dlg.Text = idiomaAtual == "EN" ? "Manage Presets" : "Gerenciar Presets";
                dlg.Size = new Size(600, 450);
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.BackColor = Color.FromArgb(30, 30, 38);
                dlg.ForeColor = Color.White;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;

                ListBox lstPresets = new ListBox { Location = new Point(15, 15), Size = new Size(550, 200), BackColor = Color.FromArgb(40, 40, 40), ForeColor = Color.White };
                foreach (var preset in _presetManager.Presets)
                    lstPresets.Items.Add(preset.Nome);

                Button btnNovo = new Button { Text = "+ Novo", Location = new Point(15, 230), Size = new Size(130, 35), BackColor = Color.FromArgb(37, 99, 235), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
                Button btnEditar = new Button { Text = "✎ Editar", Location = new Point(155, 230), Size = new Size(130, 35), BackColor = Color.FromArgb(60, 60, 60), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
                Button btnExcluir = new Button { Text = "🗑 Excluir", Location = new Point(295, 230), Size = new Size(130, 35), BackColor = Color.FromArgb(215, 25, 32), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
                Button btnFechar = new Button { Text = idiomaAtual == "EN" ? "Close" : "Fechar", Location = new Point(435, 230), Size = new Size(130, 35), BackColor = Color.FromArgb(60, 60, 60), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };

                btnNovo.Click += (s, ev) => CriarNovoPreset(dlg, lstPresets);
                btnEditar.Click += (s, ev) => EditarPreset(dlg, lstPresets);
                btnExcluir.Click += (s, ev) => ExcluirPreset(dlg, lstPresets);
                btnFechar.Click += (s, ev) => { dlg.DialogResult = DialogResult.OK; dlg.Close(); };

                dlg.Controls.AddRange(new Control[] { lstPresets, btnNovo, btnEditar, btnExcluir, btnFechar });

                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    CarregarPresetsComboBox();
                    CarregarPresetAtual();
                }
            }
        }

        private void CriarNovoPreset(Form parent, ListBox listBox)
        {
            using (Form form = new Form())
            {
                form.Text = idiomaAtual == "EN" ? "New Preset" : "Novo Preset";
                form.Size = new Size(400, 300);
                form.StartPosition = FormStartPosition.CenterParent;
                form.BackColor = Color.FromArgb(30, 30, 38);
                form.ForeColor = Color.White;

                Label lblNome = new Label { Text = idiomaAtual == "EN" ? "Preset Name:" : "Nome do Preset:", Location = new Point(15, 20), AutoSize = true };
                TextBox txtNome = new TextBox { Location = new Point(15, 45), Size = new Size(350, 25), BackColor = Color.FromArgb(40, 40, 40), ForeColor = Color.White };

                Label lblLoja = new Label { Text = idiomaAtual == "EN" ? "Default Store:" : "Loja Padrão:", Location = new Point(15, 85), AutoSize = true };
                TextBox txtLoja = new TextBox { Location = new Point(15, 110), Size = new Size(350, 25), BackColor = Color.FromArgb(40, 40, 40), ForeColor = Color.White, Text = "HYMO" };

                Label lblSeason = new Label { Text = idiomaAtual == "EN" ? "Default Season:" : "Season Padrão:", Location = new Point(15, 145), AutoSize = true };
                TextBox txtSeason = new TextBox { Location = new Point(15, 170), Size = new Size(350, 25), BackColor = Color.FromArgb(40, 40, 40), ForeColor = Color.White, Text = "26S3" };

                Button btnSalvar = new Button { Text = idiomaAtual == "EN" ? "Save" : "Salvar", Location = new Point(265, 220), Size = new Size(100, 35), BackColor = Color.FromArgb(37, 99, 235), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
                btnSalvar.Click += (s, ev) => { form.DialogResult = DialogResult.OK; form.Close(); };

                form.Controls.AddRange(new Control[] { lblNome, txtNome, lblLoja, txtLoja, lblSeason, txtSeason, btnSalvar });

                if (form.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        var novoPreset = new OrganizacaoPreset
                        {
                            Nome = txtNome.Text.Trim(),
                            LojaPadrao = txtLoja.Text.Trim(),
                            SeasonPadrao = txtSeason.Text.Trim(),
                            ModoDestino = 0,
                            MoverArquivos = true,
                            CriarPastaLoja = true,
                            CriarPastaSeason = false
                        };

                        _presetManager.AdicionarPreset(novoPreset);
                        listBox.Items.Add(novoPreset.Nome);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void EditarPreset(Form parent, ListBox listBox)
        {
            if (listBox.SelectedIndex < 0) return;

            var preset = _presetManager.ObterPreset(listBox.SelectedIndex);
            if (preset == null) return;

            using (Form form = new Form())
            {
                form.Text = idiomaAtual == "EN" ? "Edit Preset" : "Editar Preset";
                form.Size = new Size(400, 400);
                form.StartPosition = FormStartPosition.CenterParent;
                form.BackColor = Color.FromArgb(30, 30, 38);
                form.ForeColor = Color.White;

                Label lblNome = new Label { Text = idiomaAtual == "EN" ? "Preset Name:" : "Nome do Preset:", Location = new Point(15, 20), AutoSize = true };
                TextBox txtNome = new TextBox { Location = new Point(15, 45), Size = new Size(350, 25), BackColor = Color.FromArgb(40, 40, 40), ForeColor = Color.White, Text = preset.Nome };

                Label lblLoja = new Label { Text = idiomaAtual == "EN" ? "Default Store:" : "Loja Padrão:", Location = new Point(15, 85), AutoSize = true };
                TextBox txtLoja = new TextBox { Location = new Point(15, 110), Size = new Size(350, 25), BackColor = Color.FromArgb(40, 40, 40), ForeColor = Color.White, Text = preset.LojaPadrao };

                Label lblSeason = new Label { Text = idiomaAtual == "EN" ? "Default Season:" : "Season Padrão:", Location = new Point(15, 145), AutoSize = true };
                TextBox txtSeason = new TextBox { Location = new Point(15, 170), Size = new Size(350, 25), BackColor = Color.FromArgb(40, 40, 40), ForeColor = Color.White, Text = preset.SeasonPadrao };

                ComboBox cmbModo = new ComboBox { Location = new Point(15, 220), Size = new Size(350, 25), DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Color.FromArgb(40, 40, 40), ForeColor = Color.White };
                cmbModo.Items.AddRange(new object[] {
                    idiomaAtual == "EN" ? "Official iRacing folder" : "Pasta oficial iRacing",
                    idiomaAtual == "EN" ? "Same source folder" : "Mesma pasta origem",
                    idiomaAtual == "EN" ? "Only loose files" : "Apenas arquivos soltos"
                });
                cmbModo.SelectedIndex = preset.ModoDestino;

                CheckBox chkMover = new CheckBox { Text = idiomaAtual == "EN" ? "Move files (clean source)" : "Mover arquivos (limpar origem)", Location = new Point(15, 255), AutoSize = true, Checked = preset.MoverArquivos, ForeColor = Color.White };
                CheckBox chkLoja = new CheckBox { Text = idiomaAtual == "EN" ? "Create Store folder" : "Criar pasta Loja", Location = new Point(15, 280), AutoSize = true, Checked = preset.CriarPastaLoja, ForeColor = Color.White };
                CheckBox chkSeason = new CheckBox { Text = idiomaAtual == "EN" ? "Create Season folder" : "Criar pasta Season", Location = new Point(15, 305), AutoSize = true, Checked = preset.CriarPastaSeason, ForeColor = Color.White };

                Button btnSalvar = new Button { Text = idiomaAtual == "EN" ? "Save" : "Salvar", Location = new Point(265, 340), Size = new Size(100, 35), BackColor = Color.FromArgb(37, 99, 235), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
                btnSalvar.Click += (s, ev) => { form.DialogResult = DialogResult.OK; form.Close(); };

                form.Controls.AddRange(new Control[] { lblNome, txtNome, lblLoja, txtLoja, lblSeason, txtSeason, cmbModo, chkMover, chkLoja, chkSeason, btnSalvar });

                if (form.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        preset.Nome = txtNome.Text.Trim();
                        preset.LojaPadrao = txtLoja.Text.Trim();
                        preset.SeasonPadrao = txtSeason.Text.Trim();
                        preset.ModoDestino = cmbModo.SelectedIndex;
                        preset.MoverArquivos = chkMover.Checked;
                        preset.CriarPastaLoja = chkLoja.Checked;
                        preset.CriarPastaSeason = chkSeason.Checked;

                        _presetManager.AtualizarPreset(listBox.SelectedIndex, preset);
                        listBox.Items[listBox.SelectedIndex] = preset.Nome;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void ExcluirPreset(Form parent, ListBox listBox)
        {
            if (listBox.SelectedIndex < 0) return;
            if (_presetManager.Presets.Count <= 1)
            {
                MessageBox.Show(idiomaAtual == "EN" ? "Cannot delete the last preset." : "Não é possível excluir o último preset.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var confirm = MessageBox.Show(idiomaAtual == "EN" ? "Delete this preset?" : "Excluir este preset?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm == DialogResult.Yes)
            {
                try
                {
                    _presetManager.ExcluirPreset(listBox.SelectedIndex);
                    listBox.Items.RemoveAt(listBox.SelectedIndex);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // MÉTODOS DE UNDO/REDO
        private void BtnUndo_Click(object sender, EventArgs e)
        {
            if (_organizador.Historico.UndoCount > 0)
            {
                var operacao = _organizador.Historico.ObterProximoUndo();
                if (operacao != null)
                {
                    var confirm = MessageBox.Show(
                        idiomaAtual == "EN" ? $"Undo: {operacao.Descricao}?" : $"Desfazer: {operacao.Descricao}?",
                        "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                    if (confirm == DialogResult.Yes)
                    {
                        if (_organizador.Historico.DesfazerOperacao())
                        {
                            MessageBox.Show(idiomaAtual == "EN" ? "Operation undone successfully." : "Operação desfeita com sucesso.", "Sucesso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            AtualizarBotoesUndoRedo();
                        }
                    }
                }
            }
            else
            {
                MessageBox.Show(idiomaAtual == "EN" ? "Nothing to undo." : "Nada para desfazer.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void BtnRedo_Click(object sender, EventArgs e)
        {
            if (_organizador.Historico.RedoCount > 0)
            {
                var operacao = _organizador.Historico.ObterProximoRedo();
                if (operacao != null)
                {
                    var confirm = MessageBox.Show(
                        idiomaAtual == "EN" ? $"Redo: {operacao.Descricao}?" : $"Refazer: {operacao.Descricao}?",
                        "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                    if (confirm == DialogResult.Yes)
                    {
                        if (_organizador.Historico.RefazerOperacao())
                        {
                            MessageBox.Show(idiomaAtual == "EN" ? "Operation redone successfully." : "Operação refeita com sucesso.", "Sucesso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            AtualizarBotoesUndoRedo();
                        }
                    }
                }
            }
            else
            {
                MessageBox.Show(idiomaAtual == "EN" ? "Nothing to redo." : "Nada para refazer.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void AtualizarBotoesUndoRedo()
        {
            btnUndo.Enabled = _organizador.Historico.UndoCount > 0;
            btnRedo.Enabled = _organizador.Historico.RedoCount > 0;
        }

        private void ChkBackup_CheckedChanged(object sender, EventArgs e)
        {
            _config.SempreCriarBackup = chkBackup.Checked;
            _config.Salvar();
        }

        /// <summary>
        /// Le as pastas reais de cars\ e tracks\ da instalacao do iRacing e completa
        /// o catalogo com os nomes oficiais que estiverem faltando.
        /// </summary>
        /// <summary>
        /// Monta em Downloads um pacote com tudo que o escaneamento nao identificou.
        /// </summary>
        /// <summary>
        /// Leva as pastas antigas (WGI, VIR, SummitPoint, Spa24h...) para o nome oficial,
        /// juntando com a pasta certa quando ela ja existe. Mostra o que vai fazer antes.
        /// </summary>
        /// <summary>
        /// Apaga do disco os setups marcados na grade. Faz backup compactado antes,
        /// para que um clique errado seja recuperavel.
        /// </summary>
        private void BtnApagarSelecionados_Click(object sender, EventArgs e)
        {
            var selecionados = new List<SetupItem>();
            foreach (DataGridViewRow row in gridSetups.SelectedRows)
                if (row.DataBoundItem is SetupItem item) selecionados.Add(item);

            if (selecionados.Count == 0)
            {
                MessageBox.Show(
                    idiomaAtual == "EN" ? "Select the rows you want to delete first."
                                        : "Marque antes as linhas que quer apagar.",
                    "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var existentes = selecionados
                .Where(i => !string.IsNullOrWhiteSpace(i.CaminhoOriginal) && File.Exists(i.CaminhoOriginal))
                .ToList();

            if (existentes.Count == 0)
            {
                MessageBox.Show(
                    idiomaAtual == "EN" ? "None of the selected files exist on disk anymore."
                                        : "Nenhum dos arquivos marcados existe mais no disco.",
                    "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            long bytes = existentes.Sum(i => { try { return new FileInfo(i.CaminhoOriginal).Length; } catch { return 0L; } });

            var previa = new System.Text.StringBuilder();
            previa.AppendLine($"Apagar {existentes.Count} arquivo(s) do disco ({bytes / 1024} KB):");
            previa.AppendLine();
            foreach (var i in existentes.Take(15)) previa.AppendLine("  " + Path.GetFileName(i.CaminhoOriginal));
            if (existentes.Count > 15) previa.AppendLine($"  ... e mais {existentes.Count - 15}");
            previa.AppendLine();
            previa.AppendLine("Um backup compactado é criado antes. Confirmar?");

            if (MessageBox.Show(previa.ToString(), "Apagar selecionados",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            string backup = "";
            try
            {
                backup = new BackupManager().CriarBackupArquivos(
                    existentes.Select(i => i.CaminhoOriginal).ToArray());
            }
            catch (Exception ex)
            {
                if (MessageBox.Show(
                        $"Não consegui criar o backup: {ex.Message}\n\nApagar mesmo assim?",
                        "Backup falhou", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                        MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                    return;
            }

            int apagados = 0;
            var erros = new List<string>();

            foreach (var item in existentes)
            {
                try
                {
                    File.Delete(item.CaminhoOriginal);
                    apagados++;
                    ultimosResultados.Remove(item);
                }
                catch (Exception ex)
                {
                    erros.Add($"{Path.GetFileName(item.CaminhoOriginal)}: {ex.Message}");
                }
            }

            gridSetups.DataSource = new BindingList<SetupItem>(ultimosResultados);

            string msg = $"{apagados} arquivo(s) apagado(s).";
            if (!string.IsNullOrEmpty(backup)) msg += $"\n\nBackup: {backup}";
            if (erros.Count > 0) msg += "\n\nNão foi possível apagar:\n  " + string.Join("\n  ", erros.Take(5));

            MessageBox.Show(msg, "Pronto", MessageBoxButtons.OK,
                erros.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }

        private void BtnPadronizarPastas_Click(object sender, EventArgs e)
        {
            // Age sobre a arvore de setups - por padrao a mesma pasta escaneada.
            string raiz = txtCaminhoOrigem.Text;

            if (string.IsNullOrWhiteSpace(raiz) || !Directory.Exists(raiz))
            {
                using var fbd = new FolderBrowserDialog
                {
                    Description = idiomaAtual == "EN"
                        ? "Select your iRacing setups folder"
                        : "Selecione a sua pasta setups do iRacing"
                };

                if (fbd.ShowDialog() != DialogResult.OK) return;
                raiz = fbd.SelectedPath;
            }

            var normalizador = new NormalizadorPastas(scanner.Catalog);
            var acoes = normalizador.Analisar(raiz);

            var aMexer = acoes.Where(a => a.Selecionada).ToList();

            if (aMexer.Count == 0)
            {
                MessageBox.Show(
                    idiomaAtual == "EN" ? "Every folder is already using official names."
                                        : "Todas as pastas já estão com nome oficial.",
                    "Nada a fazer", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var naoTocadas = acoes.Count(a => a.Tipo == NormalizadorPastas.TipoAcao.NaoIdentificada);

            var previa = new System.Text.StringBuilder();
            previa.AppendLine($"{aMexer.Count} pasta(s) serão padronizadas:");
            previa.AppendLine();

            foreach (var a in aMexer.Take(25))
                previa.AppendLine($"  {a.NomeAtual}  ->  {a.NomeOficial}" +
                                  (a.Tipo == NormalizadorPastas.TipoAcao.Mesclar ? "   (mesclar)" : ""));

            if (aMexer.Count > 25) previa.AppendLine($"  ... e mais {aMexer.Count - 25}");

            previa.AppendLine();
            if (naoTocadas > 0)
                previa.AppendLine($"{naoTocadas} pasta(s) não reconhecidas ficarão intactas.");
            previa.AppendLine("Nenhum arquivo é apagado ou sobrescrito.");
            previa.AppendLine();
            previa.AppendLine("Confirmar?");

            if (MessageBox.Show(previa.ToString(), "Padronizar pastas",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            var resultado = normalizador.Executar(acoes, simular: false);

            // Conserta nomes que ficaram com o prefixo "[ZIP] " gravado
            var prefixos = NormalizadorPastas.CorrigirPrefixosDeRotulo(raiz, simular: false);

            NormalizadorPastas.ResultadoDuplicatas duplicatas = null;
            if (chkRemoverDuplicatas.Checked)
            {
                var previaDup = NormalizadorPastas.RemoverDuplicatasExatas(raiz, simular: true);

                if (previaDup.Removidas > 0)
                {
                    var conf = MessageBox.Show(
                        $"{previaDup.Removidas} arquivo(s) com conteúdo byte a byte idêntico a outro " +
                        $"({previaDup.BytesLiberados / 1024} KB).\n\n" +
                        "De cada grupo fica uma cópia, a de nome mais curto. Apagar as demais?",
                        "Duplicatas exatas", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                    if (conf == DialogResult.Yes)
                        duplicatas = NormalizadorPastas.RemoverDuplicatasExatas(raiz, simular: false);
                }
            }

            NormalizadorPastas.ResultadoLimpeza limpeza = null;
            if (chkApagarPastasVazias.Checked)
                limpeza = NormalizadorPastas.RemoverPastasVazias(raiz, simular: false);

            try
            {
                string destinoLog = Path.Combine(
                    ExportadorNaoIdentificados.PastaDownloads(), "SinisterSetupManager",
                    "padronizacao_" + DateTime.Now.ToString("yyyy-MM-dd_HHmm") + ".txt");
                Directory.CreateDirectory(Path.GetDirectoryName(destinoLog));
                File.WriteAllText(destinoLog, NormalizadorPastas.GerarRelatorio(acoes, resultado, limpeza, duplicatas),
                    new System.Text.UTF8Encoding(true));
            }
            catch { }

            MessageBox.Show(
                $"Renomeadas: {resultado.Renomeadas}\n" +
                $"Mescladas: {resultado.Mescladas}\n" +
                $"Arquivos movidos: {resultado.ArquivosMovidos}\n" +
                $"Erros: {resultado.Erros}\n" +
                (prefixos.Removidas > 0 ? $"Prefixos \"[ZIP] \" corrigidos: {prefixos.Removidas}\n" : "") +
                (duplicatas != null ? $"Duplicatas removidas: {duplicatas.Removidas}\n" : "") +
                (limpeza != null ? $"Pastas vazias removidas: {limpeza.Removidas}\n" : "") +
                "\nO relatório completo foi salvo em Downloads\\SinisterSetupManager.",
                "Padronização concluída", MessageBoxButtons.OK,
                resultado.Erros > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }

        private void BtnExportarNaoIdentificados_Click(object sender, EventArgs e)
        {
            if (ultimosResultados == null || ultimosResultados.Count == 0)
            {
                MessageBox.Show(
                    idiomaAtual == "EN" ? "Scan a folder first." : "Escaneie uma pasta primeiro.",
                    "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var exportador = new ExportadorNaoIdentificados();
            var r = exportador.Exportar(
                scanner.Logger,
                scanner.Catalog,
                txtCaminhoOrigem.Text,
                copiarArquivos: chkCopiarStoNoPacote.Checked);

            if (!r.Sucesso)
            {
                MessageBox.Show(r.Erro, "Erro ao exportar", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (r.TotalProblemas == 0)
            {
                MessageBox.Show(
                    idiomaAtual == "EN"
                        ? "Nothing to export - every file was identified."
                        : "Nada a exportar - todos os arquivos foram identificados.",
                    "Tudo certo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string msg =
                $"Pacote gerado em:\n{r.PastaGerada}\n\n" +
                $"Arquivos com problema: {r.TotalProblemas}\n" +
                $"Termos desconhecidos.: {r.TermosDistintos}\n" +
                (r.ArquivosCopiados > 0 ? $"Arquivos .sto copiados: {r.ArquivosCopiados}\n" : "") +
                "\nCompacte a pasta e envie. Abrir agora?";

            var resp = MessageBox.Show(msg, "Exportação concluída", MessageBoxButtons.YesNo, MessageBoxIcon.Information);

            if (resp == DialogResult.Yes)
            {
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = r.PastaGerada,
                        UseShellExecute = true
                    });
                }
                catch { }
            }
        }

        private void BtnImportarCatalogo_Click(object sender, EventArgs e)
        {
            string caminho = DetectionCatalog.LocalizarInstalacaoIRacing();

            if (string.IsNullOrEmpty(caminho))
            {
                using var fbd = new FolderBrowserDialog
                {
                    Description = idiomaAtual == "EN"
                        ? "Select the iRacing installation folder (the one with cars\\ and tracks\\)"
                        : "Selecione a pasta de instalação do iRacing (a que tem cars\\ e tracks\\)"
                };

                if (fbd.ShowDialog() != DialogResult.OK) return;
                caminho = fbd.SelectedPath;
            }

            var r = scanner.Catalog.ImportarDaInstalacao(caminho);

            if (!r.Sucesso)
            {
                MessageBox.Show(r.Erro, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string resumo =
                $"Instalação: {r.CaminhoUsado}\n\n" +
                $"Carros novos no catálogo: {r.CarrosNovos}\n" +
                $"Pistas novas no catálogo: {r.PistasNovas}\n\n" +
                (r.PistasNovas > 0 ? "Pistas: " + string.Join(", ", r.PistasAdicionadas.Take(25)) + (r.PistasNovas > 25 ? " ..." : "") + "\n\n" : "") +
                (r.CarrosNovos > 0 ? "Carros: " + string.Join(", ", r.CarrosAdicionados.Take(25)) + (r.CarrosNovos > 25 ? " ..." : "") : "");

            MessageBox.Show(resumo, "Catálogo iRacing atualizado", MessageBoxButtons.OK, MessageBoxIcon.Information);

            // Relatorio de divergencias salvo ao lado do executavel
            try
            {
                string relatorio = scanner.Catalog.ValidarContraInstalacao(caminho);
                string destino = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "catalogo_validacao.txt");
                File.WriteAllText(destino, relatorio);
            }
            catch { }
        }

        private void BtnTestarData_Click(object sender, EventArgs e)
        {
            // Testar data atual
            (string season, int week) = IRacingCalendar.CalcularSeasonWeek(DateTime.Now);
            string pastaAtual = IRacingCalendar.GerarNomePastaExportacao();
            
            // Testar data específica que você mencionou
            DateTime teste06Set = new DateTime(2026, 9, 6);
            (string season06, int week06) = IRacingCalendar.CalcularSeasonWeek(teste06Set);
            string pasta06Set = IRacingCalendar.GerarNomePastaExportacao(teste06Set);
            
            // Testar segunda-feira (07/09/2026)
            DateTime teste07Set = new DateTime(2026, 9, 7);
            (string season07, int week07) = IRacingCalendar.CalcularSeasonWeek(teste07Set);
            string pasta07Set = IRacingCalendar.GerarNomePastaExportacao(teste07Set);
            
            // Testar próxima segunda-feira (depois de W13)
            DateTime proximaSegunda = new DateTime(2026, 9, 7).AddDays(7);
            (string seasonProx, int weekProx) = IRacingCalendar.CalcularSeasonWeek(proximaSegunda);
            string pastaProxima = IRacingCalendar.GerarNomePastaExportacao(proximaSegunda);
            
            MessageBox.Show($"Data atual: {DateTime.Now:dd/MM/yyyy}\n" +
                          $"Calculado: {season} W{week}\n" +
                          $"Pasta atual: {pastaAtual}\n\n" +
                          $"Teste 06/09/2026: {season06} W{week06} (esperado: S03W12)\n" +
                          $"Pasta: {pasta06Set}\n\n" +
                          $"Teste 07/09/2026: {season07} W{week07} (esperado: S03W13)\n" +
                          $"Pasta: {pasta07Set}\n\n" +
                          $"Próxima segunda ({proximaSegunda:dd/MM/yyyy}): {seasonProx} W{weekProx} (esperado: S04W01)\n" +
                          $"Pasta: {pastaProxima}",
                          "Teste de Calendário iRacing", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // MÉTODOS DO SISTEMA DE APRENDIZADO
        private void AbrirJanelaEnsinar(object sender, EventArgs e)
        {
            using (Form dlg = new Form())
            {
                dlg.Text = idiomaAtual == "EN" ? "Teach New Variations" : "Ensinar Novas Variações";
                dlg.Size = new Size(500, 350);
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.BackColor = Color.FromArgb(30, 30, 38);
                dlg.ForeColor = Color.White;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;

                Label lblTipo = new Label { Text = idiomaAtual == "EN" ? "Type:" : "Tipo:", Location = new Point(15, 20), AutoSize = true, ForeColor = Color.White };
                ComboBox cmbTipo = new ComboBox { Location = new Point(15, 45), Size = new Size(450, 25), DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Color.FromArgb(40, 40, 40), ForeColor = Color.White };
                cmbTipo.Items.AddRange(new object[] { idiomaAtual == "EN" ? "Car" : "Carro", idiomaAtual == "EN" ? "Track" : "Pista" });
                cmbTipo.SelectedIndex = 0;

                Label lblOficial = new Label { Text = idiomaAtual == "EN" ? "Official Name:" : "Nome Oficial:", Location = new Point(15, 85), AutoSize = true, ForeColor = Color.White };
                ComboBox cmbOficial = new ComboBox { Location = new Point(15, 110), Size = new Size(450, 25), DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Color.FromArgb(40, 40, 40), ForeColor = Color.White };

                Label lblVariacao = new Label { Text = idiomaAtual == "EN" ? "New Variation Found:" : "Nova Variação Encontrada:", Location = new Point(15, 150), AutoSize = true, ForeColor = Color.White };
                TextBox txtVariacao = new TextBox { Location = new Point(15, 175), Size = new Size(450, 25), BackColor = Color.FromArgb(40, 40, 40), ForeColor = Color.White };

                Button btnSalvar = new Button { Text = idiomaAtual == "EN" ? "Save" : "Salvar", Location = new Point(365, 220), Size = new Size(100, 35), BackColor = Color.FromArgb(37, 99, 235), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };

                cmbTipo.SelectedIndexChanged += (s, ev) =>
                {
                    cmbOficial.Items.Clear();
                    if (cmbTipo.SelectedIndex == 0)
                    {
                        cmbOficial.Items.AddRange(scanner.Catalog.CarrosMap.Values.Distinct().OrderBy(c => c).ToArray());
                    }
                    else
                    {
                        cmbOficial.Items.AddRange(scanner.Catalog.PistasMap.Values.Distinct().OrderBy(p => p).ToArray());
                    }
                    if (cmbOficial.Items.Count > 0) cmbOficial.SelectedIndex = 0;
                };

                // Popula inicialmente com carros
                cmbOficial.Items.AddRange(scanner.Catalog.CarrosMap.Values.Distinct().OrderBy(c => c).ToArray());
                if (cmbOficial.Items.Count > 0) cmbOficial.SelectedIndex = 0;

                btnSalvar.Click += (s, ev) =>
                {
                    try
                    {
                        if (cmbOficial.SelectedItem == null || string.IsNullOrWhiteSpace(txtVariacao.Text))
                        {
                            MessageBox.Show(idiomaAtual == "EN" ? "Fill all fields." : "Preencha todos os campos.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }

                        string oficial = cmbOficial.SelectedItem.ToString();
                        string variacao = txtVariacao.Text.Trim();

                        if (cmbTipo.SelectedIndex == 0)
                        {
                            _aprendizado.RegistrarCarroAprendido(oficial, variacao);
                            scanner.Catalog.AdicionarCarroManual(variacao, oficial);
                        }
                        else
                        {
                            _aprendizado.RegistrarPistaAprendida(oficial, variacao);
                            scanner.Catalog.AdicionarPistaManual(variacao, oficial);
                        }

                        MessageBox.Show(idiomaAtual == "EN" ? "Variation saved successfully!" : "Variação salva com sucesso!", "Sucesso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Erro: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };

                dlg.Controls.AddRange(new Control[] { lblTipo, cmbTipo, lblOficial, cmbOficial, lblVariacao, txtVariacao, btnSalvar });

                dlg.ShowDialog();
            }
        }

        private void ExportarAprendizado(object sender, EventArgs e)
        {
            try
            {
                SaveFileDialog dlg = new SaveFileDialog();
                dlg.Filter = "JSON Files (*.json)|*.json|All Files (*.*)|*.*";
                dlg.FileName = $"aprendizado_setupmanager_{DateTime.Now:yyyyMMdd_HHmmss}.json";

                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    string json = _aprendizado.ExportarAprendizado();
                    File.WriteAllText(dlg.FileName, json);
                    MessageBox.Show(idiomaAtual == "EN" ? "Learning exported successfully!" : "Aprendizado exportado com sucesso!", "Sucesso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ImportarAprendizado(object sender, EventArgs e)
        {
            try
            {
                OpenFileDialog dlg = new OpenFileDialog();
                dlg.Filter = "JSON Files (*.json)|*.json|All Files (*.*)|*.*";

                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    string json = File.ReadAllText(dlg.FileName);
                    _aprendizado.ImportarAprendizado(json);
                    MessageBox.Show(idiomaAtual == "EN" ? "Learning imported successfully!" : "Aprendizado importado com sucesso!", "Sucesso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LimparAprendizado(object sender, EventArgs e)
        {
            var confirm = MessageBox.Show(
                idiomaAtual == "EN" ? "This will delete all learned variations. Continue?" : "Isso irá apagar todas as variações aprendidas. Continuar?",
                "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (confirm == DialogResult.Yes)
            {
                _aprendizado.LimparAprendizado();
                MessageBox.Show(idiomaAtual == "EN" ? "Learning cleared successfully!" : "Aprendizado limpo com sucesso!", "Sucesso", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
    }
}