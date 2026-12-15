#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace SinisterSetupManager
{
    public class DetectionLogger
    {
        private readonly string _logPath;
        private List<DetectionLogEntry> _logEntries;

        public DetectionLogger()
        {
            _logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "detection_log.json");
            _logEntries = new List<DetectionLogEntry>();
        }

        /// <summary>Entradas do ultimo escaneamento (para o exportador).</summary>
        public IReadOnlyList<DetectionLogEntry> Entradas => _logEntries;

        public void AdicionarEntrada(DetectionLogEntry entrada)
        {
            _logEntries.Add(entrada);
        }

        public void AdicionarEntrada(string nomeArquivo, string caminhoCompleto, 
            string carroDetectado, string pistaDetectada, string tipoErro, string detalhes, string termosNaoIdentificados = "")
        {
            var entrada = new DetectionLogEntry
            {
                NomeArquivo = nomeArquivo,
                CaminhoCompleto = caminhoCompleto,
                CarroDetectado = carroDetectado,
                PistaDetectada = pistaDetectada,
                TipoErro = tipoErro,
                Detalhes = detalhes,
                TermosNaoIdentificados = termosNaoIdentificados,
                Timestamp = DateTime.Now
            };
            _logEntries.Add(entrada);
        }

        public void SalvarLog()
        {
            try
            {
                string json = JsonSerializer.Serialize(_logEntries, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_logPath, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erro ao salvar log: {ex.Message}");
            }
        }

        public void LimparLog()
        {
            _logEntries.Clear();
            SalvarLog();
        }

        public string GerarRelatorioTexto()
        {
            var relatorio = new System.Text.StringBuilder();
            relatorio.AppendLine("=== RELATÓRIO DE DETECÇÃO DE SETUPS ===");
            relatorio.AppendLine($"Data: {DateTime.Now:dd/MM/yyyy HH:mm:ss}");
            relatorio.AppendLine($"Total de arquivos analisados: {_logEntries.Count}");
            relatorio.AppendLine();

            // Contagens
            int semCarro = 0;
            int semPista = 0;
            int totalmenteNaoIdentificados = 0;
            int parcialmenteIdentificados = 0;
            int totalmenteIdentificados = 0;

            var carrosNaoEncontrados = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var pistasNaoEncontradas = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            foreach (var entrada in _logEntries)
            {
                switch (entrada.TipoErro)
                {
                    case "SEM_CARRO":
                        semCarro++;
                        totalmenteNaoIdentificados++;
                        break;
                    case "SEM_PISTA":
                        semPista++;
                        parcialmenteIdentificados++;
                        break;
                    case "SEM_CARRO_E_PISTA":
                        totalmenteNaoIdentificados++;
                        break;
                    case "CARRO_NAO_ENCONTRADO":
                        if (!carrosNaoEncontrados.ContainsKey(entrada.Detalhes))
                            carrosNaoEncontrados[entrada.Detalhes] = 0;
                        carrosNaoEncontrados[entrada.Detalhes]++;
                        semCarro++;
                        break;
                    case "PISTA_NAO_ENCONTRADA":
                        if (!pistasNaoEncontradas.ContainsKey(entrada.Detalhes))
                            pistasNaoEncontradas[entrada.Detalhes] = 0;
                        pistasNaoEncontradas[entrada.Detalhes]++;
                        semPista++;
                        break;
                    case "IDENTIFICADO_COMPLETO":
                        totalmenteIdentificados++;
                        break;
                }
            }

            relatorio.AppendLine("=== ESTATÍSTICAS ===");
            relatorio.AppendLine($"Totalmente identificados: {totalmenteIdentificados}");
            relatorio.AppendLine($"Parcialmente identificados (sem pista): {parcialmenteIdentificados}");
            relatorio.AppendLine($"Não identificados (sem carro): {semCarro}");
            relatorio.AppendLine($"Totalmente não identificados: {totalmenteNaoIdentificados}");
            relatorio.AppendLine();

            relatorio.AppendLine("=== CARROS NÃO ENCONTRADOS NO CATÁLOGO ===");
            foreach (var carro in carrosNaoEncontrados.OrderByDescending(x => x.Value))
            {
                relatorio.AppendLine($"- {carro.Key}: {carro.Value} ocorrências");
            }
            relatorio.AppendLine();

            relatorio.AppendLine("=== PISTAS NÃO ENCONTRADAS NO CATÁLOGO ===");
            foreach (var pista in pistasNaoEncontradas.OrderByDescending(x => x.Value))
            {
                relatorio.AppendLine($"- {pista.Key}: {pista.Value} ocorrências");
            }
            relatorio.AppendLine();

            relatorio.AppendLine("=== TERMOS NÃO IDENTIFICADOS (FREQUÊNCIA) ===");
            var todosTermos = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var entrada in _logEntries.Where(e => e.TipoErro != "IDENTIFICADO_COMPLETO"))
            {
                if (!string.IsNullOrEmpty(entrada.TermosNaoIdentificados))
                {
                    var termos = entrada.TermosNaoIdentificados.Split(new[] { ", " }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (var termo in termos)
                    {
                        if (!todosTermos.ContainsKey(termo))
                            todosTermos[termo] = 0;
                        todosTermos[termo]++;
                    }
                }
            }

            foreach (var termo in todosTermos.OrderByDescending(x => x.Value))
            {
                relatorio.AppendLine($"- {termo.Key}: {termo.Value} ocorrências");
            }
            relatorio.AppendLine();

            relatorio.AppendLine("=== ARQUIVOS COM PROBLEMAS DE DETECÇÃO ===");
            relatorio.AppendLine("(Mostrando primeiros 50 para não ficar muito longo)");
            relatorio.AppendLine();

            int contador = 0;
            foreach (var entrada in _logEntries.Where(e => e.TipoErro != "IDENTIFICADO_COMPLETO"))
            {
                if (contador >= 50) break;

                relatorio.AppendLine($"Arquivo: {entrada.NomeArquivo}");
                relatorio.AppendLine($"  Caminho: {entrada.CaminhoCompleto}");
                relatorio.AppendLine($"  Carro: {entrada.CarroDetectado ?? "NÃO DETECTADO"}");
                relatorio.AppendLine($"  Pista: {entrada.PistaDetectada ?? "NÃO DETECTADA"}");
                relatorio.AppendLine($"  Erro: {entrada.TipoErro}");
                relatorio.AppendLine($"  Detalhes: {entrada.Detalhes}");
                relatorio.AppendLine($"  Termos não identificados: {entrada.TermosNaoIdentificados ?? "Nenhum"}");
                relatorio.AppendLine();
                contador++;
            }

            if (_logEntries.Count(e => e.TipoErro != "IDENTIFICADO_COMPLETO") > 50)
            {
                relatorio.AppendLine($"... e mais {_logEntries.Count(e => e.TipoErro != "IDENTIFICADO_COMPLETO") - 50} arquivos");
            }

            return relatorio.ToString();
        }

        public void ExportarRelatorioCSV(string caminhoSaida)
        {
            try
            {
                using (var writer = new StreamWriter(caminhoSaida))
                {
                    writer.WriteLine("NomeArquivo,CaminhoCompleto,CarroDetectado,PistaDetectada,TipoErro,Detalhes,TermosNaoIdentificados,Timestamp");
                    foreach (var entrada in _logEntries)
                    {
                        writer.WriteLine($"\"{entrada.NomeArquivo}\",\"{entrada.CaminhoCompleto}\",\"{entrada.CarroDetectado}\",\"{entrada.PistaDetectada}\",\"{entrada.TipoErro}\",\"{entrada.Detalhes}\",\"{entrada.TermosNaoIdentificados}\",\"{entrada.Timestamp:yyyy-MM-dd HH:mm:ss}\"");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erro ao exportar CSV: {ex.Message}");
            }
        }
    }

    public class DetectionLogEntry
    {
        public string NomeArquivo { get; set; }
        public string CaminhoCompleto { get; set; }
        public string CarroDetectado { get; set; }
        public string PistaDetectada { get; set; }
        public string TipoErro { get; set; } // SEM_CARRO, SEM_PISTA, SEM_CARRO_E_PISTA, CARRO_NAO_ENCONTRADO, PISTA_NAO_ENCONTRADA, IDENTIFICADO_COMPLETO
        public string Detalhes { get; set; } // Informações adicionais como o termo não encontrado
        public string TermosNaoIdentificados { get; set; } // Lista de termos que não foram identificados
        public DateTime Timestamp { get; set; }
    }
}