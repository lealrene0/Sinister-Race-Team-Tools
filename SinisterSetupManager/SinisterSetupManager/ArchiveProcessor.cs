#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace SinisterSetupManager
{
    public class ArchiveProcessor
    {
        private readonly string _tempExtractPath;
        private readonly DetectionEngine _engine;

        public ArchiveProcessor(DetectionCatalog catalogo)
        {
            _tempExtractPath = Path.Combine(Path.GetTempPath(), "SinisterSetupManager_Extract");
            if (!Directory.Exists(_tempExtractPath))
                Directory.CreateDirectory(_tempExtractPath);

            LimparExtracoesAntigas();

            var cat = catalogo ?? new DetectionCatalog();
            _engine = new DetectionEngine(cat);
            cat.CatalogoAlterado += () => _engine.Recarregar(cat);
        }

        public List<ArchiveEntry> ProcessarArquivosZip(string pastaOrigem, bool apagarBlapRpy = true)
        {
            var resultados = new List<ArchiveEntry>();
            var arquivosZip = Directory.GetFiles(pastaOrigem, "*.zip", SearchOption.TopDirectoryOnly);

            foreach (var arquivoZip in arquivosZip)
            {
                try
                {
                    var entry = ProcessarArquivoZip(arquivoZip, apagarBlapRpy);
                    if (entry != null)
                        resultados.Add(entry);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Erro ao processar {Path.GetFileName(arquivoZip)}: {ex.Message}");
                }
            }

            return resultados;
        }

        public ArchiveEntry ProcessarArquivoZip(string caminhoZip, bool apagarBlapRpy = true)
        {
            var nomeArquivo = Path.GetFileNameWithoutExtension(caminhoZip);
            var infoExtracao = ExtrairInformacoesNome(nomeArquivo);

            // Criar pasta temporária única para este arquivo
            string pastaTemp = Path.Combine(_tempExtractPath, Guid.NewGuid().ToString());
            Directory.CreateDirectory(pastaTemp);

            try
            {
                // Extrair arquivo zip usando .NET nativo
                System.IO.Compression.ZipFile.ExtractToDirectory(caminhoZip, pastaTemp, overwriteFiles: true);

                // Procurar arquivos .sto dentro
                var arquivosSto = Directory.GetFiles(pastaTemp, "*.sto", SearchOption.AllDirectories);

                if (arquivosSto.Length == 0)
                {
                    return new ArchiveEntry
                    {
                        NomeArquivoOriginal = nomeArquivo,
                        CaminhoZip = caminhoZip,
                        CarroDetectado = infoExtracao.Carro,
                        PistaDetectada = infoExtracao.Pista,
                        ArquivosSto = new List<string>(),
                        Sucesso = false,
                        Erro = "Nenhum arquivo .sto encontrado"
                    };
                }

                // Apagar arquivos .blap e .rpy se solicitado
                if (apagarBlapRpy)
                {
                    ApagarArquivosBlapRpyRecursivo(pastaTemp);
                }

                return new ArchiveEntry
                {
                    NomeArquivoOriginal = nomeArquivo,
                    CaminhoZip = caminhoZip,
                    CarroDetectado = infoExtracao.Carro,
                    PistaDetectada = infoExtracao.Pista,
                    SerieDetectada = infoExtracao.Serie,
                    TipoSetup = infoExtracao.Tipo,
                    ArquivosSto = arquivosSto.ToList(),
                    PastaTemp = pastaTemp,
                    Sucesso = true
                };
            }
            catch (Exception ex)
            {
                return new ArchiveEntry
                {
                    NomeArquivoOriginal = nomeArquivo,
                    CaminhoZip = caminhoZip,
                    Sucesso = false,
                    Erro = ex.Message
                };
            }
        }

        /// <summary>
        /// Le o nome do .zip e devolve SOMENTE nomes oficiais iRacing.
        /// Antes esta funcao pegava o primeiro token com mais de 2 letras como carro
        /// ("BMW M4 GT3 ..." -> "BMW") e qualquer palavra com Circuit/Speedway/Park/Ring
        /// como pista ("Circuit de Spa..." -> "Circuit"). Era daqui que saiam as
        /// pastas bmw\\circuit e ferrari\\circuit.
        /// </summary>
        private InformacoesNome ExtrairInformacoesNome(string nomeArquivo)
        {
            var info = new InformacoesNome();
            if (string.IsNullOrWhiteSpace(nomeArquivo)) return info;

            var carro = _engine.DetectarCarro(nomeArquivo, "zip");
            var pista = _engine.DetectarPista(nomeArquivo, "zip", carro.Encontrou ? carro.TokensUsados : null);

            // Se for ambiguo ou desconhecido, fica VAZIO de proposito:
            // melhor mandar para o cadastro manual do que inventar nome de pasta.
            info.Carro = carro.Encontrou ? carro.Oficial.ToLowerInvariant() : "";
            info.Pista = pista.Encontrou ? pista.Oficial.ToLowerInvariant() : "";
            info.Serie = SetupScanner.DetectarSeason(nomeArquivo) ?? "";
            info.Tipo = SetupScanner.DetectarTipo(nomeArquivo) ?? "";

            return info;
        }

        private void ApagarArquivosBlapRpyRecursivo(string diretorio)
        {
            try
            {
                // Apagar arquivos .blap
                var arquivosBlap = Directory.GetFiles(diretorio, "*.blap", SearchOption.AllDirectories);
                foreach (var arquivo in arquivosBlap)
                {
                    try
                    {
                        File.Delete(arquivo);
                        Console.WriteLine($"Arquivo .blap apagado: {Path.GetFileName(arquivo)}");
                    }
                    catch { }
                }

                // Apagar arquivos .rpy
                var arquivosRpy = Directory.GetFiles(diretorio, "*.rpy", SearchOption.AllDirectories);
                foreach (var arquivo in arquivosRpy)
                {
                    try
                    {
                        File.Delete(arquivo);
                        Console.WriteLine($"Arquivo .rpy apagado: {Path.GetFileName(arquivo)}");
                    }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erro ao apagar arquivos .blap/.rpy: {ex.Message}");
            }
        }

        /// <summary>
        /// Cada .zip processado cria uma pasta GUID em Temp que nunca era apagada -
        /// elas se acumulavam indefinidamente. Aqui as de execucoes anteriores saem.
        /// </summary>
        private void LimparExtracoesAntigas(int horasDeVida = 6)
        {
            try
            {
                foreach (var dir in Directory.GetDirectories(_tempExtractPath))
                {
                    try
                    {
                        if (DateTime.Now - Directory.GetCreationTime(dir) > TimeSpan.FromHours(horasDeVida))
                            Directory.Delete(dir, true);
                    }
                    catch { }
                }
            }
            catch { }
        }

        public void LimparTemp()
        {
            try
            {
                if (Directory.Exists(_tempExtractPath))
                {
                    Directory.Delete(_tempExtractPath, true);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erro ao limpar temp: {ex.Message}");
            }
        }
    }

    public class ArchiveEntry
    {
        public string NomeArquivoOriginal { get; set; }
        public string CaminhoZip { get; set; }
        public string CarroDetectado { get; set; }
        public string PistaDetectada { get; set; }
        public string SerieDetectada { get; set; }
        public string TipoSetup { get; set; }
        public List<string> ArquivosSto { get; set; }
        public string PastaTemp { get; set; }
        public bool Sucesso { get; set; }
        public string Erro { get; set; }
    }

    public class InformacoesNome
    {
        public string Carro { get; set; }
        public string Pista { get; set; }
        public string Serie { get; set; }
        public string Tipo { get; set; }
    }
}