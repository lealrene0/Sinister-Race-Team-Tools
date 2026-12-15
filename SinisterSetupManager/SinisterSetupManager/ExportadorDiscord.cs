#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace SinisterSetupManager
{
    /// <summary>
    /// Monta o pacote para mandar no Discord a partir dos setups das seasons/semanas
    /// marcadas: um .zip ja na estrutura carro\pista\arquivo.sto (quem recebe extrai
    /// direto em Documentos\iRacing\setups) e um texto pronto para colar na mensagem.
    /// So le os originais - nunca move nem apaga nada.
    /// </summary>
    public static class ExportadorDiscord
    {
        /// <summary>Limite de mensagem do Discord.</summary>
        public const int LimiteMensagem = 2000;
        /// <summary>Limite de anexo da conta gratuita do Discord.</summary>
        public const long LimiteAnexoBytes = 10L * 1024 * 1024;

        public class Resultado
        {
            public string CaminhoZip { get; set; } = "";
            public string CaminhoTexto { get; set; } = "";
            public string TextoMensagem { get; set; } = "";
            public int Arquivos { get; set; }
            public int Carros { get; set; }
            public int Pistas { get; set; }
            public int DuplicadosIgnorados { get; set; }
            public int SemCarroOuPista { get; set; }
            public long TamanhoZip { get; set; }
            public List<string> Erros { get; set; } = new();
            public bool PassaDoLimiteDoDiscord => TamanhoZip > LimiteAnexoBytes;
        }

        public static Resultado Exportar(IEnumerable<SetupItem> itens, IEnumerable<string> seasonsMarcadas, string pastaSaida)
        {
            var r = new Resultado();
            var lista = (itens ?? Enumerable.Empty<SetupItem>()).ToList();
            var prontos = lista.Where(i => !string.IsNullOrEmpty(i.Carro) && !string.IsNullOrEmpty(i.Pista)
                                        && File.Exists(i.CaminhoOriginal)).ToList();
            r.SemCarroOuPista = lista.Count - prontos.Count;

            if (prontos.Count == 0) return r;

            string rotulo = string.Join(" + ", (seasonsMarcadas ?? Enumerable.Empty<string>()).Where(s => !string.IsNullOrWhiteSpace(s)));
            if (rotulo.Length == 0) rotulo = "setups";

            Directory.CreateDirectory(pastaSaida);
            string baseNome = "Setups_" + NomeSeguro(rotulo) + "_" + DateTime.Now.ToString("yyyy-MM-dd");

            string temp = Path.Combine(Path.GetTempPath(), "SinisterSetupManager_Discord_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);

            // carro -> pista -> quantidade (para o texto)
            var arvore = new SortedDictionary<string, SortedDictionary<string, int>>(StringComparer.OrdinalIgnoreCase);

            try
            {
                foreach (var item in prontos)
                {
                    try
                    {
                        string pasta = Path.Combine(temp,
                            item.Carro.Replace('\\', Path.DirectorySeparatorChar),
                            item.Pista.Replace('\\', Path.DirectorySeparatorChar));
                        Directory.CreateDirectory(pasta);

                        string nome = !string.IsNullOrEmpty(item.NovoNome) ? item.NovoNome : Path.GetFileName(item.CaminhoOriginal);
                        string destino = Path.Combine(pasta, nome);

                        if (File.Exists(destino))
                        {
                            if (SetupOrganizador.ArquivosIdenticos(item.CaminhoOriginal, destino)) { r.DuplicadosIgnorados++; continue; }
                            destino = SetupOrganizador.CaminhoComHash(destino, item.CaminhoOriginal);
                            if (File.Exists(destino)) { r.DuplicadosIgnorados++; continue; }
                        }

                        File.Copy(item.CaminhoOriginal, destino);
                        r.Arquivos++;

                        if (!arvore.TryGetValue(item.Carro, out var pistas))
                            arvore[item.Carro] = pistas = new SortedDictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                        pistas[item.Pista] = pistas.TryGetValue(item.Pista, out int n) ? n + 1 : 1;
                    }
                    catch (Exception ex)
                    {
                        r.Erros.Add($"{Path.GetFileName(item.CaminhoOriginal)}: {ex.Message}");
                    }
                }

                if (r.Arquivos == 0) return r;

                r.Carros = arvore.Count;
                r.Pistas = arvore.Values.SelectMany(p => p.Keys).Distinct(StringComparer.OrdinalIgnoreCase).Count();
                r.TextoMensagem = MontarMensagem(rotulo, arvore, r.Arquivos);

                // O texto vai junto dentro do zip tambem, para quem receber
                File.WriteAllText(Path.Combine(temp, "LEIA-ME.txt"), MontarLeiaMe(rotulo, arvore, r.Arquivos), new UTF8Encoding(true));

                r.CaminhoZip = CaminhoLivre(Path.Combine(pastaSaida, baseNome + ".zip"));
                ZipFile.CreateFromDirectory(temp, r.CaminhoZip, CompressionLevel.Optimal, false);
                r.TamanhoZip = new FileInfo(r.CaminhoZip).Length;

                r.CaminhoTexto = Path.ChangeExtension(r.CaminhoZip, null) + "_mensagem_discord.txt";
                File.WriteAllText(r.CaminhoTexto, r.TextoMensagem, new UTF8Encoding(true));
            }
            finally
            {
                try { Directory.Delete(temp, true); } catch { }
            }

            return r;
        }

        /// <summary>Texto para colar no Discord. Sempre cabe em 2000 caracteres.</summary>
        public static string MontarMensagem(string rotulo, SortedDictionary<string, SortedDictionary<string, int>> arvore, int total)
        {
            var cabecalho = new StringBuilder();
            cabecalho.AppendLine($"🏁 **Setups {rotulo}** — {total} setup(s), {arvore.Count} carro(s)");
            cabecalho.AppendLine("📂 Extraia o .zip em `Documentos\\iRacing\\setups` (já vem em carro\\pista)");
            cabecalho.AppendLine();

            const string rodapeCorte = "… lista completa no LEIA-ME.txt dentro do zip";
            var corpo = new StringBuilder();
            int carrosOmitidos = 0;

            foreach (var (carro, pistas) in arvore)
            {
                var bloco = new StringBuilder();
                string abrev = SetupOrganizador.ObterAbreviacaoCarro(carro);
                bloco.Append($"🚗 **{carro}**");
                if (!string.IsNullOrEmpty(abrev) && !string.Equals(abrev, carro, StringComparison.OrdinalIgnoreCase))
                    bloco.Append($" ({abrev})");
                bloco.AppendLine();
                foreach (var (pista, qtd) in pistas)
                    bloco.AppendLine($"  • {SetupScanner.EmbelezarPista(pista)} `{pista}` — {qtd}");

                if (cabecalho.Length + corpo.Length + bloco.Length + rodapeCorte.Length + 20 > LimiteMensagem)
                {
                    carrosOmitidos++;
                    continue;
                }
                corpo.Append(bloco);
            }

            string texto = cabecalho.ToString() + corpo.ToString();
            if (carrosOmitidos > 0) texto += $"+{carrosOmitidos} carro(s) {rodapeCorte}";
            return texto.TrimEnd();
        }

        private static string MontarLeiaMe(string rotulo, SortedDictionary<string, SortedDictionary<string, int>> arvore, int total)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"SETUPS {rotulo} - {total} arquivo(s)");
            sb.AppendLine($"Gerado em {DateTime.Now:dd/MM/yyyy HH:mm} pelo Sinister Setup Manager");
            sb.AppendLine();
            sb.AppendLine("COMO INSTALAR: extraia este zip dentro de Documentos\\iRacing\\setups");
            sb.AppendLine("As pastas ja estao no padrao do iRacing: carro\\pista\\arquivo.sto");
            sb.AppendLine();
            foreach (var (carro, pistas) in arvore)
            {
                sb.AppendLine(carro);
                foreach (var (pista, qtd) in pistas) sb.AppendLine($"    {pista}  ({qtd})");
            }
            return sb.ToString();
        }

        private static string NomeSeguro(string texto)
        {
            var invalidos = new HashSet<char>(Path.GetInvalidFileNameChars()) { '\\', '/', ':', '*', '?', '"', '<', '>', '|' };
            var sb = new StringBuilder();
            foreach (char c in texto)
                sb.Append(invalidos.Contains(c) ? '-' : c == ' ' ? '_' : c);
            string s = sb.ToString().Replace("_+_", "+");
            return s.Length > 60 ? s.Substring(0, 60) : s;
        }

        private static string CaminhoLivre(string caminho)
        {
            if (!File.Exists(caminho)) return caminho;
            string dir = Path.GetDirectoryName(caminho) ?? "";
            string nome = Path.GetFileNameWithoutExtension(caminho);
            string ext = Path.GetExtension(caminho);
            for (int n = 2; n < 1000; n++)
            {
                string t = Path.Combine(dir, $"{nome}_{n}{ext}");
                if (!File.Exists(t)) return t;
            }
            return Path.Combine(dir, $"{nome}_{Guid.NewGuid():N}{ext}");
        }
    }
}
