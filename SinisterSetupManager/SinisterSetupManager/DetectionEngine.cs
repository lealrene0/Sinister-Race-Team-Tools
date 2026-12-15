#nullable disable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace SinisterSetupManager
{
    /// <summary>
    /// Resultado de uma tentativa de identificacao (carro ou pista).
    /// </summary>
    public class DetectionResult
    {
        public string Oficial { get; set; } = "";
        public string AliasUsado { get; set; } = "";
        public int Score { get; set; }
        public string Origem { get; set; } = "";
        public bool Ambiguo { get; set; }
        public List<string> Candidatos { get; set; } = new List<string>();
        public List<int> TokensUsados { get; set; } = new List<int>();

        public bool Encontrou => !string.IsNullOrEmpty(Oficial) && !Ambiguo;
    }

    /// <summary>
    /// Motor de deteccao. Substitui o "Contains" solto que gerava nomes genericos
    /// (bmw, ferrari, circuit). Regras:
    ///   1. Token exato vence tudo (HYMO_bmwm4gt3_daytona -> token "bmwm4gt3").
    ///   2. N-grama de tokens colados vence em seguida ("bmw_m4_gt3" -> "bmwm4gt3").
    ///   3. Substring so vale para alias com 6+ caracteres.
    ///   4. Alias com menos de 4 caracteres SO casa como token exato (evita "GT" pegar "GT3").
    ///   5. Palavras genericas (circuit, speedway, park, ring, setup...) nunca viram resultado.
    ///   6. Empate entre oficiais diferentes = ambiguo, nao chuta.
    /// </summary>
    public class DetectionEngine
    {
        // O alias MAIS ESPECIFICO (mais longo) vence; o tipo de casamento so desempata.
        // Assim "nurburgring_combined" ganha de "nurburgring", e "bmwm4gt3" ganha de "m4".
        public const int PesoTokenExato = 3;
        public const int PesoNGrama = 2;
        public const int PesoSubstring = 1;

        private static int Pontuar(int tamanhoAlias, int peso) => tamanhoAlias * 10 + peso;

        // Palavras que aparecem em nome de arquivo/pasta mas nao identificam nada.
        // Nenhuma delas pode virar nome de pasta.
        public static readonly HashSet<string> PalavrasGenericas = new(StringComparer.OrdinalIgnoreCase)
        {
            "circuit","circuito","speedway","raceway","motorsport","motorsports","park","ring","ringen",
            "international","internacional","autodromo","autodrome","autodromio","course","racing","race",
            "track","grandprix","gp","gpcircuit","street","streetcircuit","oval","road","roadcourse",
            "setup","setups","baseline","base","default","hotlap","hotstint","stint","fast","quick",
            "qualy","quali","qualifying","qual","corrida","treino","practice","warmup","endurance","end",
            "gt","gt2","gt3","gt4","gte","gtp","gts","lmp","lmp1","lmdh","tcr","cup","class",
            "imsa","wec","elms","ilms","nascar","indycar","vrs","hymo","majorpace","paceracing","garage",
            "week","semana","season","temporada","round","rnd","fixed","open","new","old","final","test",
            "v1","v2","v3","v4","v5","rev","ver","version","copy","copia","file","arquivo",
            "sto","zip","rar","esports","esport","team","series","serie","pro","am","proam",
            "combined","full","short","long","north","south","east","west","alt","config","layout","24h","12h","6h",

            // Variantes de setup das lojas (VRS, HYMO, TCSP, GO)
            "safe","safer","wet","rwet","ewet","cwet","dry","damp","loose","tight","stable","trimmed",
            "aggressive","conservative","balanced","outlap","withoutlap","withoutoutlap","comoutlap",
            "sprint",          // "Sprint" quase sempre e formato de corrida, nao o carro sprint car
            "v1","v2b","b","a","c","d","e",
            "q1","q2","r1","r2","q3","r3","race1","race2",

            // Codigos de serie da HYMO (nao identificam carro nem pista)
            "ftsc","pcc","gtesprint","mchallenge","plm",
            "off","on","tc"
        };

        private readonly List<AliasEntry> _carros = new();
        private readonly List<AliasEntry> _pistas = new();

        private class AliasEntry
        {
            public string AliasNorm;
            public string AliasOriginal;
            public string Oficial;
            public List<string> Conflito;   // != null quando o alias serve a mais de um oficial
            public int Peso => AliasNorm.Length;
        }

        public DetectionEngine(Dictionary<string, string> carrosMap, Dictionary<string, string> pistasMap,
                               Dictionary<string, List<string>> carrosConflitantes = null,
                               Dictionary<string, List<string>> pistasConflitantes = null)
        {
            Recarregar(carrosMap, pistasMap, carrosConflitantes, pistasConflitantes);
        }

        public DetectionEngine(DetectionCatalog catalogo)
            : this(catalogo.CarrosMap, catalogo.PistasMap, catalogo.CarrosConflitantes, catalogo.PistasConflitantes)
        {
        }

        public void Recarregar(Dictionary<string, string> carrosMap, Dictionary<string, string> pistasMap,
                               Dictionary<string, List<string>> carrosConflitantes = null,
                               Dictionary<string, List<string>> pistasConflitantes = null)
        {
            _carros.Clear();
            _pistas.Clear();
            Construir(carrosMap, _carros, carrosConflitantes);
            Construir(pistasMap, _pistas, pistasConflitantes);
        }

        public void Recarregar(DetectionCatalog catalogo)
            => Recarregar(catalogo.CarrosMap, catalogo.PistasMap, catalogo.CarrosConflitantes, catalogo.PistasConflitantes);

        private static void Construir(Dictionary<string, string> mapa, List<AliasEntry> destino,
                                      Dictionary<string, List<string>> conflitantes)
        {
            if (mapa == null) return;

            var vistos = new HashSet<string>(StringComparer.Ordinal);

            void Registrar(string alias, string oficial)
            {
                if (string.IsNullOrWhiteSpace(alias) || string.IsNullOrWhiteSpace(oficial)) return;

                string norm = Normalizar(alias);
                if (norm.Length < 2) return;
                if (PalavrasGenericas.Contains(norm)) return;

                string chave = norm + "=>" + oficial;
                if (!vistos.Add(chave)) return;

                List<string> conflito = null;
                conflitantes?.TryGetValue(alias, out conflito);

                destino.Add(new AliasEntry
                {
                    AliasNorm = norm,
                    AliasOriginal = alias,
                    Oficial = oficial,
                    Conflito = conflito
                });
            }

            foreach (var kv in mapa)
            {
                Registrar(kv.Key, kv.Value);
                // O proprio nome oficial sempre e alias de si mesmo.
                Registrar(kv.Value, kv.Value);
                // Para pastas aninhadas (radical\sr8) o ultimo segmento tambem e alias.
                if (kv.Value.Contains('\\'))
                {
                    var partes = kv.Value.Split('\\', StringSplitOptions.RemoveEmptyEntries);
                    if (partes.Length > 0) Registrar(partes[partes.Length - 1], kv.Value);
                }
            }

            // Alias mais longo primeiro: "bmwm4gt3" tem de ser testado antes de "m4".
            destino.Sort((a, b) => b.Peso.CompareTo(a.Peso));
        }

        // =====================================================================
        // Normalizacao
        // =====================================================================
        public static string Normalizar(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return "";

            string decomposto = texto.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposto.Length);

            foreach (char c in decomposto)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                char lower = char.ToLowerInvariant(c);
                if ((lower >= 'a' && lower <= 'z') || (lower >= '0' && lower <= '9'))
                    sb.Append(lower);
            }

            return sb.ToString();
        }

        public static List<string> Tokenizar(string texto)
        {
            var tokens = new List<string>();
            if (string.IsNullOrEmpty(texto)) return tokens;

            // '=' e ':' importam para ler o cabecalho do .sto ("Track=watkinsglen")
            var separadores = new[] { '_', '-', ' ', '.', '(', ')', '[', ']', '{', '}', '+', ',', '&', '@', '#', '\'', '!', '~', '/', '\\',
                                      '=', ':', ';', '|', '"', '<', '>', '*', '?', '%', '$', '\t' };
            foreach (var bruto in texto.Split(separadores, StringSplitOptions.RemoveEmptyEntries))
            {
                string norm = Normalizar(bruto);
                if (norm.Length > 0) tokens.Add(norm);
            }

            return tokens;
        }

        // =====================================================================
        // Deteccao
        // =====================================================================
        public DetectionResult DetectarCarro(string texto, string origem = "arquivo", IEnumerable<int> tokensBloqueados = null)
            => Detectar(texto, _carros, origem, tokensBloqueados);

        public DetectionResult DetectarPista(string texto, string origem = "arquivo", IEnumerable<int> tokensBloqueados = null)
            => Detectar(texto, _pistas, origem, tokensBloqueados);

        private static DetectionResult Detectar(string texto, List<AliasEntry> indice, string origem, IEnumerable<int> tokensBloqueados)
        {
            var resultado = new DetectionResult { Origem = origem };
            if (string.IsNullOrWhiteSpace(texto) || indice.Count == 0) return resultado;

            var tokens = Tokenizar(texto);
            if (tokens.Count == 0) return resultado;

            var bloqueados = tokensBloqueados != null ? new HashSet<int>(tokensBloqueados) : new HashSet<int>();

            // Texto inteiro normalizado, sem os tokens ja consumidos por outra deteccao.
            string normFull = string.Concat(tokens.Where((t, i) => !bloqueados.Contains(i)));

            int melhorScore = 0;
            AliasEntry melhor = null;
            List<int> melhorTokens = new();
            var empatados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void Considerar(AliasEntry entrada, int score, List<int> tokensUsados)
            {
                if (score < melhorScore) return;

                if (score > melhorScore)
                {
                    melhorScore = score;
                    melhor = entrada;
                    melhorTokens = tokensUsados;
                    empatados.Clear();
                    empatados.Add(entrada.Oficial);
                    return;
                }

                // score igual: so e empate real se apontar para outro oficial
                if (!string.Equals(entrada.Oficial, melhor?.Oficial, StringComparison.OrdinalIgnoreCase))
                    empatados.Add(entrada.Oficial);
            }

            foreach (var entrada in indice)
            {
                string alias = entrada.AliasNorm;

                // --- 1) token exato ---
                for (int i = 0; i < tokens.Count; i++)
                {
                    if (bloqueados.Contains(i)) continue;
                    if (tokens[i].Equals(alias, StringComparison.Ordinal))
                    {
                        Considerar(entrada, Pontuar(alias.Length, PesoTokenExato), new List<int> { i });
                        break;
                    }
                }

                // Alias de 2 chars so vale como token exato. A partir de 3 vale n-grama,
                // porque a pontuacao do arquivo separa siglas: "CV.R" vira "cv"+"r".
                if (alias.Length < 3) continue;

                // --- 2) n-grama: tokens consecutivos colados ("bmw","m4","gt3" -> "bmwm4gt3") ---
                for (int i = 0; i < tokens.Count; i++)
                {
                    if (bloqueados.Contains(i)) continue;
                    var sb = new StringBuilder();
                    var usados = new List<int>();
                    for (int j = i; j < tokens.Count && j < i + 5; j++)
                    {
                        if (bloqueados.Contains(j)) break;
                        sb.Append(tokens[j]);
                        usados.Add(j);
                        if (sb.Length > alias.Length) break;
                        if (sb.Length == alias.Length && sb.ToString().Equals(alias, StringComparison.Ordinal))
                        {
                            Considerar(entrada, Pontuar(alias.Length, PesoNGrama), new List<int>(usados));
                            break;
                        }
                    }
                }

                // --- 3) substring no texto inteiro (so alias longo, evita falso positivo) ---
                if (alias.Length >= 6 && normFull.Contains(alias, StringComparison.Ordinal))
                {
                    Considerar(entrada, Pontuar(alias.Length, PesoSubstring), new List<int>());
                }
            }

            if (melhor == null) return resultado;

            resultado.Oficial = melhor.Oficial;
            resultado.AliasUsado = melhor.AliasOriginal;
            resultado.Score = melhorScore;
            resultado.TokensUsados = melhorTokens;
            if (melhor.Conflito != null)
                foreach (var c in melhor.Conflito) empatados.Add(c);

            resultado.Candidatos = empatados.ToList();
            resultado.Ambiguo = empatados.Count > 1;

            if (resultado.Ambiguo)
                resultado.Oficial = "";

            return resultado;
        }

        /// <summary>
        /// Deteccao dentro do CONTEUDO de um .sto. Bem mais rigida que a do nome:
        /// so aceita alias com 5+ caracteres casado como token exato ou n-grama.
        /// Substring e alias curto sao recusados, senao qualquer lixo binario casa.
        /// </summary>
        public DetectionResult DetectarPistaNoConteudo(string texto)
        {
            var r = Detectar(texto, _pistas, "conteudo", null);
            if (!r.Encontrou) return r;

            int peso = r.Score % 10;
            int tamanho = Normalizar(r.AliasUsado).Length;

            if (tamanho < 5 || peso < PesoNGrama)
            {
                r.Oficial = "";
                r.AliasUsado = "";
            }

            return r;
        }

        public DetectionResult DetectarCarroNoConteudo(string texto)
        {
            var r = Detectar(texto, _carros, "conteudo", null);
            if (!r.Encontrou) return r;

            int peso = r.Score % 10;
            int tamanho = Normalizar(r.AliasUsado).Length;

            if (tamanho < 5 || peso < PesoNGrama)
            {
                r.Oficial = "";
                r.AliasUsado = "";
            }

            return r;
        }

        // =====================================================================
        // Deteccao em caminho de pasta (fallback) - segmento por segmento,
        // do mais proximo do arquivo para o mais distante.
        // =====================================================================
        public DetectionResult DetectarCarroNoCaminho(string caminhoCompleto, string raiz)
            => DetectarNoCaminho(caminhoCompleto, raiz, _carros);

        public DetectionResult DetectarPistaNoCaminho(string caminhoCompleto, string raiz)
            => DetectarNoCaminho(caminhoCompleto, raiz, _pistas);

        private static DetectionResult DetectarNoCaminho(string caminhoCompleto, string raiz, List<AliasEntry> indice)
        {
            var vazio = new DetectionResult { Origem = "pasta" };
            if (string.IsNullOrWhiteSpace(caminhoCompleto)) return vazio;

            string relativo = caminhoCompleto;
            if (!string.IsNullOrWhiteSpace(raiz) && caminhoCompleto.StartsWith(raiz, StringComparison.OrdinalIgnoreCase))
                relativo = caminhoCompleto.Substring(raiz.Length);

            var segmentos = relativo
                .Replace('/', '\\')
                .Split('\\', StringSplitOptions.RemoveEmptyEntries)
                .ToList();

            // Ignora o proprio arquivo e varre de baixo para cima.
            if (segmentos.Count > 0) segmentos.RemoveAt(segmentos.Count - 1);
            segmentos.Reverse();

            foreach (var segmento in segmentos)
            {
                var r = Detectar(segmento, indice, "pasta", null);
                if (r.Encontrou) return r;
            }

            return vazio;
        }

        // =====================================================================
        // Termos do nome que nao foram reconhecidos (para o log / cadastro manual)
        // =====================================================================
        public List<string> TermosDesconhecidos(string texto, DetectionResult carro, DetectionResult pista)
        {
            var tokens = Tokenizar(texto);
            var usados = new HashSet<int>();
            if (carro?.TokensUsados != null) foreach (var i in carro.TokensUsados) usados.Add(i);
            if (pista?.TokensUsados != null) foreach (var i in pista.TokensUsados) usados.Add(i);

            var resultado = new List<string>();
            for (int i = 0; i < tokens.Count; i++)
            {
                if (usados.Contains(i)) continue;
                string t = tokens[i];
                if (t.Length < 3) continue;
                if (PalavrasGenericas.Contains(t)) continue;
                if (EhTokenDeSeason(t) || EhTokenDeTipo(t)) continue;
                if (t.All(char.IsDigit)) continue;
                if (EhTokenDeVariante(t)) continue;
                if (!resultado.Contains(t, StringComparer.OrdinalIgnoreCase)) resultado.Add(t);
            }

            return resultado;
        }

        public static bool EhTokenDeSeason(string token)
        {
            if (string.IsNullOrEmpty(token)) return false;
            string t = Normalizar(token);
            // 25s3, 26s1, s04w01, 2026s2, w01 e 26s2pg (codigo de serie da VRS no fim)
            if (System.Text.RegularExpressions.Regex.IsMatch(t, @"^\d{2,4}s[1-4][a-z]{0,3}$")) return true;
            if (System.Text.RegularExpressions.Regex.IsMatch(t, @"^s\d{1,2}w\d{1,2}$")) return true;
            if (System.Text.RegularExpressions.Regex.IsMatch(t, @"^w\d{1,2}$")) return true;
            if (System.Text.RegularExpressions.Regex.IsMatch(t, @"^s[1-4]$")) return true;
            return false;
        }

        /// <summary>
        /// Combustivel, duracao e numero de voltas: 110L, 30m, 1lap, v1, w1.
        /// Aparece no nome mas nao identifica nada.
        /// </summary>
        public static bool EhTokenDeVariante(string token)
        {
            if (string.IsNullOrEmpty(token)) return false;
            string t = Normalizar(token);

            return System.Text.RegularExpressions.Regex.IsMatch(t, @"^\d{1,3}l$")        // 110L combustivel
                || System.Text.RegularExpressions.Regex.IsMatch(t, @"^\d{1,3}m$")        // 30m duracao
                || System.Text.RegularExpressions.Regex.IsMatch(t, @"^\d{1,2}laps?$")    // 1lap / 2laps
                || System.Text.RegularExpressions.Regex.IsMatch(t, @"^v\d{1,2}[a-z]?$")  // v1, v2b
                || System.Text.RegularExpressions.Regex.IsMatch(t, @"^[qr]\d$");         // Q1, R2
        }

        public static bool EhTokenDeTipo(string token)
        {
            if (string.IsNullOrEmpty(token)) return false;
            string t = Normalizar(token);
            // ce / ee / w: sufixos da HYMO GTS (..._Zandvoort_CE, _EE, _W)
            return t is "r" or "q" or "cq" or "cr" or "eq" or "er" or "wq" or "wr"
                or "ce" or "ee" or "w"
                or "wcq" or "wcr" or "weq" or "wer" or "cend" or "eend" or "wend" or "send"
                or "cenr" or "eenr" or "ende" or "ends"
                or "1lap" or "2lap" or "1laps" or "2laps" or "race" or "qualy" or "quali"
                or "wet" or "rwet" or "ewet" or "cwet" or "qwet" or "wetr" or "wetq"
                or "wetsr" or "wetsq" or "weter" or "weteq" or "wetrs" or "wetend" or "endwet" or "wrend";
        }
    }
}
