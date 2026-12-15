#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace SinisterSetupManager
{
    public class SetupScanner
    {
        public DetectionCatalog Catalog { get; private set; }
        public DetectionEngine Engine { get; private set; }

        private AprendizadoAutomatico _aprendizado;
        private AmbiguityResolver _ambiguityResolver;
        private DetectionLogger _logger;
        private ArchiveProcessor _archiveProcessor;

        public SetupScanner()
        {
            Catalog = new DetectionCatalog();
            Engine = new DetectionEngine(Catalog);

            // Cadastro manual / importacao da instalacao recarrega o motor na hora.
            Catalog.CatalogoAlterado += () => Engine.Recarregar(Catalog);

            _aprendizado = new AprendizadoAutomatico();
            _ambiguityResolver = new AmbiguityResolver();
            _logger = new DetectionLogger();
            _archiveProcessor = new ArchiveProcessor(Catalog);
        }

        public DetectionLogger Logger => _logger;

        /// <summary>
        /// Abrir o .sto e procurar a pista dentro dele. DESLIGADO por padrao.
        ///
        /// Testado com os arquivos reais da HYMO: o .sto e comprimido/cifrado de ponta
        /// a ponta, nao tem cabecalho legivel nenhum. As unicas sequencias de letras que
        /// aparecem sao ruido ("GYnJa", "nMlJe") - e ruido pode casar por acidente com
        /// nome de pista, o que daria uma deteccao errada e silenciosa.
        ///
        /// Fica aqui porque outras lojas podem exportar .sto com cabecalho em texto.
        /// So ligue se souber que os seus tem.
        /// </summary>
        public bool LerConteudoSto { get; set; } = false;

        public List<SetupItem> EscanearPasta(string caminhoRaiz)
        {
            var resultados = new List<SetupItem>();

            if (string.IsNullOrWhiteSpace(caminhoRaiz) || !Directory.Exists(caminhoRaiz))
                return resultados;

            foreach (var arquivo in Directory.GetFiles(caminhoRaiz, "*.sto", SearchOption.AllDirectories))
            {
                var item = ProcessarArquivoSto(arquivo, caminhoRaiz);
                if (item != null) resultados.Add(item);
            }

            foreach (var arquivoZip in Directory.GetFiles(caminhoRaiz, "*.zip", SearchOption.AllDirectories))
                resultados.AddRange(ProcessarArquivoZip(arquivoZip));

            var arquivosRar = Directory.GetFiles(caminhoRaiz, "*.rar", SearchOption.AllDirectories);
            if (arquivosRar.Length > 0)
                Console.WriteLine($"Encontrados {arquivosRar.Length} arquivos .rar. RAR nao e suportado nativamente - extraia com WinRAR/7-Zip antes.");

            return resultados;
        }

        /// <summary>
        /// Deteccao de UM arquivo .sto.
        /// Prioridade: NOME DO ARQUIVO > dica do .zip de origem > CAMINHO DA PASTA.
        /// </summary>
        public SetupItem ProcessarArquivoSto(string arquivo, string caminhoRaiz, ArchiveEntry dicaZip = null)
        {
            FileInfo fi = new FileInfo(arquivo);
            string nomeArquivo = fi.Name;
            string nomeLimpo = Path.GetFileNameWithoutExtension(nomeArquivo);

            string pastaRelativa = "";
            string subpastaRelativa = "";
            try
            {
                var dirInfo = fi.Directory;
                if (dirInfo != null)
                {
                    pastaRelativa = dirInfo.Name.ToLower();
                    if (dirInfo.Parent != null && !dirInfo.Parent.FullName.Equals(caminhoRaiz, StringComparison.OrdinalIgnoreCase))
                        subpastaRelativa = dirInfo.Parent.Name.ToLower();
                }
            }
            catch { }

            // 1. NOME DO ARQUIVO (prioridade maxima)
            var carroDet = Engine.DetectarCarro(nomeLimpo, "arquivo");
            var pistaDet = Engine.DetectarPista(nomeLimpo, "arquivo",
                carroDet.Encontrou ? carroDet.TokensUsados : null);

            // 2. DICA DO .ZIP (so preenche o que faltou)
            if (!carroDet.Encontrou && dicaZip != null && !string.IsNullOrEmpty(dicaZip.CarroDetectado))
                carroDet = new DetectionResult { Oficial = dicaZip.CarroDetectado, Origem = "zip", AliasUsado = dicaZip.NomeArquivoOriginal };

            if (!pistaDet.Encontrou && dicaZip != null && !string.IsNullOrEmpty(dicaZip.PistaDetectada))
                pistaDet = new DetectionResult { Oficial = dicaZip.PistaDetectada, Origem = "zip", AliasUsado = dicaZip.NomeArquivoOriginal };

            // 3. CAMINHO DA PASTA (ultimo recurso)
            if (!carroDet.Encontrou)
            {
                var porPasta = Engine.DetectarCarroNoCaminho(fi.FullName, caminhoRaiz);
                if (porPasta.Encontrou) carroDet = porPasta;
            }

            if (!pistaDet.Encontrou)
            {
                var porPasta = Engine.DetectarPistaNoCaminho(fi.FullName, caminhoRaiz);
                if (porPasta.Encontrou) pistaDet = porPasta;
            }

            // 4. CONTEUDO DO .STO (ultimo recurso - resolve setup solto na pasta do carro,
            //    sem nenhum token de pista no nome)
            if ((!carroDet.Encontrou || !pistaDet.Encontrou) && LerConteudoSto)
            {
                string conteudo = LeitorSetupSto.ExtrairTexto(fi.FullName);

                if (conteudo.Length > 0)
                {
                    if (!pistaDet.Encontrou)
                    {
                        var porConteudo = Engine.DetectarPistaNoConteudo(conteudo);
                        if (porConteudo.Encontrou) pistaDet = porConteudo;
                    }

                    if (!carroDet.Encontrou)
                    {
                        var porConteudo = Engine.DetectarCarroNoConteudo(conteudo);
                        if (porConteudo.Encontrou) carroDet = porConteudo;
                    }
                }
            }

            string carro = carroDet.Encontrou ? carroDet.Oficial.ToLowerInvariant() : "";
            string pista = pistaDet.Encontrou ? pistaDet.Oficial.ToLowerInvariant() : "";

            // 5. LOJA / SEASON / TIPO
            string loja = DetectarLoja(nomeLimpo, dicaZip);
            string season = DetectarSeason(nomeLimpo)
                            ?? (dicaZip != null ? DetectarSeason(dicaZip.NomeArquivoOriginal) : null)
                            ?? DetectarSeasonNoCaminho(fi.FullName, caminhoRaiz);

            // Nada de valor inventado: tipo e season so entram se vierem do nome/pasta.
            // Antes o tipo desconhecido virava "R" (CE, EE e W da HYMO viravam tres
            // "_R.sto" iguais) e a season ausente virava a season do CALENDARIO - com o
            // seletor de seasons, marcar a season atual para apagar levava junto todo
            // setup que simplesmente nao tinha season no nome.
            string setupType = DetectarTipo(nomeLimpo) ?? "";
            string seasonFinal = season ?? "";

            // Downloaders como o Track Titan guardam a semana como PASTA ("Week 3"),
            // nao no nome do arquivo. So procura se a season detectada ja nao
            // carrega a semana embutida (formato S04W01, onde season == semana==01).
            string semana = "";
            if (!Regex.IsMatch(seasonFinal, @"^S\d{2}W\d{2}$", RegexOptions.IgnoreCase))
                semana = DetectarSemanaNoCaminho(fi.FullName, caminhoRaiz);

            // 6. LOG
            var termos = Engine.TermosDesconhecidos(nomeLimpo, carroDet, pistaDet);
            string termosCsv = string.Join(", ", termos);
            string detalhe = termos.Count > 0 ? $"Termos nao reconhecidos: {termosCsv}" : "Deteccao bem-sucedida";

            if (carroDet.Ambiguo || pistaDet.Ambiguo)
            {
                var amb = new List<string>();
                if (carroDet.Ambiguo) amb.Add("carro: " + string.Join(" | ", carroDet.Candidatos));
                if (pistaDet.Ambiguo) amb.Add("pista: " + string.Join(" | ", pistaDet.Candidatos));
                _logger.AdicionarEntrada(nomeArquivo, fi.FullName, carro, pista, "AMBIGUO", string.Join(" ; ", amb), termosCsv);
            }
            else if (string.IsNullOrEmpty(carro) && string.IsNullOrEmpty(pista))
                _logger.AdicionarEntrada(nomeArquivo, fi.FullName, null, null, "SEM_CARRO_E_PISTA", detalhe, termosCsv);
            else if (string.IsNullOrEmpty(carro))
                _logger.AdicionarEntrada(nomeArquivo, fi.FullName, null, pista, "SEM_CARRO", detalhe, termosCsv);
            else if (string.IsNullOrEmpty(pista))
                _logger.AdicionarEntrada(nomeArquivo, fi.FullName, carro, null, "SEM_PISTA", detalhe, termosCsv);
            else
                _logger.AdicionarEntrada(nomeArquivo, fi.FullName, carro, pista, "IDENTIFICADO_COMPLETO",
                    $"carro via {carroDet.Origem} ({carroDet.AliasUsado}), pista via {pistaDet.Origem} ({pistaDet.AliasUsado})");

            // 7. SUGESTOES DE NOME E DESTINO (sempre nome oficial iRacing)
            string sugestaoNovoNome;

            if (string.IsNullOrEmpty(loja))
            {
                // SEM LOJA: o nome original e do proprio Rene e nao pode ser jogado fora.
                // Mantem inteiro e so acrescenta carro e pista no fim.
                //   meu_favorito_v3.sto  ->  meu_favorito_v3 Mustang Daytona.sto
                sugestaoNovoNome = MontarNomePreservandoOriginal(nomeLimpo, carro, pista);
            }
            else
            {
                var partesNovoNome = new List<string> { loja };
                if (!string.IsNullOrEmpty(carro)) partesNovoNome.Add(carro.Replace("\\", "_"));
                if (!string.IsNullOrEmpty(pista)) partesNovoNome.Add(pista.Replace("\\", "_"));
                partesNovoNome.Add(seasonFinal);

                // TUDO que sobrou do nome original, na ordem e na caixa originais:
                // tipo (sR, eQ, CE, W), variante (4Lap, end, prime, alt), serie (IMSA,
                // M24, N24)... Antes so entravam o tipo de uma lista fixa + 3 termos
                // "desconhecidos" com 3+ letras, e na lista real de 11.184 setups 4.808
                // arquivos diferentes caiam no MESMO nome novo (ex.: _LeMans_sR e
                // _LeMans_sQ_4Lap viravam os dois ..._lemans_25S3_M24.sto).
                partesNovoNome.AddRange(TokensRestantesDoNome(nomeLimpo, loja,
                    carroDet.Origem == "arquivo" ? carroDet.TokensUsados : null, carro,
                    pistaDet.Origem == "arquivo" ? pistaDet.TokensUsados : null, pista));

                sugestaoNovoNome = string.Join("_", partesNovoNome.Where(p => !string.IsNullOrEmpty(p))) + ".sto";
            }

            string destinoSugerido = "⚠️ Faltam Dados";
            if (!string.IsNullOrEmpty(carro) && !string.IsNullOrEmpty(pista))
                destinoSugerido = Path.Combine(carro, pista);

            return new SetupItem(arquivo)
            {
                Carro = carro,
                Pista = pista,
                Loja = loja,
                Season = seasonFinal,
                Semana = semana,
                SetupType = setupType,
                IsDuplicate = false,
                NovoNome = sugestaoNovoNome,
                DestinoFinal = destinoSugerido,
                Pasta = pastaRelativa,
                Subpasta = subpastaRelativa
            };
        }


        /// <summary>
        /// Setup sem loja: preserva o nome que o usuario deu e acrescenta carro e pista
        /// em forma legivel. Nao repete o que o nome ja diz - se o arquivo ja se chama
        /// "daytona_race", a pista nao entra de novo.
        /// </summary>
        public static string MontarNomePreservandoOriginal(string nomeOriginal, string carro, string pista)
        {
            string baseNome = (nomeOriginal ?? "").Trim();
            var jaTem = new HashSet<string>(DetectionEngine.Tokenizar(baseNome));

            var sufixos = new List<string>();

            string carroLegivel = SetupOrganizador.ObterAbreviacaoCarro(carro);
            if (!string.IsNullOrEmpty(carroLegivel) &&
                !jaTem.Contains(DetectionEngine.Normalizar(carroLegivel)) &&
                !jaTem.Contains(DetectionEngine.Normalizar(carro)))
                sufixos.Add(carroLegivel);

            string pistaLegivel = EmbelezarPista(pista);
            if (!string.IsNullOrEmpty(pistaLegivel) &&
                !jaTem.Contains(DetectionEngine.Normalizar(pista)))
                sufixos.Add(pistaLegivel);

            string nome = sufixos.Count > 0
                ? baseNome + " " + string.Join(" ", sufixos)
                : baseNome;

            return LimparNomeArquivo(nome) + ".sto";
        }

        /// <summary>daytona -> Daytona, nurburgring_combined -> Nurburgring Combined</summary>
        public static string EmbelezarPista(string pistaOficial)
        {
            if (string.IsNullOrWhiteSpace(pistaOficial)) return "";

            var palavras = pistaOficial
                .Replace('\\', ' ')
                .Replace('_', ' ')
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(p => char.ToUpperInvariant(p[0]) + (p.Length > 1 ? p.Substring(1) : ""));

            return string.Join(" ", palavras);
        }

        private static string LimparNomeArquivo(string nome)
        {
            foreach (var c in Path.GetInvalidFileNameChars())
                nome = nome.Replace(c, '-');

            while (nome.Contains("  ")) nome = nome.Replace("  ", " ");
            return nome.Trim();
        }

        // =====================================================================
        // Metadados
        // =====================================================================
        private static readonly string[] LojasConhecidas =
        {
            "HYMO", "VRS", "MAJORPACE", "PACERACING", "GARAGE61", "SIMRACINGSETUPS", "TRADINGPACES", "SETUPMARKET",
            "TCSP", "SRT", "COACHDAVE", "CDA"
        };

        private static string DetectarLoja(string texto, ArchiveEntry dicaZip)
        {
            foreach (var fonte in new[] { texto, dicaZip?.NomeArquivoOriginal })
            {
                if (string.IsNullOrEmpty(fonte)) continue;
                foreach (var token in DetectionEngine.Tokenizar(fonte))
                {
                    var hit = LojasConhecidas.FirstOrDefault(l => DetectionEngine.Normalizar(l) == token);
                    if (hit != null) return hit;
                }
            }

            // Sem loja no nome nao se inventa uma. O arquivo e renomeado so com
            // carro_pista_season_tipo, que e o que realmente identifica o setup.
            return "";
        }

        /// <summary>
        /// Procura pasta "Week N" / "Semana N" no caminho, do mais proximo do arquivo
        /// para o mais distante (mesma logica de prioridade usada no resto do app).
        /// Retorna "01".."99", ou vazio se nao encontrar.
        /// </summary>
        public static string DetectarSemanaNoCaminho(string caminhoCompleto, string raiz)
        {
            if (string.IsNullOrWhiteSpace(caminhoCompleto)) return "";

            string relativo = caminhoCompleto;
            if (!string.IsNullOrWhiteSpace(raiz) && caminhoCompleto.StartsWith(raiz, StringComparison.OrdinalIgnoreCase))
                relativo = caminhoCompleto.Substring(raiz.Length);

            var segmentos = relativo.Replace('/', '\\').Split('\\', StringSplitOptions.RemoveEmptyEntries).ToList();
            if (segmentos.Count > 0) segmentos.RemoveAt(segmentos.Count - 1); // tira o proprio arquivo
            segmentos.Reverse();

            foreach (var segmento in segmentos)
            {
                var m = Regex.Match(segmento, @"^(week|semana|w)\s*0*(\d{1,2})$", RegexOptions.IgnoreCase);
                if (m.Success) return int.Parse(m.Groups[2].Value).ToString("00");
            }

            return "";
        }

        /// <summary>
        /// Pedacos do nome original que nao sao loja, season, nem os tokens que viraram
        /// carro/pista oficiais. Mantem a caixa original ("sR", "4Lap") e a ordem.
        /// Indices batem com DetectionEngine.Tokenizar (mesmos separadores, mesmo
        /// descarte de pedaco vazio).
        /// </summary>
        public static List<string> TokensRestantesDoNome(string nome, string loja,
            IEnumerable<int> usadosCarro, string carroOficial,
            IEnumerable<int> usadosPista, string pistaOficial)
        {
            // Token que virou carro/pista so sai do nome se for so outra grafia do
            // oficial ("LeMans" -> lemans, "720S" -> mclaren720sgt3). Se carrega mais
            // informacao que o oficial ("N24", "ROAR", "Nords"), fica: HYMO_N24_PCUP e
            // HYMO_PCUP_Nords sao setups diferentes do mesmo carro na mesma pista.
            string carroNorm = DetectionEngine.Normalizar(carroOficial ?? "");
            string pistaNorm = DetectionEngine.Normalizar(pistaOficial ?? "");
            var usadosCarroSet = new HashSet<int>(usadosCarro ?? Enumerable.Empty<int>());
            var usadosPistaSet = new HashSet<int>(usadosPista ?? Enumerable.Empty<int>());

            var separadores = new[] { '_', '-', ' ', '.', '(', ')', '[', ']', '{', '}', '+', ',', '&', '@', '#', '\'', '!', '~', '/', '\\',
                                      '=', ':', ';', '|', '"', '<', '>', '*', '?', '%', '$', '\t' };
            string lojaNorm = DetectionEngine.Normalizar(loja ?? "");

            var resto = new List<string>();
            var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int idx = -1;

            foreach (var bruto in (nome ?? "").Split(separadores, StringSplitOptions.RemoveEmptyEntries))
            {
                string norm = DetectionEngine.Normalizar(bruto);
                if (norm.Length == 0) continue;
                idx++;

                if (usadosCarroSet.Contains(idx) && carroNorm.Contains(norm)) continue;
                if (usadosPistaSet.Contains(idx) && pistaNorm.Contains(norm)) continue;
                if (lojaNorm.Length > 0 && norm == lojaNorm) continue;
                if (DetectionEngine.EhTokenDeSeason(norm)) continue;
                if (!vistos.Add(norm)) continue;

                // so caracteres validos de nome de arquivo
                string limpo = new string(bruto.Where(c => char.IsLetterOrDigit(c)).ToArray());
                if (limpo.Length > 0) resto.Add(limpo);
            }

            return resto;
        }

        /// <summary>
        /// Season guardada em pastas, como o Track Titan faz: ...\2026\Season 4\Week 3\...
        /// Devolve no mesmo formato do nome HYMO ("26S4"). Sem pasta "Season N", vazio.
        /// Sem pasta de ano, usa so "S4".
        /// </summary>
        public static string DetectarSeasonNoCaminho(string caminhoCompleto, string raiz)
        {
            if (string.IsNullOrWhiteSpace(caminhoCompleto)) return null;

            string relativo = caminhoCompleto;
            if (!string.IsNullOrWhiteSpace(raiz) && caminhoCompleto.StartsWith(raiz, StringComparison.OrdinalIgnoreCase))
                relativo = caminhoCompleto.Substring(raiz.Length);

            var segmentos = relativo.Replace('/', '\\').Split('\\', StringSplitOptions.RemoveEmptyEntries).ToList();
            if (segmentos.Count > 0) segmentos.RemoveAt(segmentos.Count - 1);

            for (int i = segmentos.Count - 1; i >= 0; i--)
            {
                var m = Regex.Match(segmentos[i], @"^season\s*0*([1-4])$", RegexOptions.IgnoreCase);
                if (!m.Success) continue;

                string ano = "";
                for (int j = i - 1; j >= 0; j--)
                {
                    var a = Regex.Match(segmentos[j], @"^(?:19|20)(\d{2})$");
                    if (a.Success) { ano = a.Groups[1].Value; break; }
                }
                return $"{ano}S{m.Groups[1].Value}";
            }

            return null;
        }

        public static string DetectarSeason(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return null;

            foreach (var token in DetectionEngine.Tokenizar(texto))
            {
                // S04W01
                var m = Regex.Match(token, @"^s(\d{1,2})w(\d{1,2})$");
                if (m.Success) return $"S{int.Parse(m.Groups[1].Value):00}W{int.Parse(m.Groups[2].Value):00}";

                // 26s3 / 2026s3 / 25s4 e tambem 26s2pg, 26s2ms (codigo de serie da VRS no fim)
                m = Regex.Match(token, @"^(\d{2,4})s([1-4])([a-z]{1,3})?$");
                if (m.Success)
                {
                    string ano = m.Groups[1].Value;
                    if (ano.Length == 4) ano = ano.Substring(2);
                    return $"{ano}S{m.Groups[2].Value}";
                }
            }

            return null;
        }

        public static string DetectarTipo(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return null;

            // Mesma lista do DetectionEngine.EhTokenDeTipo - duas listas separadas ja
            // divergiram antes (o regex de season) e aqui tinham divergido de novo.
            foreach (var token in DetectionEngine.Tokenizar(texto).AsEnumerable().Reverse())
                if (DetectionEngine.EhTokenDeTipo(token)) return token.ToUpperInvariant();

            return null;
        }

        // =====================================================================
        // ZIP
        // =====================================================================
        private List<SetupItem> ProcessarArquivoZip(string caminhoZip)
        {
            var itens = new List<SetupItem>();

            try
            {
                var archiveEntry = _archiveProcessor.ProcessarArquivoZip(caminhoZip, apagarBlapRpy: true);

                if (!archiveEntry.Sucesso)
                {
                    _logger.AdicionarEntrada(Path.GetFileName(caminhoZip), caminhoZip, null, null, "ERRO_ZIP", archiveEntry.Erro);
                    return itens;
                }

                foreach (var arquivoSto in archiveEntry.ArquivosSto)
                {
                    // A dica do zip entra como FALLBACK, nunca por cima do nome do arquivo.
                    var item = ProcessarArquivoSto(arquivoSto, archiveEntry.PastaTemp, archiveEntry);
                    item.NomeArquivo = $"[ZIP] {Path.GetFileName(arquivoSto)}";
                    itens.Add(item);
                }
            }
            catch (Exception ex)
            {
                _logger.AdicionarEntrada(Path.GetFileName(caminhoZip), caminhoZip, null, null, "ERRO_ZIP_EXCEPTION", ex.Message);
            }

            return itens;
        }
    }
}
