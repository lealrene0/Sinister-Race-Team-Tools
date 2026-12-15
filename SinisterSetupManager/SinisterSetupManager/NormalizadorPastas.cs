#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace SinisterSetupManager
{
    /// <summary>
    /// Arruma as pastas que ja existem em Documentos\iRacing\setups.
    ///
    /// Com o tempo a arvore fica misturada: WGI e watkinsglen, VIR e virginia,
    /// SummitPoint e summit, Spa24h e spa - tudo apontando para a mesma pista, cada
    /// uma com um nome. Aqui cada pasta e resolvida pelo catalogo e levada ao nome
    /// oficial, juntando o conteudo quando ja existe uma pasta certa do lado.
    ///
    /// Regras de seguranca:
    ///   - Pasta que o catalogo nao reconhece NAO e tocada.
    ///   - Nada e apagado: so some a pasta de origem, e mesmo assim so se ficar vazia.
    ///   - Arquivo homonimo no destino nunca e sobrescrito - ganha sufixo.
    ///   - Analisar() nao altera nada. Quem mexe em disco e Executar().
    /// </summary>
    public class NormalizadorPastas
    {
        public enum TipoAcao
        {
            Nada,               // ja esta no nome oficial
            Renomear,           // WGI -> watkinsglen (destino nao existe)
            AjustarCaixa,       // Zandvoort -> zandvoort (mesma pasta no Windows)
            Mesclar,            // Spa24h -> spa (destino ja existe, junta o conteudo)
            NaoIdentificada     // catalogo nao reconhece: nao mexe
        }

        public class Acao
        {
            public string CaminhoAtual { get; set; } = "";
            public string NomeAtual { get; set; } = "";
            public string NomeOficial { get; set; } = "";
            public string Nivel { get; set; } = "";     // "carro" ou "pista"
            public TipoAcao Tipo { get; set; }
            public int Arquivos { get; set; }
            public string Observacao { get; set; } = "";
            public bool Selecionada { get; set; } = true;
        }

        public class Resultado
        {
            public int Renomeadas { get; set; }
            public int Mescladas { get; set; }
            public int ArquivosMovidos { get; set; }
            public int Erros { get; set; }
            public List<string> Log { get; set; } = new();
        }

        private readonly DetectionEngine _engine;
        private readonly DetectionCatalog _catalogo;

        public NormalizadorPastas(DetectionCatalog catalogo)
        {
            _catalogo = catalogo;
            _engine = new DetectionEngine(catalogo);
        }

        // =====================================================================
        // ANALISE (nao toca em disco)
        // =====================================================================
        public List<Acao> Analisar(string raizSetups)
        {
            var acoes = new List<Acao>();

            if (string.IsNullOrWhiteSpace(raizSetups) || !Directory.Exists(raizSetups))
                return acoes;

            foreach (var pastaCarro in Directory.GetDirectories(raizSetups))
            {
                string nomeCarro = Path.GetFileName(pastaCarro);
                if (nomeCarro.StartsWith("_")) continue;   // _NAO_IDENTIFICADOS e afins

                var detCarro = _engine.DetectarCarro(nomeCarro, "pasta");

                acoes.Add(MontarAcao(pastaCarro, nomeCarro, detCarro.Encontrou ? detCarro.Oficial : "", "carro", detCarro));

                // Subpastas: normalmente pistas, mas pode ser carro aninhado (radical\sr8)
                foreach (var subPasta in Directory.GetDirectories(pastaCarro))
                {
                    string nomeSub = Path.GetFileName(subPasta);
                    if (nomeSub.StartsWith("_")) continue;

                    // Carro aninhado? Entao nao e pista: desce mais um nivel.
                    string carroAninhado = (detCarro.Encontrou ? detCarro.Oficial : nomeCarro) + "\\" + nomeSub;
                    if (_catalogo.CarrosMap.ContainsKey(carroAninhado) ||
                        _catalogo.CarrosMap.Values.Contains(carroAninhado, StringComparer.OrdinalIgnoreCase))
                    {
                        foreach (var pastaPista in Directory.GetDirectories(subPasta))
                        {
                            string nomePista = Path.GetFileName(pastaPista);
                            var d = _engine.DetectarPista(nomePista, "pasta");
                            acoes.Add(MontarAcao(pastaPista, nomePista, d.Encontrou ? d.Oficial : "", "pista", d));
                        }
                        continue;
                    }

                    var detPista = _engine.DetectarPista(nomeSub, "pasta");
                    acoes.Add(MontarAcao(subPasta, nomeSub, detPista.Encontrou ? detPista.Oficial : "", "pista", detPista));
                }
            }

            return acoes;
        }

        private static Acao MontarAcao(string caminho, string nomeAtual, string oficial, string nivel, DetectionResult det)
        {
            var a = new Acao
            {
                CaminhoAtual = caminho,
                NomeAtual = nomeAtual,
                NomeOficial = oficial,
                Nivel = nivel
            };

            try { a.Arquivos = Directory.GetFiles(caminho, "*.sto", SearchOption.AllDirectories).Length; }
            catch { }

            if (string.IsNullOrEmpty(oficial))
            {
                a.Tipo = TipoAcao.NaoIdentificada;
                a.Selecionada = false;
                a.Observacao = det != null && det.Ambiguo
                    ? "ambigua: " + string.Join(" | ", det.Candidatos)
                    : "catalogo nao reconhece - nao sera tocada";
                return a;
            }

            // Nome oficial aninhado (radical\sr8) so vale no nivel do carro; aqui usamos
            // o ultimo segmento, que e o nome real da pasta.
            string alvo = oficial.Contains('\\') && nivel == "carro"
                ? oficial.Split('\\')[0]
                : oficial;

            a.NomeOficial = alvo;

            if (string.Equals(nomeAtual, alvo, StringComparison.Ordinal))
            {
                a.Tipo = TipoAcao.Nada;
                a.Selecionada = false;
                return a;
            }

            string destino = Path.Combine(Path.GetDirectoryName(caminho) ?? "", alvo);

            if (string.Equals(nomeAtual, alvo, StringComparison.OrdinalIgnoreCase))
            {
                // So a caixa difere. No Windows e a MESMA pasta.
                a.Tipo = TipoAcao.AjustarCaixa;
                a.Observacao = "so muda maiuscula/minuscula";
            }
            else if (Directory.Exists(destino))
            {
                a.Tipo = TipoAcao.Mesclar;
                a.Observacao = $"juntar com a pasta \"{alvo}\" que ja existe";
            }
            else
            {
                a.Tipo = TipoAcao.Renomear;
            }

            return a;
        }

        // =====================================================================
        // EXECUCAO
        // =====================================================================
        public Resultado Executar(List<Acao> acoes, bool simular = true)
        {
            var r = new Resultado();

            // Pistas primeiro: renomear a pasta do carro antes invalidaria os caminhos.
            foreach (var a in acoes.Where(x => x.Selecionada).OrderByDescending(x => x.Nivel == "pista"))
            {
                if (a.Tipo == TipoAcao.Nada || a.Tipo == TipoAcao.NaoIdentificada) continue;

                string pai = Path.GetDirectoryName(a.CaminhoAtual) ?? "";
                string destino = Path.Combine(pai, a.NomeOficial);
                string prefixo = simular ? "[simulacao] " : "";

                try
                {
                    if (!Directory.Exists(a.CaminhoAtual))
                    {
                        r.Log.Add($"{prefixo}IGNORADA (nao existe mais): {a.NomeAtual}");
                        continue;
                    }

                    switch (a.Tipo)
                    {
                        case TipoAcao.AjustarCaixa:
                            r.Log.Add($"{prefixo}CAIXA    {a.NomeAtual} -> {a.NomeOficial}");
                            if (!simular) AjustarCaixa(a.CaminhoAtual, destino);
                            r.Renomeadas++;
                            break;

                        case TipoAcao.Renomear:
                            r.Log.Add($"{prefixo}RENOMEIA {a.NomeAtual} -> {a.NomeOficial}  ({a.Arquivos} setups)");
                            if (!simular) Directory.Move(a.CaminhoAtual, destino);
                            r.Renomeadas++;
                            break;

                        case TipoAcao.Mesclar:
                            int movidos = Mesclar(a.CaminhoAtual, destino, simular);
                            r.Log.Add($"{prefixo}MESCLA   {a.NomeAtual} -> {a.NomeOficial}  ({movidos} arquivos)");
                            r.Mescladas++;
                            r.ArquivosMovidos += movidos;
                            break;
                    }
                }
                catch (Exception ex)
                {
                    r.Erros++;
                    r.Log.Add($"ERRO em {a.NomeAtual}: {ex.Message}");
                }
            }

            return r;
        }

        /// <summary>
        /// No Windows "Zandvoort" e "zandvoort" sao a mesma pasta, entao Directory.Move
        /// direto falha. Passa por um nome temporario.
        /// </summary>
        private static void AjustarCaixa(string atual, string destino)
        {
            string temporario = atual + "__sm_tmp_" + Guid.NewGuid().ToString("N").Substring(0, 6);
            Directory.Move(atual, temporario);

            try
            {
                Directory.Move(temporario, destino);
            }
            catch
            {
                // Volta ao estado original se a segunda etapa falhar
                if (Directory.Exists(temporario) && !Directory.Exists(atual))
                    Directory.Move(temporario, atual);
                throw;
            }
        }

        /// <summary>
        /// Move o conteudo de origem para destino. Nunca sobrescreve: homonimo ganha
        /// sufixo. A pasta de origem so e removida se ficar vazia.
        /// </summary>
        private static int Mesclar(string origem, string destino, bool simular)
        {
            int movidos = 0;

            var arquivos = Directory.GetFiles(origem, "*", SearchOption.AllDirectories);

            foreach (var arquivo in arquivos)
            {
                string relativo = arquivo.Substring(origem.Length).TrimStart('\\', '/');
                string alvo = Path.Combine(destino, relativo);

                if (!simular)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(alvo));

                    int n = 1;
                    string baseNome = Path.GetFileNameWithoutExtension(alvo);
                    string ext = Path.GetExtension(alvo);
                    string dir = Path.GetDirectoryName(alvo);

                    while (File.Exists(alvo))
                        alvo = Path.Combine(dir, $"{baseNome}__{n++}{ext}");

                    File.Move(arquivo, alvo);
                }

                movidos++;
            }

            if (!simular)
            {
                try
                {
                    // Remove subpastas vazias e depois a raiz, se estiver vazia
                    foreach (var dir in Directory.GetDirectories(origem, "*", SearchOption.AllDirectories)
                                                 .OrderByDescending(d => d.Length))
                        if (Directory.GetFileSystemEntries(dir).Length == 0) Directory.Delete(dir);

                    if (Directory.GetFileSystemEntries(origem).Length == 0) Directory.Delete(origem);
                }
                catch { }
            }

            return movidos;
        }

        // =====================================================================
        // LIMPEZA DE PASTAS VAZIAS
        // =====================================================================
        public class ResultadoLimpeza
        {
            public int Removidas { get; set; }
            public List<string> Pastas { get; set; } = new();
            public int Erros { get; set; }
        }

        /// <summary>
        /// Remove pastas que nao tem NENHUM arquivo abaixo delas, das mais profundas
        /// para as mais rasas (assim uma pasta que so continha pastas vazias tambem sai).
        /// A raiz nunca e removida. Nao apaga nada que contenha arquivo, de qualquer tipo.
        /// </summary>
        public static ResultadoLimpeza RemoverPastasVazias(string raiz, bool simular = true)
        {
            var r = new ResultadoLimpeza();

            if (string.IsNullOrWhiteSpace(raiz) || !Directory.Exists(raiz)) return r;

            List<string> todas;
            try
            {
                todas = Directory.GetDirectories(raiz, "*", SearchOption.AllDirectories)
                                 .OrderByDescending(d => d.Count(c => c == Path.DirectorySeparatorChar || c == '\\'))
                                 .ThenByDescending(d => d.Length)
                                 .ToList();
            }
            catch
            {
                return r;
            }

            foreach (var dir in todas)
            {
                try
                {
                    if (!Directory.Exists(dir)) continue;

                    // Tem qualquer arquivo abaixo? Entao fica.
                    if (Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories).Any()) continue;

                    r.Pastas.Add(dir.Substring(raiz.Length).TrimStart('\\', '/'));
                    if (!simular) Directory.Delete(dir, recursive: true);  // so subpastas vazias aqui
                    r.Removidas++;
                }
                catch
                {
                    r.Erros++;
                }
            }

            return r;
        }

        // =====================================================================
        // PREFIXOS DE ROTULO GRAVADOS POR ENGANO
        // =====================================================================
        /// <summary>
        /// Uma versao anterior usava o rotulo da grade ("[ZIP] nome.sto") para montar
        /// o caminho, e o prefixo acabou virando parte do nome real de alguns arquivos.
        /// Aqui eles voltam ao nome certo. Se ja existir um arquivo com o nome limpo,
        /// so renomeia quando o conteudo for diferente - senao seria sobrescrever.
        /// </summary>
        public static ResultadoLimpeza CorrigirPrefixosDeRotulo(string raiz, bool simular = true)
        {
            var r = new ResultadoLimpeza();
            if (string.IsNullOrWhiteSpace(raiz) || !Directory.Exists(raiz)) return r;

            foreach (var caminho in Directory.GetFiles(raiz, "*.sto", SearchOption.AllDirectories))
            {
                string nome = Path.GetFileName(caminho);
                if (!nome.StartsWith("[ZIP] ", StringComparison.OrdinalIgnoreCase)) continue;

                try
                {
                    string limpo = nome.Substring(6).Trim();
                    if (limpo.Length == 0) continue;

                    string destino = Path.Combine(Path.GetDirectoryName(caminho) ?? "", limpo);

                    if (File.Exists(destino))
                        destino = SetupOrganizador.CaminhoComHash(destino, caminho);

                    if (File.Exists(destino)) continue;   // ja existe identico: deixa como esta

                    r.Pastas.Add(nome + "  ->  " + Path.GetFileName(destino));
                    if (!simular) File.Move(caminho, destino);
                    r.Removidas++;
                }
                catch
                {
                    r.Erros++;
                }
            }

            return r;
        }

        // =====================================================================
        // DUPLICATAS EXATAS
        // =====================================================================
        public class ResultadoDuplicatas
        {
            public int Removidas { get; set; }
            public long BytesLiberados { get; set; }
            public List<string> Arquivos { get; set; } = new();
        }

        /// <summary>
        /// Acha .sto com conteudo byte a byte identico e mantem so um de cada.
        /// Serve para limpar os __1, __2, __7 que as reorganizacoes anteriores criaram.
        /// Mantem sempre o de nome mais curto (o "original", sem sufixo) e, em empate,
        /// o mais antigo. So apaga com conteudo comprovadamente igual - hash SHA256.
        /// </summary>
        public static ResultadoDuplicatas RemoverDuplicatasExatas(string raiz, bool simular = true)
        {
            var r = new ResultadoDuplicatas();
            if (string.IsNullOrWhiteSpace(raiz) || !Directory.Exists(raiz)) return r;

            var porHash = new Dictionary<string, List<FileInfo>>(StringComparer.Ordinal);

            foreach (var caminho in Directory.GetFiles(raiz, "*.sto", SearchOption.AllDirectories))
            {
                try
                {
                    var fi = new FileInfo(caminho);
                    using var sha = System.Security.Cryptography.SHA256.Create();
                    using var stream = fi.OpenRead();
                    string hash = fi.Length + ":" + Convert.ToHexString(sha.ComputeHash(stream));

                    if (!porHash.TryGetValue(hash, out var lista)) porHash[hash] = lista = new List<FileInfo>();
                    lista.Add(fi);
                }
                catch { }
            }

            foreach (var grupo in porHash.Values.Where(g => g.Count > 1))
            {
                var manter = grupo
                    .OrderBy(f => f.Name.Length)
                    .ThenBy(f => f.CreationTimeUtc)
                    .First();

                foreach (var fi in grupo.Where(f => f.FullName != manter.FullName))
                {
                    try
                    {
                        r.Arquivos.Add(fi.FullName.Substring(raiz.Length).TrimStart('\\', '/'));
                        r.BytesLiberados += fi.Length;
                        if (!simular) fi.Delete();
                        r.Removidas++;
                    }
                    catch { }
                }
            }

            return r;
        }

        // =====================================================================
        // DUPLICATAS - LISTAGEM PARA ESCOLHA MANUAL
        // =====================================================================
        public class ArquivoDuplicado
        {
            public string Caminho { get; set; } = "";
            public DateTime DataModificacao { get; set; }
            public long Tamanho { get; set; }
            /// <summary>Sugestao inicial: true = apagar. O usuario pode mudar.</summary>
            public bool Selecionado { get; set; }
        }

        public class GrupoDuplicata
        {
            public string Hash { get; set; } = "";
            public long Tamanho { get; set; }
            public List<ArquivoDuplicado> Arquivos { get; set; } = new();
        }

        /// <summary>
        /// Agrupa .sto de conteudo identico (SHA256) SEM apagar nada. Diferente de
        /// RemoverDuplicatasExatas, que decide sozinho: aqui so vem a sugestao
        /// (manter o de nome mais curto, depois o mais antigo) e o usuario escolhe
        /// na tela qual copia de cada grupo sai.
        /// </summary>
        public static List<GrupoDuplicata> AgruparDuplicatas(string raiz)
        {
            var grupos = new List<GrupoDuplicata>();
            if (string.IsNullOrWhiteSpace(raiz) || !Directory.Exists(raiz)) return grupos;

            var porHash = new Dictionary<string, List<FileInfo>>(StringComparer.Ordinal);

            foreach (var caminho in Directory.GetFiles(raiz, "*.sto", SearchOption.AllDirectories))
            {
                try
                {
                    var fi = new FileInfo(caminho);
                    using var sha = System.Security.Cryptography.SHA256.Create();
                    using var stream = fi.OpenRead();
                    string hash = fi.Length + ":" + Convert.ToHexString(sha.ComputeHash(stream));

                    if (!porHash.TryGetValue(hash, out var lista)) porHash[hash] = lista = new List<FileInfo>();
                    lista.Add(fi);
                }
                catch { }
            }

            foreach (var kv in porHash.Where(g => g.Value.Count > 1))
            {
                var manter = kv.Value.OrderBy(f => f.Name.Length).ThenBy(f => f.CreationTimeUtc).First();

                var grupo = new GrupoDuplicata { Hash = kv.Key, Tamanho = kv.Value[0].Length };
                foreach (var fi in kv.Value.OrderBy(f => f.FullName, StringComparer.OrdinalIgnoreCase))
                {
                    grupo.Arquivos.Add(new ArquivoDuplicado
                    {
                        Caminho = fi.FullName,
                        DataModificacao = fi.LastWriteTime,
                        Tamanho = fi.Length,
                        Selecionado = fi.FullName != manter.FullName
                    });
                }
                grupos.Add(grupo);
            }

            return grupos.OrderBy(g => g.Arquivos[0].Caminho, StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// <summary>Apaga os arquivos informados, um a um, sem parar no primeiro erro.</summary>
        public static (int apagados, long bytes, List<string> erros) ApagarArquivos(IEnumerable<string> caminhos)
        {
            int apagados = 0;
            long bytes = 0;
            var erros = new List<string>();

            foreach (var c in caminhos)
            {
                try
                {
                    var fi = new FileInfo(c);
                    if (!fi.Exists) continue;
                    long tamanho = fi.Length;
                    fi.Delete();
                    apagados++;
                    bytes += tamanho;
                }
                catch (Exception ex)
                {
                    erros.Add($"{Path.GetFileName(c)}: {ex.Message}");
                }
            }

            return (apagados, bytes, erros);
        }

        // =====================================================================
        // TRACK TITAN
        // carro\Track Titan\2026\Season 4\Week 3\Circuit Park Zandvoort - Grand Prix\*.sto
        //   -> carro\zandvoort\*.sto
        // =====================================================================
        public class AcaoTrackTitan
        {
            /// <summary>A pasta-folha, a que tem os .sto dentro.</summary>
            public string PastaOrigem { get; set; } = "";
            /// <summary>Segmento imediatamente antes de "Track Titan".</summary>
            public string CarroPasta { get; set; } = "";
            public string CarroOficial { get; set; } = "";
            /// <summary>Nome da pasta-folha, do jeito que o Track Titan escreve a pista.</summary>
            public string PistaTexto { get; set; } = "";
            public string PistaOficial { get; set; } = "";
            public string Ano { get; set; } = "";
            public string Season { get; set; } = "";
            public string Semana { get; set; } = "";
            public List<string> ArquivosSto { get; set; } = new();
            /// <summary>.blap e tudo que nao e .sto: nao vai para a estrutura final.</summary>
            public List<string> ArquivosIgnorados { get; set; } = new();
            /// <summary>
            /// .sto cujo NOME aponta outra pista que a da pasta (ex.: "..._Suzuka_sR.sto"
            /// dentro de "Mount Panorama Circuit"). Nao da para saber quem esta certo -
            /// ja houve os dois casos na lista real - entao fica onde esta.
            /// Chave = arquivo, valor = pista que o nome indica.
            /// </summary>
            public Dictionary<string, string> Conflitos { get; set; } = new();
            public bool Selecionada { get; set; }
            public bool Identificada => !string.IsNullOrEmpty(CarroOficial) && !string.IsNullOrEmpty(PistaOficial);

            public string SeasonSemana =>
                (Season + (string.IsNullOrEmpty(Semana) ? "" : " W" + Semana)).Trim();
        }

        private static readonly System.Text.RegularExpressions.Regex RxSeasonPasta =
            new(@"^season\s*0*(\d{1,2})$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        private static readonly System.Text.RegularExpressions.Regex RxWeekPasta =
            new(@"^(week|semana|w)\s*0*(\d{1,2})$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        private static readonly System.Text.RegularExpressions.Regex RxAnoPasta =
            new(@"^(19|20)\d{2}$");

        /// <summary>
        /// Acha as pastas no padrao do Track Titan. So descreve, nao mexe em disco.
        /// A pista vem do nome da pasta-folha ("Circuit Park Zandvoort - Grand Prix");
        /// se a pasta nao disser, tenta pelos nomes dos proprios .sto. O carro vem da
        /// pasta acima de "Track Titan". Pasta sem carro OU sem pista identificados
        /// aparece na lista mas desmarcada - nao e movida as cegas.
        /// </summary>
        public List<AcaoTrackTitan> DetectarTrackTitan(string raizSetups)
        {
            var acoes = new List<AcaoTrackTitan>();
            if (string.IsNullOrWhiteSpace(raizSetups) || !Directory.Exists(raizSetups)) return acoes;

            List<string> pastas;
            try { pastas = Directory.GetDirectories(raizSetups, "*", SearchOption.AllDirectories).ToList(); }
            catch { return acoes; }

            string raizNorm = raizSetups.TrimEnd('\\', '/');

            foreach (var pasta in pastas)
            {
                string relativo = pasta.Length > raizNorm.Length ? pasta.Substring(raizNorm.Length).TrimStart('\\', '/') : "";
                var seg = relativo.Split(new[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries);

                int idxTT = Array.FindIndex(seg, s => EhPastaTrackTitan(s));
                if (idxTT < 0) continue;

                string[] stos;
                try { stos = Directory.GetFiles(pasta, "*.sto", SearchOption.TopDirectoryOnly); }
                catch { continue; }
                if (stos.Length == 0) continue;

                var a = new AcaoTrackTitan
                {
                    PastaOrigem = pasta,
                    CarroPasta = idxTT > 0 ? seg[idxTT - 1] : "",
                    PistaTexto = seg.Length - 1 > idxTT ? seg[^1] : ""
                };

                for (int i = idxTT + 1; i < seg.Length; i++)
                {
                    var ms = RxSeasonPasta.Match(seg[i]);
                    if (ms.Success) { a.Season = "S" + ms.Groups[1].Value.PadLeft(2, '0'); continue; }

                    var mw = RxWeekPasta.Match(seg[i]);
                    if (mw.Success) { a.Semana = mw.Groups[2].Value.PadLeft(2, '0'); continue; }

                    if (RxAnoPasta.IsMatch(seg[i])) a.Ano = seg[i];
                }

                // Se a folha for a propria season/week (sem pasta de pista), nao ha pista no caminho
                if (RxSeasonPasta.IsMatch(a.PistaTexto) || RxWeekPasta.IsMatch(a.PistaTexto) || RxAnoPasta.IsMatch(a.PistaTexto))
                    a.PistaTexto = "";

                // CARRO: pasta acima de "Track Titan"; se nao resolver, pelos nomes dos .sto
                if (!string.IsNullOrEmpty(a.CarroPasta))
                {
                    if (_catalogo.CarrosMap.Values.Contains(a.CarroPasta, StringComparer.OrdinalIgnoreCase))
                        a.CarroOficial = _catalogo.CarrosMap.Values.First(v => string.Equals(v, a.CarroPasta, StringComparison.OrdinalIgnoreCase));
                    else
                    {
                        var dc = _engine.DetectarCarro(a.CarroPasta, "pasta");
                        if (dc.Encontrou) a.CarroOficial = dc.Oficial;
                    }
                }
                if (string.IsNullOrEmpty(a.CarroOficial))
                    a.CarroOficial = ConsensoPelosArquivos(stos, carro: true);

                // PISTA: nome da pasta-folha; se nao resolver, pelos nomes dos .sto
                if (!string.IsNullOrEmpty(a.PistaTexto))
                {
                    var dp = _engine.DetectarPista(a.PistaTexto, "pasta");
                    if (dp.Encontrou) a.PistaOficial = dp.Oficial;
                }
                if (string.IsNullOrEmpty(a.PistaOficial))
                    a.PistaOficial = ConsensoPelosArquivos(stos, carro: false);

                foreach (var sto in stos.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                {
                    string pistaNoNome = "";
                    if (!string.IsNullOrEmpty(a.PistaOficial))
                    {
                        string nome = Path.GetFileNameWithoutExtension(sto);
                        var dcNome = _engine.DetectarCarro(nome, "arquivo");
                        var dpNome = _engine.DetectarPista(nome, "arquivo", dcNome.Encontrou ? dcNome.TokensUsados : null);
                        if (dpNome.Encontrou && !string.Equals(dpNome.Oficial, a.PistaOficial, StringComparison.OrdinalIgnoreCase))
                            pistaNoNome = dpNome.Oficial;
                    }

                    if (pistaNoNome.Length > 0) a.Conflitos[sto] = pistaNoNome;
                    else a.ArquivosSto.Add(sto);
                }
                try
                {
                    a.ArquivosIgnorados.AddRange(Directory.GetFiles(pasta, "*", SearchOption.TopDirectoryOnly)
                        .Where(f => !f.EndsWith(".sto", StringComparison.OrdinalIgnoreCase)));
                }
                catch { }

                a.Selecionada = a.Identificada && a.ArquivosSto.Count > 0;
                acoes.Add(a);
            }

            return acoes.OrderBy(a => a.CarroOficial).ThenBy(a => a.PistaOficial).ThenBy(a => a.PastaOrigem).ToList();
        }

        public static bool EhPastaTrackTitan(string nomePasta)
        {
            string n = new string((nomePasta ?? "").Where(char.IsLetterOrDigit).ToArray());
            return string.Equals(n, "tracktitan", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Quando a pasta nao identifica, olha os nomes dos .sto: se TODOS os que
        /// resolvem apontam para o mesmo oficial, usa esse. Divergiu = vazio.
        /// </summary>
        private string ConsensoPelosArquivos(IEnumerable<string> stos, bool carro)
        {
            var achados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var s in stos)
            {
                string nome = Path.GetFileNameWithoutExtension(s);
                var d = carro ? _engine.DetectarCarro(nome, "arquivo") : _engine.DetectarPista(nome, "arquivo");
                if (d.Encontrou) achados.Add(d.Oficial);
            }
            return achados.Count == 1 ? achados.First() : "";
        }

        public class ResultadoTrackTitan
        {
            public int Copiados { get; set; }
            public int Movidos { get; set; }
            public int JaExistiam { get; set; }
            public int ComHash { get; set; }
            public int Pulados { get; set; }
            public int NaoStoDeixados { get; set; }
            public int ConflitosDeixados { get; set; }
            public int Erros { get; set; }
            public List<string> MensagensErro { get; set; } = new();
            public List<string> Log { get; set; } = new();

            public string Resumo()
            {
                var p = new List<string>();
                if (Copiados > 0) p.Add($"{Copiados} copiado(s)");
                if (Movidos > 0) p.Add($"{Movidos} movido(s)");
                if (JaExistiam > 0) p.Add($"{JaExistiam} já existia(m) idêntico(s)");
                if (ComHash > 0) p.Add($"{ComHash} com nome repetido (sufixo de conteúdo)");
                if (Pulados > 0) p.Add($"{Pulados} pulado(s) sem carro/pista");
                if (NaoStoDeixados > 0) p.Add($"{NaoStoDeixados} arquivo(s) não-.sto deixados (ex: .blap)");
                if (ConflitosDeixados > 0) p.Add($"{ConflitosDeixados} setup(s) deixados no lugar: o nome indica outra pista que a da pasta");
                if (Erros > 0) p.Add($"{Erros} erro(s)");
                return p.Count > 0 ? string.Join("\n", p) : "nada a fazer";
            }
        }

        /// <summary>
        /// Leva os .sto das pastas marcadas para destino\carro\pista\arquivo.sto,
        /// sem ano, season, week nem loja. Mesmas garantias do organizador:
        /// copia primeiro e so apaga a origem (quando mover) depois de conferir;
        /// nome repetido com conteudo diferente ganha sufixo de hash, nunca sobrescreve.
        /// </summary>
        public static ResultadoTrackTitan ExecutarTrackTitan(List<AcaoTrackTitan> acoes, string destinoBase, bool mover)
        {
            var r = new ResultadoTrackTitan();
            r.ConflitosDeixados = acoes.Sum(x => x.Conflitos.Count);

            foreach (var a in acoes.Where(x => x.Selecionada))
            {
                if (!a.Identificada)
                {
                    r.Pulados += a.ArquivosSto.Count;
                    continue;
                }

                r.NaoStoDeixados += a.ArquivosIgnorados.Count;

                string pastaDestino = Path.Combine(destinoBase,
                    a.CarroOficial.Replace('\\', Path.DirectorySeparatorChar),
                    a.PistaOficial.Replace('\\', Path.DirectorySeparatorChar));

                foreach (var origem in a.ArquivosSto)
                {
                    try
                    {
                        if (!File.Exists(origem)) continue;

                        Directory.CreateDirectory(pastaDestino);
                        string destino = Path.Combine(pastaDestino, Path.GetFileName(origem));

                        if (SetupOrganizador.MesmoArquivo(origem, destino)) { r.JaExistiam++; continue; }

                        if (File.Exists(destino))
                        {
                            if (SetupOrganizador.ArquivosIdenticos(origem, destino))
                            {
                                if (mover) File.Delete(origem);
                                r.JaExistiam++;
                                continue;
                            }

                            destino = SetupOrganizador.CaminhoComHash(destino, origem);
                            if (File.Exists(destino))
                            {
                                if (SetupOrganizador.ArquivosIdenticos(origem, destino))
                                {
                                    if (mover) File.Delete(origem);
                                    r.JaExistiam++;
                                    continue;
                                }
                                destino = SetupOrganizador.GerarCaminhoUnico(destino);
                            }
                            r.ComHash++;
                        }

                        File.Copy(origem, destino);
                        if (!File.Exists(destino))
                            throw new IOException("a cópia não apareceu no destino - origem preservada");

                        if (mover)
                        {
                            File.Delete(origem);
                            r.Movidos++;
                        }
                        else
                        {
                            r.Copiados++;
                        }

                        r.Log.Add($"{origem}  ->  {destino}");
                    }
                    catch (Exception ex)
                    {
                        r.Erros++;
                        r.MensagensErro.Add($"{Path.GetFileName(origem)}: {ex.Message}");
                    }
                }
            }

            return r;
        }

        // =====================================================================
        public static string GerarRelatorio(List<Acao> acoes, Resultado resultado, ResultadoLimpeza limpeza = null, ResultadoDuplicatas duplicatas = null)
        {
            var sb = new StringBuilder();
            sb.AppendLine("PADRONIZACAO DE PASTAS - " + DateTime.Now.ToString("dd/MM/yyyy HH:mm"));
            sb.AppendLine();

            foreach (var grupo in acoes.GroupBy(a => a.Tipo).OrderBy(g => g.Key.ToString()))
            {
                sb.AppendLine($"=== {grupo.Key} ({grupo.Count()}) ===");
                foreach (var a in grupo.OrderBy(a => a.NomeAtual))
                {
                    sb.Append($"  [{a.Nivel}] {a.NomeAtual}");
                    if (a.Tipo != TipoAcao.Nada && a.Tipo != TipoAcao.NaoIdentificada)
                        sb.Append($" -> {a.NomeOficial}");
                    if (a.Arquivos > 0) sb.Append($"  ({a.Arquivos} setups)");
                    if (!string.IsNullOrEmpty(a.Observacao)) sb.Append("  # " + a.Observacao);
                    sb.AppendLine();
                }
                sb.AppendLine();
            }

            if (duplicatas != null && duplicatas.Removidas > 0)
            {
                sb.AppendLine($"=== DUPLICATAS EXATAS REMOVIDAS ({duplicatas.Removidas}, {duplicatas.BytesLiberados / 1024} KB) ===");
                foreach (var d in duplicatas.Arquivos.Take(200)) sb.AppendLine("  " + d);
                if (duplicatas.Arquivos.Count > 200) sb.AppendLine($"  ... e mais {duplicatas.Arquivos.Count - 200}");
                sb.AppendLine();
            }

            if (limpeza != null && limpeza.Removidas > 0)
            {
                sb.AppendLine($"=== PASTAS VAZIAS REMOVIDAS ({limpeza.Removidas}) ===");
                foreach (var p in limpeza.Pastas) sb.AppendLine("  " + p);
                sb.AppendLine();
            }

            if (resultado != null)
            {
                sb.AppendLine("=== EXECUCAO ===");
                foreach (var linha in resultado.Log) sb.AppendLine("  " + linha);
                sb.AppendLine();
                sb.AppendLine($"Renomeadas: {resultado.Renomeadas}  Mescladas: {resultado.Mescladas}  " +
                              $"Arquivos movidos: {resultado.ArquivosMovidos}  Erros: {resultado.Erros}");
            }

            return sb.ToString();
        }
    }
}
