using System;
using System.Windows.Forms;
using Microsoft.Win32;

namespace SinisterHeadTracker.Core
{
    /// <summary>
    /// "Iniciar junto com o Windows": um valor em
    /// HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run
    /// (só do usuário, não precisa de administrador). Abre com --tray: fica
    /// quietinho na bandeja até o iRacing abrir.
    /// </summary>
    public static class WindowsStartup
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "SinisterHeadTracker";
        public const string TrayArgument = "--tray";

        private static string Command => $"\"{Application.ExecutablePath}\" {TrayArgument}";

        public static bool IsEnabled
        {
            get
            {
                try
                {
                    using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKey, false);
                    return key?.GetValue(ValueName) is string;
                }
                catch
                {
                    return false;
                }
            }
        }

        public static void SetEnabled(bool enabled)
        {
            using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey, true);
            if (enabled)
                key.SetValue(ValueName, Command, RegistryValueKind.String);
            else
                key.DeleteValue(ValueName, false);
        }

        /// <summary>
        /// Se o programa mudou de pasta (ex.: reinstalado), atualiza o caminho
        /// gravado pra continuar abrindo com o Windows.
        /// </summary>
        public static void RefreshPathIfEnabled()
        {
            try
            {
                using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKey, true);
                if (key?.GetValue(ValueName) is string current &&
                    !string.Equals(current, Command, StringComparison.OrdinalIgnoreCase))
                    key.SetValue(ValueName, Command, RegistryValueKind.String);
            }
            catch
            {
                // sem acesso: deixa como está
            }
        }
    }
}
