#nullable disable
using System;
using System.IO;
using System.Text.Json;

namespace SinisterSetupManager
{
    public class ConfiguracaoUsuario
    {
        public string CaminhoOrigemPadrao { get; set; }
        public string Idioma { get; set; } = "PT";
        public bool SempreCriarBackup { get; set; } = false;
        public string BackupPath { get; set; }
        public int UltimoPresetIndex { get; set; } = 0;
        public bool MostrarConfirmacaoDestrutiva { get; set; } = true;
        public bool AutoCorrigirNaoIdentificados { get; set; } = false;
        public string LojaPadrao { get; set; } = "HYMO";
        public string SeasonPadrao { get; set; } = "26S3";

        private static readonly string ConfigPath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "config_usuario.json");

        public static ConfiguracaoUsuario Carregar()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    string json = File.ReadAllText(ConfigPath);
                    var config = JsonSerializer.Deserialize<ConfiguracaoUsuario>(json);
                    if (config != null)
                        return config;
                }
            }
            catch { }

            // Retornar configuração padrão
            return new ConfiguracaoUsuario
            {
                CaminhoOrigemPadrao = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    "iRacing", "setups"),
                BackupPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    "iRacing", "setups_backup")
            };
        }

        public void Salvar()
        {
            try
            {
                string json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(ConfigPath, json);
            }
            catch (Exception ex)
            {
                throw new Exception($"Erro ao salvar configurações: {ex.Message}");
            }
        }
    }
}