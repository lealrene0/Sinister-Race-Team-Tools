using System.Diagnostics;
using System.Threading;
using SinisterHeadTracker.Core;

namespace SinisterHeadTracker
{
    internal static class Program
    {
        // Nomes fixos pra TODAS as versões (antigas e futuras): é isso que faz
        // uma versão "enxergar" a outra e não deixar abrir duas ao mesmo tempo.
        private const string ProcessName = "SinisterHeadTracker";
        private const string MutexName = "SinisterHeadTracker_SingleInstance";
        private const string ShowEventName = "SinisterHeadTracker_ShowWindow";

        /// <summary>Versão deste .exe (vem do &lt;Version&gt; do .csproj), ex.: "1.0.0".</summary>
        public static string VersionText { get; private set; } = "1.0.0";

        [STAThread]
        static void Main(string[] args)
        {
            ApplicationConfiguration.Initialize();

            Version myVersion = GetExeVersion(Environment.ProcessPath ?? Application.ExecutablePath) ?? new Version(0, 0);
            VersionText = $"{myVersion.Major}.{myVersion.Minor}.{Math.Max(0, myVersion.Build)}";

            // ---- Já tem um Sinister Head Tracker aberto (de qualquer versão/pasta)? ----
            if (!HandleOtherInstances(myVersion))
                return; // a outra (igual ou mais nova) foi trazida pra frente; esta fecha

            using var mutex = AcquireSingleInstanceMutex(out bool owned);
            if (!owned)
            {
                // corrida rara: outra instância abriu no mesmo instante
                SignalOtherToShow();
                return;
            }

            bool startInTray = args.Any(a => string.Equals(a, WindowsStartup.TrayArgument, StringComparison.OrdinalIgnoreCase));
            var form = new Form1(startInTray);

            using var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
            RegisteredWaitHandle wait = ThreadPool.RegisterWaitForSingleObject(showEvent, (_, _) =>
            {
                try { form.BeginInvoke(new Action(form.ShowFromTray)); } catch { }
            }, null, Timeout.Infinite, false);

            Application.Run(form);

            wait.Unregister(null);
            try { mutex.ReleaseMutex(); } catch { }
        }

        /// <summary>
        /// Procura outros SinisterHeadTracker.exe rodando (qualquer pasta: instalado,
        /// zip, Visual Studio...).
        ///  - Se TODOS forem mais antigos que este: fecha eles (e o opentrack
        ///    deles) e segue - a versão nova assume.
        ///  - Se algum for igual ou mais novo: traz ele pra frente e devolve false
        ///    (este não abre - nunca roda duas vezes).
        /// </summary>
        private static bool HandleOtherInstances(Version myVersion)
        {
            int myId = Environment.ProcessId;
            var others = Process.GetProcessesByName(ProcessName).Where(p => p.Id != myId).ToList();
            if (others.Count == 0) return true;

            try
            {
                var infos = others.Select(p => (Proc: p, Path: TryGetPath(p))).ToList();
                bool allOlder = infos.All(i => i.Path != null && (GetExeVersion(i.Path) ?? new Version(0, 0)) < myVersion);

                if (!allOlder)
                {
                    if (!SignalOtherToShow())
                    {
                        string where = infos.Select(i => i.Path).FirstOrDefault(p => p != null) ?? "";
                        MessageBox.Show("O Sinister Head Tracker já está aberto" +
                                        (where.Length > 0 ? ":\n" + where : ".") +
                                        "\n\nProcure o ícone dele na bandeja (perto do relógio).",
                                        "Já está aberto", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    return false;
                }

                // Versão(ões) antiga(s) aberta(s): fecha e assume.
                foreach (var (proc, path) in infos)
                {
                    try
                    {
                        proc.Kill(entireProcessTree: true); // leva o opentrack dela junto
                        proc.WaitForExit(5000);
                    }
                    catch
                    {
                        // já fechou sozinha
                    }
                    KillOpenTrackNextTo(path);
                }
                return true;
            }
            finally
            {
                foreach (var p in others) p.Dispose();
            }
        }

        /// <summary>Fecha um opentrack que tenha ficado aberto na pasta de uma versão antiga.</summary>
        private static void KillOpenTrackNextTo(string? exePath)
        {
            if (exePath == null) return;
            string expected = Path.Combine(Path.GetDirectoryName(exePath) ?? "", "opentrack", "install", "opentrack.exe");
            foreach (var p in Process.GetProcessesByName("opentrack"))
            {
                try
                {
                    if (string.Equals(TryGetPath(p), expected, StringComparison.OrdinalIgnoreCase))
                    {
                        p.Kill();
                        p.WaitForExit(3000);
                    }
                }
                catch { }
                finally { p.Dispose(); }
            }
        }

        private static Mutex AcquireSingleInstanceMutex(out bool owned)
        {
            var mutex = new Mutex(true, MutexName, out bool createdNew);
            owned = createdNew;
            if (!owned)
            {
                // a instância antiga acabou de ser fechada: o mutex dela fica
                // "abandonado" e passa pra nós
                try { owned = mutex.WaitOne(3000); }
                catch (AbandonedMutexException) { owned = true; }
            }
            return mutex;
        }

        private static bool SignalOtherToShow()
        {
            try
            {
                using var ev = EventWaitHandle.OpenExisting(ShowEventName);
                ev.Set();
                return true;
            }
            catch
            {
                return false; // versão bem antiga (sem esse sinal) ou fechando
            }
        }

        private static string? TryGetPath(Process p)
        {
            try { return p.MainModule?.FileName; }
            catch { return null; }
        }

        private static Version? GetExeVersion(string path)
        {
            try
            {
                var fvi = FileVersionInfo.GetVersionInfo(path);
                return new Version(fvi.FileMajorPart, fvi.FileMinorPart, fvi.FileBuildPart, fvi.FilePrivatePart);
            }
            catch
            {
                return null;
            }
        }
    }
}
