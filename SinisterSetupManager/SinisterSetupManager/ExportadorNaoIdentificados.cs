#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace SinisterSetupManager
{
    /// <summary>
    /// Junta tudo que o escaneamento NAO conseguiu identificar e joga numa pasta
    /// dentro de Downloads, pronta para ser compactada e enviada para analise.
    ///
    /// Gera:
    ///   LEIA_PRIMEIRO.txt          resumo do que aconteceu
    ///   PARA_CORRIGIR.txt          o arquivo principal: termo por termo, com lacuna para preencher
    ///   nao_identificados.csv      planilha com um arquivo por linha
    ///   catalogo_atual.txt         nomes oficiais que o catalogo ja conhece
    ///   amostra_conteudo_sto.txt   o que existe de texto dentro dos .sto
    ///   arquivos/                  copia dos .sto problematicos (opcional)
    /// </summary>
    public class ExportadorNaoIdentificados
    {
        public class Resultado
        {
            public bool Sucesso { get; set; }
            public string Erro { get; set; } = "";
            public string PastaGerada { get; set; } = "";
            public int TotalArquivos { get; set; }
            public int TotalProblemas { get; set; }
            public int TermosDistintos { get; set; }
            public int ArquivosCopiados { get; set; }
        }

        private static readonly string[] TiposComProblema =
        {
            "SEM_CARRO", "SEM_PISTA", "SEM_CARRO_E_PISTA", "AMBIGUO",
            "CARRO_NAO_ENCONTRADO", "PISTA_NAO_ENCONTRADA", "ERRO_ZIP", "ERRO_ZIP_EXCEPTION"
        };

        public static string PastaDownloads()
        {
            // .NET nao tem SpecialFolder.Downloads; monta a partir do perfil do usuario.
            string perfil = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string downloads = Path.Combine(perfil, "Downloads");

            if (Directory.Exists(downloads)) return downloads;

            // Fallback: Documentos, se Downloads tiver sido movido
            return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        }

        public Resultado Exportar(
            DetectionLogger logger,
            DetectionCatalog catalogo,
            string pastaOrigemEscaneada,
            bool copiarArquivos = true,
            int limiteCopia = 300)
        {
            var r = new Resultado();

            try
            {
                var entradas = logger?.Entradas?.ToList() ?? new List<DetectionLogEntry>();
                var problemas = entradas.Where(e => TiposComProblema.Contains(e.TipoErro)).ToList();

                r.TotalArquivos = entradas.Count;
                r.TotalProblemas = problemas.Count;

                string carimbo = DateTime.Now.ToString("yyyy-MM-dd_HHmm");
                string pasta = Path.Combine(PastaDownloads(), "SinisterSetupManager", "NAO_IDENTIFICADOS_" + carimbo);
                Directory.CreateDirectory(pasta);
                r.PastaGerada = pasta;

                // Termo -> contagem real + ate 5 exemplos
                var termos = new Dictionary<string, OcorrenciaTermo>(StringComparer.OrdinalIgnoreCase);
                foreach (var e in problemas)
                {
                    if (string.IsNullOrWhiteSpace(e.TermosNaoIdentificados)) continue;

                    foreach (var termo in e.TermosNaoIdentificados.Split(',', StringSplitOptions.RemoveEmptyEntries))
                    {
                        string t = termo.Trim();
                        if (t.Length == 0) continue;
                        if (!termos.TryGetValue(t, out var oc)) termos[t] = oc = new OcorrenciaTermo();
                        oc.Total++;
                        if (oc.Exemplos.Count < 5 && !oc.Exemplos.Contains(e.NomeArquivo))
                            oc.Exemplos.Add(e.NomeArquivo);
                    }
                }

                r.TermosDistintos = termos.Count;

                File.WriteAllText(Path.Combine(pasta, "LEIA_PRIMEIRO.txt"),
                    GerarLeiaPrimeiro(r, pastaOrigemEscaneada, problemas), new UTF8Encoding(true));

                File.WriteAllText(Path.Combine(pasta, "PARA_CORRIGIR.txt"),
                    GerarParaCorrigir(termos, problemas), new UTF8Encoding(true));

                File.WriteAllText(Path.Combine(pasta, "nao_identificados.csv"),
                    GerarCsv(problemas), new UTF8Encoding(true));

                File.WriteAllText(Path.Combine(pasta, "catalogo_atual.txt"),
                    GerarCatalogoAtual(catalogo), new UTF8Encoding(true));

                File.WriteAllText(Path.Combine(pasta, "relatorio_completo.txt"),
                    logger.GerarRelatorioTexto(), new UTF8Encoding(true));

                File.WriteAllText(Path.Combine(pasta, "amostra_conteudo_sto.txt"),
                    GerarAmostraConteudo(problemas), new UTF8Encoding(true));

                if (copiarArquivos)
                    r.ArquivosCopiados = CopiarArquivos(problemas, Path.Combine(pasta, "arquivos"), limiteCopia);

                r.Sucesso = true;
            }
            catch (Exception ex)
            {
                r.Erro = ex.Message;
            }

            return r;
        }

        // =====================================================================
        private static string GerarLeiaPrimeiro(Resultado r, string origem, List<DetectionLogEntry> problemas)
        {
            var sb = new StringBuilder();
            sb.AppendLine("SINISTER SETUP MANAGER - PACOTE DE NAO IDENTIFICADOS");
            sb.AppendLine("Gerado em: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"));
            sb.AppendLine("Pasta escaneada: " + (origem ?? "(nao informada)"));
            sb.AppendLine("Versao do catalogo: " + DetectionCatalog.CatalogoVersao);
            sb.AppendLine();
            sb.AppendLine("Arquivos analisados......: " + r.TotalArquivos);
            sb.AppendLine("Com problema de deteccao.: " + r.TotalProblemas);
            sb.AppendLine("Termos desconhecidos.....: " + r.TermosDistintos);
            sb.AppendLine();

            var porTipo = problemas.GroupBy(p => p.TipoErro).OrderByDescending(g => g.Count());
            sb.AppendLine("POR TIPO DE PROBLEMA:");
            foreach (var g in porTipo)
            {
                sb.AppendLine($"  {g.Key,-22} {g.Count(),4}   {ExplicarTipo(g.Key)}");
            }
            sb.AppendLine();
            sb.AppendLine("O QUE FAZER:");
            sb.AppendLine("  1. Compacte esta pasta inteira em .zip");
            sb.AppendLine("  2. Envie o .zip na conversa");
            sb.AppendLine("  3. O arquivo importante e o PARA_CORRIGIR.txt - ele lista cada termo");
            sb.AppendLine("     que o programa nao reconheceu, com exemplos de onde apareceu.");
            sb.AppendLine("  4. A resposta vem como linhas prontas para colar no DetectionCatalog.cs,");
            sb.AppendLine("     ou como cadastro manual pelo botao Corrigir Selecionados.");

            return sb.ToString();
        }

        private static string ExplicarTipo(string tipo) => tipo switch
        {
            "SEM_CARRO" => "achou a pista, nao achou o carro",
            "SEM_PISTA" => "achou o carro, nao achou a pista",
            "SEM_CARRO_E_PISTA" => "nao achou nenhum dos dois",
            "AMBIGUO" => "o termo serve para mais de um oficial - precisa de regra",
            "ERRO_ZIP" => "falha ao abrir o .zip",
            "ERRO_ZIP_EXCEPTION" => "excecao ao processar o .zip",
            _ => ""
        };

        private class OcorrenciaTermo
        {
            public int Total;
            public List<string> Exemplos = new();
        }

        private static string GerarParaCorrigir(Dictionary<string, OcorrenciaTermo> termos, List<DetectionLogEntry> problemas)
        {
            var sb = new StringBuilder();
            sb.AppendLine("=====================================================================");
            sb.AppendLine(" TERMOS QUE O CATALOGO NAO RECONHECEU");
            sb.AppendLine("=====================================================================");
            sb.AppendLine();
            sb.AppendLine("Se souber a resposta, preencha depois do '=' usando o NOME OFICIAL da");
            sb.AppendLine("pasta iRacing (veja catalogo_atual.txt). Se nao souber, deixe em branco.");
            sb.AppendLine();
            sb.AppendLine("Formato:   termo = CARRO:nomeoficial     ou    termo = PISTA:nomeoficial");
            sb.AppendLine("Exemplo:   hurac = CARRO:lamborghinievogt3");
            sb.AppendLine("Exemplo:   pocono = PISTA:pocono");
            sb.AppendLine();

            foreach (var kv in termos.OrderByDescending(x => x.Value.Total).ThenBy(x => x.Key))
            {
                sb.AppendLine("---------------------------------------------------------------------");
                sb.AppendLine($"{kv.Key} = ");
                sb.AppendLine($"   aparece em {kv.Value.Total} arquivo(s), por exemplo:");
                foreach (var exemplo in kv.Value.Exemplos) sb.AppendLine("      " + exemplo);
                sb.AppendLine();
            }

            var ambiguos = problemas.Where(p => p.TipoErro == "AMBIGUO").ToList();
            if (ambiguos.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("=====================================================================");
                sb.AppendLine(" CASOS AMBIGUOS (o termo serve para mais de um oficial)");
                sb.AppendLine("=====================================================================");
                sb.AppendLine();
                foreach (var a in ambiguos.Take(80))
                {
                    sb.AppendLine(a.NomeArquivo);
                    sb.AppendLine("   " + a.Detalhes);
                    sb.AppendLine("   escolha = ");
                    sb.AppendLine();
                }
            }

            // Arquivos que nao tem NENHUM termo desconhecido: o nome simplesmente nao
            // carrega a informacao (ex.: HYMO_ferrari296gt3_26S3_CEND.sto, sem pista).
            // Sem esta secao eles ficavam invisiveis no relatorio.
            var semTermo = problemas
                .Where(p => string.IsNullOrWhiteSpace(p.TermosNaoIdentificados)
                         && p.TipoErro != "SEM_CARRO_E_PISTA")
                .ToList();

            if (semTermo.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("=====================================================================");
                sb.AppendLine($" SEM INFORMACAO NO NOME ({semTermo.Count} arquivos)");
                sb.AppendLine("=====================================================================");
                sb.AppendLine(" O nome do arquivo nao tem termo de pista/carro nenhum. Nao da para");
                sb.AppendLine(" resolver por alias - so preenchendo na mao ou lendo dentro do .sto.");
                sb.AppendLine();

                foreach (var grupo in semTermo
                    .GroupBy(x => (x.CarroDetectado ?? "") + "|" + (x.PistaDetectada ?? ""))
                    .OrderByDescending(g => g.Count()))
                {
                    var primeiro = grupo.First();
                    sb.AppendLine($"[{grupo.Count()} arquivos]  carro={Vazio(primeiro.CarroDetectado)}  pista={Vazio(primeiro.PistaDetectada)}");
                    sb.AppendLine("   pasta: " + Path.GetDirectoryName(primeiro.CaminhoCompleto));
                    foreach (var f in grupo.Take(4)) sb.AppendLine("      " + f.NomeArquivo);
                    if (grupo.Count() > 4) sb.AppendLine($"      ... e mais {grupo.Count() - 4}");
                    sb.AppendLine("   carro = ");
                    sb.AppendLine("   pista = ");
                    sb.AppendLine();
                }
            }

            var semNada = problemas.Where(p => p.TipoErro == "SEM_CARRO_E_PISTA").ToList();
            if (semNada.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("=====================================================================");
                sb.AppendLine(" ARQUIVOS SEM NENHUMA PISTA DE IDENTIFICACAO");
                sb.AppendLine("=====================================================================");
                sb.AppendLine(" (nome do arquivo + pasta onde estava - o caminho costuma dar a dica)");
                sb.AppendLine();
                foreach (var s in semNada.Take(150))
                {
                    sb.AppendLine(s.NomeArquivo);
                    sb.AppendLine("   " + s.CaminhoCompleto);
                    sb.AppendLine("   carro = ");
                    sb.AppendLine("   pista = ");
                    sb.AppendLine();
                }
                if (semNada.Count > 150)
                    sb.AppendLine($"... e mais {semNada.Count - 150} arquivos (veja o CSV)");
            }

            return sb.ToString();

            static string Vazio(string v) => string.IsNullOrWhiteSpace(v) ? "(nao detectado)" : v;
        }

        /// <summary>
        /// Espia o texto legivel de dentro de alguns .sto problematicos.
        /// Serve para descobrir se o arquivo guarda o nome da pista - se guardar,
        /// da para resolver automaticamente os setups que nao tem pista no nome.
        /// Pega uma amostra de cada grupo diferente, nao 5 vezes o mesmo caso.
        /// </summary>
        private static string GerarAmostraConteudo(List<DetectionLogEntry> problemas, int amostras = 6, int caracteres = 900)
        {
            var sb = new StringBuilder();
            sb.AppendLine("AMOSTRA DO TEXTO LEGIVEL DENTRO DOS .STO NAO IDENTIFICADOS");
            sb.AppendLine("(primeiros " + caracteres + " caracteres imprimiveis de cada arquivo)");
            sb.AppendLine();
            sb.AppendLine("Serve para responder: o .sto guarda o nome da pista em algum lugar?");
            sb.AppendLine("Se guardar, o programa consegue identificar sozinho os setups cujo");
            sb.AppendLine("nome nao diz a pista. Nenhum dado pessoal vai aqui - e o cabecalho");
            sb.AppendLine("tecnico do setup.");
            sb.AppendLine();

            // Um exemplo por grupo (mesmo carro + mesmo tipo de erro)
            var escolhidos = problemas
                .Where(p => !string.IsNullOrWhiteSpace(p.CaminhoCompleto) && File.Exists(p.CaminhoCompleto))
                .GroupBy(p => (p.CarroDetectado ?? "") + "|" + p.TipoErro)
                .Select(g => g.First())
                .Take(amostras)
                .ToList();

            if (escolhidos.Count == 0)
            {
                sb.AppendLine("(nenhum arquivo disponivel para amostrar)");
                return sb.ToString();
            }

            foreach (var e in escolhidos)
            {
                sb.AppendLine("=====================================================================");
                sb.AppendLine(e.NomeArquivo);
                sb.AppendLine(e.CaminhoCompleto);
                try
                {
                    var info = new FileInfo(e.CaminhoCompleto);
                    sb.AppendLine($"tamanho: {info.Length} bytes");
                }
                catch { }
                sb.AppendLine("---------------------------------------------------------------------");

                string texto = LeitorSetupSto.ExtrairTexto(e.CaminhoCompleto);
                sb.AppendLine(texto.Length == 0
                    ? "(nenhum texto legivel encontrado)"
                    : texto.Substring(0, Math.Min(caracteres, texto.Length)));
                sb.AppendLine();
            }

            return sb.ToString();
        }

        private static string GerarCsv(List<DetectionLogEntry> problemas)
        {
            var sb = new StringBuilder();
            sb.AppendLine("NomeArquivo;CaminhoCompleto;CarroDetectado;PistaDetectada;TipoErro;Detalhes;TermosNaoIdentificados");

            foreach (var e in problemas)
            {
                sb.AppendLine(string.Join(";", new[]
                {
                    Campo(e.NomeArquivo),
                    Campo(e.CaminhoCompleto),
                    Campo(e.CarroDetectado),
                    Campo(e.PistaDetectada),
                    Campo(e.TipoErro),
                    Campo(e.Detalhes),
                    Campo(e.TermosNaoIdentificados)
                }));
            }

            return sb.ToString();

            static string Campo(string v) => "\"" + (v ?? "").Replace("\"", "'") + "\"";
        }

        private static string GerarCatalogoAtual(DetectionCatalog catalogo)
        {
            var sb = new StringBuilder();
            sb.AppendLine("NOMES OFICIAIS QUE O CATALOGO JA CONHECE");
            sb.AppendLine("(use exatamente um destes ao preencher o PARA_CORRIGIR.txt)");
            sb.AppendLine();

            if (catalogo == null) return sb.ToString();

            sb.AppendLine($"=== CARROS ({catalogo.CarrosOficiais.Count()}) ===");
            foreach (var c in catalogo.CarrosOficiais) sb.AppendLine("  " + c);
            sb.AppendLine();
            sb.AppendLine($"=== PISTAS ({catalogo.PistasOficiais.Count()}) ===");
            foreach (var p in catalogo.PistasOficiais) sb.AppendLine("  " + p);

            return sb.ToString();
        }

        private static int CopiarArquivos(List<DetectionLogEntry> problemas, string destino, int limite)
        {
            int copiados = 0;

            var caminhos = problemas
                .Select(p => p.CaminhoCompleto)
                .Where(c => !string.IsNullOrWhiteSpace(c) && File.Exists(c))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(limite)
                .ToList();

            if (caminhos.Count == 0) return 0;

            Directory.CreateDirectory(destino);

            foreach (var origem in caminhos)
            {
                try
                {
                    string nome = Path.GetFileName(origem);
                    string alvo = Path.Combine(destino, nome);

                    // Evita sobrescrever homonimos vindos de pastas diferentes
                    int n = 1;
                    while (File.Exists(alvo))
                    {
                        alvo = Path.Combine(destino,
                            Path.GetFileNameWithoutExtension(nome) + $"__{n++}" + Path.GetExtension(nome));
                    }

                    File.Copy(origem, alvo);
                    copiados++;
                }
                catch { }
            }

            return copiados;
        }
    }
}
