#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace SinisterSetupManager
{
    public class AprendizadoAutomatico
    {
        private readonly string _aprendizadoPath;
        private Dictionary<string, List<string>> _carrosAprendidos;
        private Dictionary<string, List<string>> _pistasAprendidas;

        public AprendizadoAutomatico()
        {
            _aprendizadoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "aprendizado.json");
            CarregarAprendizado();
        }

        private void CarregarAprendizado()
        {
            try
            {
                if (File.Exists(_aprendizadoPath))
                {
                    string json = File.ReadAllText(_aprendizadoPath);
                    var dados = JsonSerializer.Deserialize<AprendizadoData>(json);
                    if (dados != null)
                    {
                        _carrosAprendidos = dados.Carros ?? new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
                        _pistasAprendidas = dados.Pistas ?? new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
                    }
                }
            }
            catch
            {
                _carrosAprendidos = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
                _pistasAprendidas = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            }

            if (_carrosAprendidos == null)
                _carrosAprendidos = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

            if (_pistasAprendidas == null)
                _pistasAprendidas = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        }

        private void SalvarAprendizado()
        {
            try
            {
                var dados = new AprendizadoData
                {
                    Carros = _carrosAprendidos,
                    Pistas = _pistasAprendidas
                };

                string json = JsonSerializer.Serialize(dados, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_aprendizadoPath, json);
            }
            catch (Exception ex)
            {
                throw new Exception($"Erro ao salvar aprendizado: {ex.Message}");
            }
        }

        // Registra uma nova variação de carro aprendida
        public void RegistrarCarroAprendido(string carroOficial, string variacaoEncontrada)
        {
            if (string.IsNullOrWhiteSpace(carroOficial) || string.IsNullOrWhiteSpace(variacaoEncontrada))
                return;

            if (!_carrosAprendidos.ContainsKey(carroOficial))
                _carrosAprendidos[carroOficial] = new List<string>();

            if (!_carrosAprendidos[carroOficial].Contains(variacaoEncontrada, StringComparer.OrdinalIgnoreCase))
            {
                _carrosAprendidos[carroOficial].Add(variacaoEncontrada);
                SalvarAprendizado();
            }
        }

        // Registra uma nova variação de pista aprendida
        public void RegistrarPistaAprendida(string pistaOficial, string variacaoEncontrada)
        {
            if (string.IsNullOrWhiteSpace(pistaOficial) || string.IsNullOrWhiteSpace(variacaoEncontrada))
                return;

            if (!_pistasAprendidas.ContainsKey(pistaOficial))
                _pistasAprendidas[pistaOficial] = new List<string>();

            if (!_pistasAprendidas[pistaOficial].Contains(variacaoEncontrada, StringComparer.OrdinalIgnoreCase))
            {
                _pistasAprendidas[pistaOficial].Add(variacaoEncontrada);
                SalvarAprendizado();
            }
        }

        // Obtém todas as variações conhecidas para um carro (incluindo as aprendidas)
        public List<string> ObterVariacoesCarro(string carroOficial)
        {
            var variacoes = new List<string>();

            // Adiciona variações pré-definidas
            if (NomeVariations.CarroVariations.ContainsKey(carroOficial))
                variacoes.AddRange(NomeVariations.CarroVariations[carroOficial]);

            // Adiciona variações aprendidas
            if (_carrosAprendidos.ContainsKey(carroOficial))
                variacoes.AddRange(_carrosAprendidos[carroOficial]);

            return variacoes.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        // Obtém todas as variações conhecidas para uma pista (incluindo as aprendidas)
        public List<string> ObterVariacoesPista(string pistaOficial)
        {
            var variacoes = new List<string>();

            // Adiciona variações pré-definidas
            if (NomeVariations.PistaVariations.ContainsKey(pistaOficial))
                variacoes.AddRange(NomeVariations.PistaVariations[pistaOficial]);

            // Adiciona variações aprendidas
            if (_pistasAprendidas.ContainsKey(pistaOficial))
                variacoes.AddRange(_pistasAprendidas[pistaOficial]);

            return variacoes.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        // Tenta encontrar carro usando correspondência aprendida
        public string EncontrarCarroComAprendizado(string searchTerm, Dictionary<string, string> carrosMap)
        {
            // Primeiro tenta o método normal
            string resultado = NomeVariations.FindCarroMatch(searchTerm, carrosMap);
            if (!string.IsNullOrEmpty(resultado))
                return resultado;

            // Tenta com variações aprendidas
            string normalizedSearch = FuzzyMatcher.NormalizeText(searchTerm);

            foreach (var kvp in _carrosAprendidos)
            {
                foreach (var variacao in kvp.Value)
                {
                    if (FuzzyMatcher.NormalizeText(variacao) == normalizedSearch)
                        return kvp.Key;
                }
            }

            // Tenta fuzzy matching com variações aprendidas
            var todasVariacoes = new List<string>();
            foreach (var kvp in _carrosAprendidos)
            {
                todasVariacoes.AddRange(kvp.Value);
            }

            string melhorVariacao = FuzzyMatcher.FindBestMatch(searchTerm, todasVariacoes, 0.7);
            if (!string.IsNullOrEmpty(melhorVariacao))
            {
                // Encontra o carro oficial correspondente a esta variação
                foreach (var kvp in _carrosAprendidos)
                {
                    if (kvp.Value.Contains(melhorVariacao, StringComparer.OrdinalIgnoreCase))
                        return kvp.Key;
                }
            }

            return null;
        }

        // Tenta encontrar pista usando correspondência aprendida
        public string EncontrarPistaComAprendizado(string searchTerm, Dictionary<string, string> pistasMap)
        {
            // Primeiro tenta o método normal
            string resultado = NomeVariations.FindPistaMatch(searchTerm, pistasMap);
            if (!string.IsNullOrEmpty(resultado))
                return resultado;

            // Tenta com variações aprendidas
            string normalizedSearch = FuzzyMatcher.NormalizeText(searchTerm);

            foreach (var kvp in _pistasAprendidas)
            {
                foreach (var variacao in kvp.Value)
                {
                    if (FuzzyMatcher.NormalizeText(variacao) == normalizedSearch)
                        return kvp.Key;
                }
            }

            // Tenta fuzzy matching com variações aprendidas
            var todasVariacoes = new List<string>();
            foreach (var kvp in _pistasAprendidas)
            {
                todasVariacoes.AddRange(kvp.Value);
            }

            string melhorVariacao = FuzzyMatcher.FindBestMatch(searchTerm, todasVariacoes, 0.7);
            if (!string.IsNullOrEmpty(melhorVariacao))
            {
                // Encontra a pista oficial correspondente a esta variação
                foreach (var kvp in _pistasAprendidas)
                {
                    if (kvp.Value.Contains(melhorVariacao, StringComparer.OrdinalIgnoreCase))
                        return kvp.Key;
                }
            }

            return null;
        }

        // Limpa aprendizado (útil para reset)
        public void LimparAprendizado()
        {
            _carrosAprendidos.Clear();
            _pistasAprendidas.Clear();
            SalvarAprendizado();
        }

        // Exporta aprendizado para backup
        public string ExportarAprendizado()
        {
            try
            {
                var dados = new AprendizadoData
                {
                    Carros = _carrosAprendidos,
                    Pistas = _pistasAprendidas
                };

                return JsonSerializer.Serialize(dados, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex)
            {
                throw new Exception($"Erro ao exportar aprendizado: {ex.Message}");
            }
        }

        // Importa aprendizado de backup
        public void ImportarAprendizado(string json)
        {
            try
            {
                var dados = JsonSerializer.Deserialize<AprendizadoData>(json);
                if (dados != null)
                {
                    _carrosAprendidos = dados.Carros ?? new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
                    _pistasAprendidas = dados.Pistas ?? new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
                    SalvarAprendizado();
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Erro ao importar aprendizado: {ex.Message}");
            }
        }
    }

    public class AprendizadoData
    {
        public Dictionary<string, List<string>> Carros { get; set; }
        public Dictionary<string, List<string>> Pistas { get; set; }
    }
}