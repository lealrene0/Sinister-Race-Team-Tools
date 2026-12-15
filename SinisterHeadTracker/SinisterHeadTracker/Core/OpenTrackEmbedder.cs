using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace SinisterHeadTracker.Core
{
    /// <summary>Opções da nossa interface que viram configuração do perfil do opentrack.</summary>
    public sealed class OpenTrackOptions
    {
        public bool LockPitch = true;
        public bool LockRoll = true;
        public bool InvertYaw = false;
        public bool InvertPitch = false;
        /// <summary>Índice em <see cref="OpenTrackEmbedder.SensitivityLevels"/>.</summary>
        public int SensitivityLevel = 0;
        /// <summary>deadzone-size do NeuralNet Tracker (padrão dele: 1.0).</summary>
        public double DeadzoneSize = 1.0;
    }

    /// <summary>
    /// Roda o opentrack REAL (o .exe portátil deles, sem nenhuma modificação)
    /// como motor, com a nossa interface por cima. Licença ISC do opentrack
    /// permite esse uso - ver THIRD_PARTY_NOTICES.txt / botão "Sobre".
    ///
    /// Tudo aqui foi conferido no código-fonte do opentrack 2026.1.0:
    ///  - INICIAR SOZINHO: usamos a "detecção de jogo" oficial deles
    ///    (gui/process_detector.cpp): no globals.ini cadastramos o nosso .exe
    ///    -> perfil. Enquanto o SinisterHeadTracker.exe estiver rodando, o
    ///    opentrack carrega o perfil e aperta "Start" sozinho (checa a cada 1s).
    ///  - TRAVAR POSIÇÃO / EIXOS: no perfil, "&lt;eixo&gt;-source-index=6" é a opção
    ///    "Disabled" do eixo (logic/pipeline.cpp zera o eixo). X/Y/Z ficam
    ///    sempre desativados; pitch/roll seguem as nossas caixas "Travar".
    ///  - CENTRALIZAR: cadastramos Ctrl+Shift+F12 no atalho ALTERNATIVO de
    ///    centralizar ("center-alt" - o principal fica com o que você usar) e o
    ///    nosso botão "aperta" essas teclas. Os atalhos deles são lidos via
    ///    DirectInput em segundo plano, então funcionam com a janela escondida.
    ///  - JANELA: nunca fica solta. No modo normal fica presa num painel
    ///    invisível nosso (mesmo que o opentrack tente se mostrar, continua
    ///    escondida). No modo AJUSTE aparece inteira dentro do nosso app.
    /// </summary>
    public sealed class OpenTrackEmbedder : IDisposable
    {
        // ---------------- Win32 ----------------
        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);
        [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern IntPtr GetParent(IntPtr hWnd);
        [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr SetParent(IntPtr hWndChild, IntPtr hWndNewParent);
        [DllImport("user32.dll")] private static extern bool MoveWindow(IntPtr hWnd, int x, int y, int w, int h, bool repaint);
        [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
        [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")] private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")] private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr value);
        [DllImport("user32.dll", EntryPoint = "GetWindowLong")] private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll", EntryPoint = "SetWindowLong")] private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int value);

        [DllImport("user32.dll", SetLastError = true)] private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("kernel32.dll", SetLastError = true)] private static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)] private static extern bool QueryFullProcessImageName(IntPtr hProcess, int flags, StringBuilder exeName, ref int size);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern bool CloseHandle(IntPtr handle);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr CreateJobObject(IntPtr attrs, string? name);
        [DllImport("kernel32.dll")] private static extern bool SetInformationJobObject(IntPtr job, int infoClass, ref JOBOBJECT_EXTENDED_LIMIT_INFORMATION info, int size);
        [DllImport("kernel32.dll")] private static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);

        [StructLayout(LayoutKind.Sequential)] private struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT { public uint type; public InputUnion U; }
        [StructLayout(LayoutKind.Explicit)]
        private struct InputUnion { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr dwExtraInfo; }
        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr dwExtraInfo; }

        [StructLayout(LayoutKind.Sequential)]
        private struct JOBOBJECT_BASIC_LIMIT_INFORMATION
        {
            public long PerProcessUserTimeLimit, PerJobUserTimeLimit;
            public uint LimitFlags;
            public UIntPtr MinimumWorkingSetSize, MaximumWorkingSetSize;
            public uint ActiveProcessLimit;
            public UIntPtr Affinity;
            public uint PriorityClass, SchedulingClass;
        }
        [StructLayout(LayoutKind.Sequential)]
        private struct IO_COUNTERS { public ulong Read, Write, Other, ReadBytes, WriteBytes, OtherBytes; }
        [StructLayout(LayoutKind.Sequential)]
        private struct JOBOBJECT_EXTENDED_LIMIT_INFORMATION
        {
            public JOBOBJECT_BASIC_LIMIT_INFORMATION BasicLimitInformation;
            public IO_COUNTERS IoInfo;
            public UIntPtr ProcessMemoryLimit, JobMemoryLimit, PeakProcessMemoryUsed, PeakJobMemoryUsed;
        }

        private const int GWL_STYLE = -16;
        private const long WS_CHILD = 0x40000000L;
        private const long WS_POPUP = 0x80000000L;
        private const long WS_CAPTION = 0x00C00000L;
        private const long WS_THICKFRAME = 0x00040000L;
        private const long WS_MINIMIZEBOX = 0x00020000L;
        private const long WS_MAXIMIZEBOX = 0x00010000L;
        private const long WS_SYSMENU = 0x00080000L;
        private const int SW_HIDE = 0;
        private const int SW_SHOW = 5;
        private const uint WM_CLOSE = 0x0010;
        private const uint INPUT_KEYBOARD = 1;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const uint KEYEVENTF_SCANCODE = 0x0008;
        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;

        // Ctrl+Shift+F12 - escrito no perfil como "center-alt" (formato QKeySequence PortableText).
        private const string CenterHotkeyText = "Ctrl+Shift+F12";
        private const ushort ScanLCtrl = 0x1D, ScanLShift = 0x2A, ScanF12 = 0x58;

        private const int AxisDisabled = 6; // índice "Disabled" no combo de origem do eixo
        private const int AxisYaw = 3, AxisPitch = 4, AxisRoll = 5;

        // ---------------- sensibilidade ----------------
        // Com a curva de mapeamento linear (sem pontos), o opentrack faz uma reta
        // de (0,0) até (max-value, max-output-value) - spline.cpp,
        // update_interp_data. Então ganho = saída / entrada. Os valores
        // possíveis são os do enum max_clamp (spline/axis-opts.hpp).
        public readonly struct SensitivityLevel
        {
            public readonly double Gain;
            public readonly int YawIn, YawOut, PitchIn, PitchOut;
            public SensitivityLevel(double gain, int yawIn, int yawOut, int pitchIn, int pitchOut)
            { Gain = gain; YawIn = yawIn; YawOut = yawOut; PitchIn = pitchIn; PitchOut = pitchOut; }
        }

        public static readonly SensitivityLevel[] SensitivityLevels =
        {
            //                     ganho  yaw entra/sai   pitch entra/sai (pitch vai no máx. 90°)
            new SensitivityLevel(1.0,  180, -180,       90, -90),
            new SensitivityLevel(2.0,   90, -180,       45, -90),
            new SensitivityLevel(3.0,   60, -180,       30, -90),
            new SensitivityLevel(4.0,   45, -180,       20, -90), // pitch 4.5x (mais próximo possível)
            new SensitivityLevel(6.0,   30, -180,       15, -90),
            new SensitivityLevel(9.0,   20, -180,       10, -90),
        };

        // ---------------- estado ----------------
        private Process? _process;
        private IntPtr _hwnd = IntPtr.Zero;
        private IntPtr _jobHandle = IntPtr.Zero;
        private long _originalStyle;
        private Size _naturalSize;
        private Control? _fullHost;    // painel grande: janela inteira do opentrack (modo AJUSTE)
        private Control? _hiddenHost;  // painel invisível: onde a janela fica presa no modo normal
        private Control? _attachedTo;
        private bool _wantFullPanel;
        private Size? _formSizeBeforeEmbed;
        private System.Windows.Forms.Timer? _findWindowTimer;
        private System.Windows.Forms.Timer? _guardTimer;
        private DateTime _startTime;

        /// <summary>Disparado (thread da UI) quando a janela do opentrack foi encontrada e presa.</summary>
        public event Action? WindowReady;

        public bool IsRunning => _process != null && !_process.HasExited;
        public bool WindowFound => _hwnd != IntPtr.Zero;

        public static string InstallDir =>
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "opentrack", "install");

        public static string ExpectedExePath => Path.Combine(InstallDir, "opentrack.exe");

        public static bool IsAvailable => File.Exists(ExpectedExePath);

        // ======================================================================
        // Preparação do perfil (antes de abrir o opentrack)
        // ======================================================================

        /// <summary>
        /// Escreve globals.ini (detecção do nosso .exe) e o perfil ativo
        /// (eixos travados, módulos, atalho de centralizar). Só troca essas
        /// chaves - câmera, curvas e o resto que você ajustou no opentrack
        /// continuam iguais. Devolve o nome do perfil usado.
        /// </summary>
        public static string PrepareProfile(OpenTrackOptions opts)
        {
            Directory.CreateDirectory(InstallDir);

            // Modo portátil: config dentro da pasta install, não no registro/Documentos.
            string portableMarker = Path.Combine(InstallDir, "portable.txt");
            if (!File.Exists(portableMarker))
                File.WriteAllText(portableMarker, "");

            // ---- globals.ini ----
            string globalsPath = Path.Combine(InstallDir, "globals.ini");
            var globals = OpenTrackIni.Load(globalsPath);

            string profile = globals.GetString("General", "settings-filename") ?? "";
            if (string.IsNullOrWhiteSpace(profile))
                profile = "default.ini";

            // executable-list = registros separados por 0x1E, cada um "exe" 0x1F "perfil".
            const char RS = '\u001e', US = '\u001f';
            string ourExe = Path.GetFileName(Application.ExecutablePath);
            var entries = new List<KeyValuePair<string, string>>();
            string existing = globals.GetString("General", "executable-list") ?? "";
            foreach (string rec in existing.Split(new[] { RS }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] parts = rec.Split(US);
                if (parts.Length != 2 || parts[0].Length == 0 || parts[1].Length == 0) continue;
                if (string.Equals(parts[0], ourExe, StringComparison.OrdinalIgnoreCase)) continue;
                entries.Add(new KeyValuePair<string, string>(parts[0], parts[1]));
            }
            entries.Add(new KeyValuePair<string, string>(ourExe, profile));

            var sb = new StringBuilder();
            foreach (var kv in entries)
                sb.Append(RS).Append(kv.Key).Append(US).Append(kv.Value);

            globals.SetString("General", "executable-list", sb.ToString());
            globals.SetBool("General", "executable-detector-enabled", true);
            globals.Save();

            // ---- perfil (ini\<perfil>) ----
            string profilePath = Path.Combine(InstallDir, "ini", profile);
            var ini = OpenTrackIni.Load(profilePath);

            ini.SetString("modules", "tracker-dll", "neuralnet");
            ini.SetString("modules", "filter-dll", "nm");
            ini.SetString("modules", "protocol-dll", "freetrack");

            const string ui = "opentrack-ui";
            ini.SetInt(ui, "x-source-index", AxisDisabled);
            ini.SetInt(ui, "y-source-index", AxisDisabled);
            ini.SetInt(ui, "z-source-index", AxisDisabled);
            ini.SetInt(ui, "yaw-source-index", AxisYaw);
            ini.SetInt(ui, "pitch-source-index", opts.LockPitch ? AxisDisabled : AxisPitch);
            ini.SetInt(ui, "roll-source-index", opts.LockRoll ? AxisDisabled : AxisRoll);
            ini.SetBool(ui, "yaw-invert-sign", opts.InvertYaw);
            ini.SetBool(ui, "pitch-invert-sign", opts.InvertPitch);
            ini.SetBool(ui, "center-at-startup", true);

            // Sensibilidade: curva linear (apaga pontos de curva manual, se houver)
            // + faixa de entrada/saída do eixo.
            var lvl = SensitivityLevels[Math.Clamp(opts.SensitivityLevel, 0, SensitivityLevels.Length - 1)];
            ini.SetBool(ui, "apply-mapping-curves", true);
            foreach (string spline in new[] { "spline-yaw", "alt-spline-yaw", "spline-pitch", "alt-spline-pitch" })
                ini.Remove(spline, "points");
            const string map = "opentrack-mappings";
            ini.SetInt(map, "yaw-max-value", lvl.YawIn);
            ini.SetInt(map, "yaw-max-output-value", lvl.YawOut);
            ini.SetInt(map, "pitch-max-value", lvl.PitchIn);
            ini.SetInt(map, "pitch-max-output-value", lvl.PitchOut);

            // Zona morta do filtro interno do NeuralNet (em "desvios" da incerteza da rede).
            ini.SetDouble("neuralnet-tracker", "deadzone-size", Math.Clamp(opts.DeadzoneSize, 0.0, 3.0));
            ini.SetBool("neuralnet-tracker", "internal-filter-enabled", true);

            ini.SetString(ui, "keycode-center-alt", CenterHotkeyText);
            ini.SetString(ui, "guid-center-alt", "");
            ini.SetInt(ui, "button-center-alt", -1);

            ini.Save();
            return profile;
        }

        // ======================================================================
        // Processos já abertos
        // ======================================================================

        private static string? GetProcessPath(Process p)
        {
            IntPtr h = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, p.Id);
            if (h == IntPtr.Zero) return null;
            try
            {
                var sb = new StringBuilder(1024);
                int size = sb.Capacity;
                return QueryFullProcessImageName(h, 0, sb, ref size) ? sb.ToString() : null;
            }
            finally
            {
                CloseHandle(h);
            }
        }

        /// <summary>
        /// Fecha um opentrack da NOSSA pasta que tenha ficado aberto (ex.: o app
        /// fechou de forma inesperada). Se houver um opentrack de OUTRA pasta
        /// aberto, devolve o caminho dele - dois opentrack brigam pela câmera e
        /// pela memória FreeTrack, então o usuário precisa fechar aquele.
        /// </summary>
        public static string? CloseLeftoversAndFindForeign()
        {
            string ours = Path.GetFullPath(ExpectedExePath);
            string? foreign = null;

            foreach (var p in Process.GetProcessesByName("opentrack"))
            {
                try
                {
                    string? path = GetProcessPath(p);
                    if (path != null && string.Equals(Path.GetFullPath(path), ours, StringComparison.OrdinalIgnoreCase))
                    {
                        // escondido não tem "janela principal" -> CloseMainWindow devolve false
                        if (!p.CloseMainWindow() || !p.WaitForExit(3000))
                            p.Kill();
                    }
                    else
                    {
                        foreign = path ?? "opentrack.exe (outra pasta)";
                    }
                }
                catch
                {
                    // processo pode ter fechado sozinho no meio do caminho
                }
                finally
                {
                    p.Dispose();
                }
            }
            return foreign;
        }

        // ======================================================================
        // Iniciar / encaixar / esconder
        // ======================================================================

        public void Start(Control fullHost, Control hiddenHost, bool showFullPanel)
        {
            if (IsRunning) return;
            if (!IsAvailable) throw new FileNotFoundException("opentrack.exe não encontrado", ExpectedExePath);

            _fullHost = fullHost;
            _hiddenHost = hiddenHost;
            _wantFullPanel = showFullPanel;
            _hwnd = IntPtr.Zero;
            _attachedTo = null;

            var psi = new ProcessStartInfo
            {
                FileName = ExpectedExePath,
                WorkingDirectory = InstallDir,
                UseShellExecute = false,
                // Pede ao Windows pra já criar a janela dele escondida (evita
                // "piscar" na tela antes de a gente prender ela no nosso painel).
                WindowStyle = ProcessWindowStyle.Hidden,
            };
            _process = Process.Start(psi) ?? throw new InvalidOperationException("Process.Start devolveu null");
            _startTime = DateTime.UtcNow;

            AttachToKillOnCloseJob(_process);

            fullHost.Resize -= Host_Resize;
            fullHost.Resize += Host_Resize;

            // Procura a janela bem rápido pra prender antes de ela aparecer.
            _findWindowTimer = new System.Windows.Forms.Timer { Interval = 30 };
            _findWindowTimer.Tick += FindWindowTimer_Tick;
            _findWindowTimer.Start();
        }

        /// <summary>
        /// Se o nosso app fechar de forma inesperada (crash), o Windows mata o
        /// opentrack junto - senão ele ficaria rodando escondido, segurando a câmera.
        /// </summary>
        private void AttachToKillOnCloseJob(Process p)
        {
            try
            {
                _jobHandle = CreateJobObject(IntPtr.Zero, null);
                if (_jobHandle == IntPtr.Zero) return;

                var info = new JOBOBJECT_EXTENDED_LIMIT_INFORMATION();
                info.BasicLimitInformation.LimitFlags = 0x2000; // JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE
                SetInformationJobObject(_jobHandle, 9 /* JobObjectExtendedLimitInformation */, ref info,
                    Marshal.SizeOf(typeof(JOBOBJECT_EXTENDED_LIMIT_INFORMATION)));
                AssignProcessToJobObject(_jobHandle, p.Handle);
            }
            catch
            {
                // não é crítico - só uma proteção extra
            }
        }

        private void FindWindowTimer_Tick(object? sender, EventArgs e)
        {
            if (_process == null || _process.HasExited)
            {
                StopFindTimer();
                return;
            }

            IntPtr hwnd = FindMainWindow(_process.Id);
            if (hwnd == IntPtr.Zero)
            {
                if ((DateTime.UtcNow - _startTime).TotalSeconds > 20)
                    StopFindTimer(); // desiste; o rastreamento continua mesmo assim
                return;
            }

            StopFindTimer();
            _hwnd = hwnd;
            _originalStyle = GetStyle(hwnd);
            if (GetWindowRect(hwnd, out RECT r))
                _naturalSize = new Size(r.Right - r.Left, r.Bottom - r.Top);

            // Prende a janela deles DENTRO de um painel nosso. Mesmo que o
            // opentrack chame show() de novo por conta própria, ela continua
            // presa lá dentro - nunca mais aparece flutuando.
            ApplyPlacement();

            // Vigia: se por algum motivo a janela "escapar", prende de novo.
            _guardTimer = new System.Windows.Forms.Timer { Interval = 250 };
            _guardTimer.Tick += GuardTimer_Tick;
            _guardTimer.Start();

            WindowReady?.Invoke();
        }

        private void GuardTimer_Tick(object? sender, EventArgs e)
        {
            if (_hwnd == IntPtr.Zero || !IsWindow(_hwnd))
            {
                StopGuardTimer();
                return;
            }

            Control? target = _wantFullPanel ? _fullHost : _hiddenHost;
            if (target == null) return;

            if (GetParent(_hwnd) != target.Handle || (GetStyle(_hwnd) & WS_CHILD) == 0)
                ApplyPlacement();
        }

        private void StopFindTimer()
        {
            if (_findWindowTimer == null) return;
            _findWindowTimer.Stop();
            _findWindowTimer.Tick -= FindWindowTimer_Tick;
            _findWindowTimer.Dispose();
            _findWindowTimer = null;
        }

        private void StopGuardTimer()
        {
            if (_guardTimer == null) return;
            _guardTimer.Stop();
            _guardTimer.Tick -= GuardTimer_Tick;
            _guardTimer.Dispose();
            _guardTimer = null;
        }

        /// <summary>
        /// Janela principal do opentrack: do nosso processo e com o título no
        /// formato deles "opentrack-&lt;versão&gt; :: &lt;perfil&gt;"
        /// (main-window.cpp, set_title). Não exige estar visível - assim
        /// achamos ela mesmo se nascer escondida.
        /// </summary>
        private static IntPtr FindMainWindow(int pid)
        {
            IntPtr found = IntPtr.Zero;
            EnumWindows((h, _) =>
            {
                GetWindowThreadProcessId(h, out uint wpid);
                if (wpid != (uint)pid) return true;

                var sb = new StringBuilder(256);
                GetWindowText(h, sb, sb.Capacity);
                string title = sb.ToString();
                if (title.StartsWith("opentrack", StringComparison.OrdinalIgnoreCase) && title.Contains("::"))
                {
                    found = h;
                    return false;
                }
                return true;
            }, IntPtr.Zero);
            return found;
        }

        /// <summary>
        /// true = janela inteira do opentrack visível no painel grande (modo
        /// AJUSTE); false = presa no painel invisível (modo normal, escondida).
        /// </summary>
        public void SetPanelVisible(bool showFullPanel)
        {
            _wantFullPanel = showFullPanel;
            ApplyPlacement();
        }

        /// <summary>Coloca a janela deles (como "filha", sem borda/título) no painel certo.</summary>
        private void ApplyPlacement()
        {
            if (_hwnd == IntPtr.Zero || !IsWindow(_hwnd)) return;
            Control? target = _wantFullPanel ? _fullHost : _hiddenHost;
            if (target == null) return;

            long style = _originalStyle;
            style &= ~(WS_POPUP | WS_CAPTION | WS_THICKFRAME | WS_MINIMIZEBOX | WS_MAXIMIZEBOX | WS_SYSMENU);
            style |= WS_CHILD;
            if (GetStyle(_hwnd) != style)
                SetStyle(_hwnd, style);

            if (GetParent(_hwnd) != target.Handle)
                SetParent(_hwnd, target.Handle);
            _attachedTo = target;

            if (_wantFullPanel)
                GrowFormToFit();
            else
                RestoreFormSize();

            PositionWindow();
            ShowWindow(_hwnd, SW_SHOW);
        }

        private void PositionWindow()
        {
            if (_attachedTo == null || _hwnd == IntPtr.Zero) return;

            if (_attachedTo == _fullHost)
            {
                MoveWindow(_hwnd, 0, 0, _attachedTo.ClientSize.Width, _attachedTo.ClientSize.Height, true);
            }
            else if (!_naturalSize.IsEmpty)
            {
                MoveWindow(_hwnd, 0, 0, _naturalSize.Width, _naturalSize.Height, true);
            }
        }

        /// <summary>Solta a janela do nosso painel (usado só ao fechar o opentrack).</summary>
        private void Detach()
        {
            ShowWindow(_hwnd, SW_HIDE);
            if (_attachedTo != null)
            {
                SetParent(_hwnd, IntPtr.Zero);
                SetStyle(_hwnd, _originalStyle);
                _attachedTo = null;
            }
            RestoreFormSize();
        }

        /// <summary>
        /// A janela do opentrack tem um tamanho mínimo; se o painel grande for
        /// menor, ela fica cortada. Então aumentamos a NOSSA janela o suficiente.
        /// </summary>
        private void GrowFormToFit()
        {
            if (_fullHost == null || _naturalSize.IsEmpty) return;
            Form? form = _fullHost.FindForm();
            if (form == null || form.WindowState != FormWindowState.Normal) return;

            int dw = Math.Max(0, _naturalSize.Width - _fullHost.ClientSize.Width);
            int dh = Math.Max(0, _naturalSize.Height - _fullHost.ClientSize.Height);
            if (dw == 0 && dh == 0) return;

            _formSizeBeforeEmbed ??= form.Size;
            form.Size = new Size(form.Width + dw, form.Height + dh);
        }

        private void RestoreFormSize()
        {
            if (_formSizeBeforeEmbed == null || _fullHost == null) return;
            Form? form = _fullHost.FindForm();
            if (form != null && form.WindowState == FormWindowState.Normal)
                form.Size = _formSizeBeforeEmbed.Value;
            _formSizeBeforeEmbed = null;
        }

        private void Host_Resize(object? sender, EventArgs e)
        {
            if (_attachedTo == _fullHost)
                PositionWindow();
        }

        private static long GetStyle(IntPtr h) =>
            IntPtr.Size == 8 ? GetWindowLongPtr64(h, GWL_STYLE).ToInt64() : (uint)GetWindowLong32(h, GWL_STYLE);

        private static void SetStyle(IntPtr h, long style)
        {
            if (IntPtr.Size == 8)
                SetWindowLongPtr64(h, GWL_STYLE, new IntPtr(style));
            else
                SetWindowLong32(h, GWL_STYLE, unchecked((int)style));
        }

        // ======================================================================
        // Centralizar (aperta o atalho center-alt que cadastramos no perfil)
        // ======================================================================

        public void Center()
        {
            if (!IsRunning) return;

            INPUT Key(ushort scan, bool up) => new INPUT
            {
                type = INPUT_KEYBOARD,
                U = new InputUnion
                {
                    ki = new KEYBDINPUT { wScan = scan, dwFlags = KEYEVENTF_SCANCODE | (up ? KEYEVENTF_KEYUP : 0) }
                }
            };

            int size = Marshal.SizeOf(typeof(INPUT));
            SendInput(3, new[] { Key(ScanLCtrl, false), Key(ScanLShift, false), Key(ScanF12, false) }, size);
            // o opentrack lê o teclado por polling (DirectInput) - segura um instante
            Thread.Sleep(80);
            SendInput(3, new[] { Key(ScanF12, true), Key(ScanLShift, true), Key(ScanLCtrl, true) }, size);
        }

        // ======================================================================
        // Parar
        // ======================================================================

        public void Stop()
        {
            StopFindTimer();
            StopGuardTimer();
            if (_fullHost != null)
                _fullHost.Resize -= Host_Resize;

            try
            {
                if (_hwnd != IntPtr.Zero && IsWindow(_hwnd))
                {
                    Detach();
                    // Fechamento normal (o opentrack para o rastreamento e libera a câmera).
                    PostMessage(_hwnd, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                }

                if (_process != null && !_process.HasExited)
                {
                    if (_hwnd == IntPtr.Zero)
                        _process.CloseMainWindow();
                    if (!_process.WaitForExit(4000))
                        _process.Kill();
                }
            }
            catch
            {
                // processo pode já ter fechado sozinho
            }
            finally
            {
                _process?.Dispose();
                _process = null;
                _hwnd = IntPtr.Zero;
                _attachedTo = null;
                if (_jobHandle != IntPtr.Zero)
                {
                    CloseHandle(_jobHandle);
                    _jobHandle = IntPtr.Zero;
                }
            }
        }

        public void Dispose() => Stop();
    }
}
