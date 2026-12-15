using System;
using System.Diagnostics;

namespace SinisterHeadTracker.Core
{
    /// <summary>
    /// Vigia (a cada 2 s) se o iRacing está aberto, olhando os processos:
    ///  - iRacingUI*  = a interface/launcher do iRacing (onde você escolhe a corrida)
    ///  - iRacingSim* = o simulador em si (ex.: iRacingSim64DX11.exe, quando entra na sessão)
    /// O iRacingService (que fica sempre rodando) é ignorado de propósito.
    /// </summary>
    public sealed class IRacingWatcher : IDisposable
    {
        private readonly System.Windows.Forms.Timer _timer;

        public bool UiRunning { get; private set; }
        public bool SimRunning { get; private set; }
        public bool AnyRunning => UiRunning || SimRunning;

        /// <summary>iRacing (interface ou simulador) acabou de abrir.</summary>
        public event Action? IRacingOpened;
        /// <summary>O simulador acabou de abrir (você está entrando numa sessão/pista).</summary>
        public event Action? SimStarted;
        /// <summary>iRacing fechou por completo.</summary>
        public event Action? IRacingClosed;

        public IRacingWatcher()
        {
            _timer = new System.Windows.Forms.Timer { Interval = 2000 };
            _timer.Tick += (s, e) => Check();
        }

        public void Start()
        {
            Check();
            _timer.Start();
        }

        private void Check()
        {
            bool ui = false, sim = false;
            foreach (Process p in Process.GetProcesses())
            {
                try
                {
                    string n = p.ProcessName;
                    if (n.StartsWith("iRacingUI", StringComparison.OrdinalIgnoreCase)) ui = true;
                    else if (n.StartsWith("iRacingSim", StringComparison.OrdinalIgnoreCase)) sim = true;
                }
                catch
                {
                    // processo pode ter fechado no meio da leitura
                }
                finally
                {
                    p.Dispose();
                }
            }

            bool wasAny = AnyRunning, wasSim = SimRunning;
            UiRunning = ui;
            SimRunning = sim;

            if (!wasAny && AnyRunning) IRacingOpened?.Invoke();
            if (!wasSim && SimRunning) SimStarted?.Invoke();
            if (wasAny && !AnyRunning) IRacingClosed?.Invoke();
        }

        public void Dispose()
        {
            _timer.Stop();
            _timer.Dispose();
        }
    }
}
