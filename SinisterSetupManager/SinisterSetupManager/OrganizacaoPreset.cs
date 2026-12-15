#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace SinisterSetupManager
{
    public class OrganizacaoPreset
    {
        public string Nome { get; set; }
        public int ModoDestino { get; set; } // 0=Oficial, 1=MesmaPasta, 2=ApenasSoltos
        public bool MoverArquivos { get; set; }
        public bool CriarPastaLoja { get; set; }
        public bool CriarPastaSeason { get; set; }
        public string LojaPadrao { get; set; } = "HYMO";
        public string SeasonPadrao { get; set; } = "26S3";
        public bool UsarPadraoHYMO { get; set; } = false; // Padrão Discord: LOJA_SERIE_SEASON_CARRO_PISTA_TIPO
        public string SeriePadrao { get; set; } = "GTS"; // Para padrão HYMO
        /// <summary>
        /// Setup com carro identificado mas SEM pista: true = fica na raiz da pasta do
        /// carro (o iRacing le setups de qualquer subpasta, inclusive da raiz);
        /// false = vai para _NAO_IDENTIFICADOS.
        /// </summary>
        public bool SemPistaNaRaizDoCarro { get; set; } = true;

        public DateTime CriadoEm { get; set; }
        public DateTime UltimaModificacao { get; set; }

        public OrganizacaoPreset()
        {
            CriadoEm = DateTime.Now;
            UltimaModificacao = DateTime.Now;
        }

        public void AtualizarTimestamp()
        {
            UltimaModificacao = DateTime.Now;
        }
    }

    public class PresetManager
    {
        private readonly string _presetsPath;
        private List<OrganizacaoPreset> _presets;

        public PresetManager()
        {
            _presetsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "presets.json");
            _presets = new List<OrganizacaoPreset>();
            CarregarPresets();
        }

        public List<OrganizacaoPreset> Presets => _presets;

        public void CarregarPresets()
        {
            try
            {
                if (File.Exists(_presetsPath))
                {
                    string json = File.ReadAllText(_presetsPath);
                    _presets = JsonSerializer.Deserialize<List<OrganizacaoPreset>>(json) ?? new List<OrganizacaoPreset>();
                }
                else
                {
                    // Criar presets padrão se não existir arquivo
                    CriarPresetsPadrao();
                }
            }
            catch
            {
                _presets = new List<OrganizacaoPreset>();
                CriarPresetsPadrao();
            }
        }

        private void CriarPresetsPadrao()
        {
            _presets = new List<OrganizacaoPreset>
            {
                new OrganizacaoPreset
                {
                    Nome = "🏁 Padrão iRacing (Recomendado)",
                    ModoDestino = 0,
                    MoverArquivos = true,
                    CriarPastaLoja = false,
                    CriarPastaSeason = false,
                    LojaPadrao = "HYMO",
                    SeasonPadrao = "26S3"
                },
                new OrganizacaoPreset
                {
                    Nome = "📁 Organizar na Origem",
                    ModoDestino = 1,
                    MoverArquivos = false,
                    CriarPastaLoja = false,
                    CriarPastaSeason = true,
                    LojaPadrao = "HYMO",
                    SeasonPadrao = "26S3"
                },
                new OrganizacaoPreset
                {
                    Nome = "⚡ Apenas Soltos (Sem Subpastas)",
                    ModoDestino = 2,
                    MoverArquivos = true,
                    CriarPastaLoja = false,
                    CriarPastaSeason = false,
                    LojaPadrao = "",
                    SeasonPadrao = ""
                },
                new OrganizacaoPreset
                {
                    Nome = "📤 Exportar para Discord (Padrão HYMO)",
                    ModoDestino = 0,
                    MoverArquivos = false,
                    CriarPastaLoja = false,
                    CriarPastaSeason = false,
                    LojaPadrao = "HYMO",
                    SeasonPadrao = "26S3",
                    UsarPadraoHYMO = true,
                    SeriePadrao = "GTS"
                }
            };
            SalvarPresets();
        }

        public void SalvarPresets()
        {
            try
            {
                string json = JsonSerializer.Serialize(_presets, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_presetsPath, json);
            }
            catch (Exception ex)
            {
                throw new Exception($"Erro ao salvar presets: {ex.Message}");
            }
        }

        public void AdicionarPreset(OrganizacaoPreset preset)
        {
            if (string.IsNullOrWhiteSpace(preset.Nome))
                throw new Exception("Nome do preset não pode ser vazio");

            // Verificar duplicidade
            if (_presets.Exists(p => p.Nome.Equals(preset.Nome, StringComparison.OrdinalIgnoreCase)))
                throw new Exception("Já existe um preset com este nome");

            preset.CriadoEm = DateTime.Now;
            preset.AtualizarTimestamp();
            _presets.Add(preset);
            SalvarPresets();
        }

        public void AtualizarPreset(int index, OrganizacaoPreset preset)
        {
            if (index < 0 || index >= _presets.Count)
                throw new Exception("Índice inválido");

            preset.AtualizarTimestamp();
            _presets[index] = preset;
            SalvarPresets();
        }

        public void ExcluirPreset(int index)
        {
            if (index < 0 || index >= _presets.Count)
                throw new Exception("Índice inválido");

            _presets.RemoveAt(index);
            SalvarPresets();
        }

        public OrganizacaoPreset ObterPreset(int index)
        {
            if (index < 0 || index >= _presets.Count)
                return null;

            return _presets[index];
        }
    }
}