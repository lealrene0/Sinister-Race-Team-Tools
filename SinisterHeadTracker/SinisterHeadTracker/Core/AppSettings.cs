using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace SinisterHeadTracker.Core
{
    /// <summary>
    /// Configurações do SinisterHeadTracker, salvas em
    /// %AppData%\SinisterHeadTracker\settings.ini (fora da pasta do programa,
    /// então funciona mesmo instalado em "Arquivos de Programas").
    /// As configurações de câmera/filtro ficam no perfil do próprio opentrack.
    /// </summary>
    public sealed class AppSettings
    {
        public bool AdjustOnStartup = true;
        public bool LockPitch = true;
        public bool LockRoll = true;
        public bool InvertYaw = false;
        public bool InvertPitch = false;
        public int SensitivityLevel = 0;     // 1x (igual estava)
        public double DeadzoneSize = 1.0;    // padrão do opentrack

        public static string FilePath =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                         "SinisterHeadTracker", "settings.ini");

        public static AppSettings Load()
        {
            var s = new AppSettings();
            try
            {
                if (!File.Exists(FilePath)) return s;

                var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (string line in File.ReadAllLines(FilePath, Encoding.UTF8))
                {
                    int eq = line.IndexOf('=');
                    if (eq > 0) map[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
                }

                s.AdjustOnStartup = GetBool(map, "adjust-on-startup", s.AdjustOnStartup);
                s.LockPitch = GetBool(map, "lock-pitch", s.LockPitch);
                s.LockRoll = GetBool(map, "lock-roll", s.LockRoll);
                s.InvertYaw = GetBool(map, "invert-yaw", s.InvertYaw);
                s.InvertPitch = GetBool(map, "invert-pitch", s.InvertPitch);
                if (map.TryGetValue("sensitivity-level", out string? sl) && int.TryParse(sl, out int sli)) s.SensitivityLevel = sli;
                if (map.TryGetValue("deadzone-size", out string? dz) &&
                    double.TryParse(dz, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double dzv))
                    s.DeadzoneSize = dzv;
            }
            catch
            {
                // arquivo corrompido/sem acesso: segue com o padrão
            }
            return s;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                var sb = new StringBuilder();
                sb.AppendLine("adjust-on-startup=" + B(AdjustOnStartup));
                sb.AppendLine("lock-pitch=" + B(LockPitch));
                sb.AppendLine("lock-roll=" + B(LockRoll));
                sb.AppendLine("invert-yaw=" + B(InvertYaw));
                sb.AppendLine("invert-pitch=" + B(InvertPitch));
                sb.AppendLine("sensitivity-level=" + SensitivityLevel);
                sb.AppendLine("deadzone-size=" + DeadzoneSize.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
                File.WriteAllText(FilePath, sb.ToString(), new UTF8Encoding(false));
            }
            catch
            {
                // sem acesso ao AppData: não salva, mas não derruba o app
            }
        }

        private static string B(bool v) => v ? "true" : "false";

        private static bool GetBool(Dictionary<string, string> map, string key, bool fallback) =>
            map.TryGetValue(key, out string? v) && bool.TryParse(v, out bool b) ? b : fallback;
    }
}
