#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace SinisterSetupManager
{
    /// <summary>
    /// Acha, DENTRO da arvore de setups, o que tem cara de backup:
    ///   - pastas chamadas backup, bkp, old, antigo, copia, setups_backup, backup_20260928...
    ///   - .sto com marca no nome: _backup, _old, "- Copia", "- Copy", " (2)"
    /// Para cada arquivo marcado procura, na mesma pasta, o "atual" (mesmo nome sem a
    /// marca) e compara as datas. So SUGERE apagar quando o atual existe e e mais novo
    /// (ou da mesma data). Backup mais novo que o atual, ou sem atual ao lado, aparece
    /// desmarcado - o usuario decide. Nada aqui apaga: quem apaga e a tela.
    /// </summary>
    public static class BackupDetector
    {
        public class CandidatoBackup
        {
            public string Caminho { get; set; } = "";
            public bool EhPasta { get; set; }
            public string Motivo { get; set; } = "";
            /// <summary>Arquivo: data de modificacao. Pasta: data do .sto mais novo dentro dela.</summary>
            public DateTime Data { get; set; }
            public long TamanhoBytes { get; set; }
            public int ArquivosSto { get; set; }
            public string AtualCorrespondente { get; set; } = "";
            public DateTime? DataAtual { get; set; }
            /// <summary>Sugestao inicial de apagar.</summary>
            public bool Selecionado { get; set; }
        }

        private static readonly Regex RxPastaBackup = new(
            @"^[\s_\-\.]*(backups?|bkps?|old|antig[oa]s?|c[oó]pias?|setups[\s_\-]?backups?)[\s_\-\.]*$" +
            @"|^backup[\s_\-]?\d{6,}",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        // Marca delimitada por separador: "HYMO_x_backup", "setup old", "x.bkp"
        private static readonly Regex RxMarcaToken = new(
            @"(?<=^|[\s_\-\.])(backups?|bkps?|old|antig[oa]s?|c[oó]pias?)(?=$|[\s_\-\.\(])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        // Copias automaticas do Windows: "x - Copia", "x - Copy (2)", "x (3)"
        private static readonly Regex RxCopiaWindows = new(
            @"\s*-\s*(copy|c[oó]pia)(\s*\(\d{1,3}\))?\s*$|\s+\(\d{1,3}\)\s*$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public static bool EhPastaDeBackup(string nomePasta) =>
            !string.IsNullOrWhiteSpace(nomePasta) && RxPastaBackup.IsMatch(nomePasta.Trim());

        /// <summary>
        /// Nome sem as marcas de backup/copia, ou null se o nome nao tem marca.
        /// "HYMO_Mustang_Daytona_R_backup" -> "HYMO_Mustang_Daytona_R"
        /// "HYMO_Mustang_Daytona_R (2)"     -> "HYMO_Mustang_Daytona_R"
        /// </summary>
        public static string NomeSemMarca(string nomeSemExtensao, out string marca)
        {
            marca = "";
            if (string.IsNullOrEmpty(nomeSemExtensao)) return null;

            var mw = RxCopiaWindows.Match(nomeSemExtensao);
            var mt = RxMarcaToken.Match(nomeSemExtensao);
            if (!mw.Success && !mt.Success) return null;

            marca = (mw.Success ? mw.Value : mt.Value).Trim();

            string limpo = RxCopiaWindows.Replace(nomeSemExtensao, "");
            limpo = RxMarcaToken.Replace(limpo, "");
            limpo = Regex.Replace(limpo, @"[\s_\-\.]{2,}", m => m.Value.Substring(0, 1));
            limpo = limpo.Trim(' ', '_', '-', '.');

            return limpo.Length == 0 ? null : limpo;
        }

        public static List<CandidatoBackup> Detectar(string raizSetups)
        {
            var candidatos = new List<CandidatoBackup>();
            if (string.IsNullOrWhiteSpace(raizSetups) || !Directory.Exists(raizSetups)) return candidatos;

            // ---- 1. Pastas de backup ----
            List<string> pastas;
            try { pastas = Directory.GetDirectories(raizSetups, "*", SearchOption.AllDirectories).ToList(); }
            catch { pastas = new List<string>(); }

            // So a mais alta: se "Backup" contem "old", lista so "Backup"
            var pastasBackup = pastas
                .Where(p => EhPastaDeBackup(Path.GetFileName(p)))
                .OrderBy(p => p.Length)
                .ToList();

            var jaCobertas = new List<string>();
            foreach (var pasta in pastasBackup)
            {
                if (jaCobertas.Any(c => EstaDentro(pasta, c))) continue;
                jaCobertas.Add(pasta);

                var c = new CandidatoBackup
                {
                    Caminho = pasta,
                    EhPasta = true,
                    Motivo = $"pasta \"{Path.GetFileName(pasta)}\"",
                    Data = SafeDirDate(pasta),
                    Selecionado = true
                };

                try
                {
                    foreach (var f in Directory.EnumerateFiles(pasta, "*", SearchOption.AllDirectories))
                    {
                        var fi = new FileInfo(f);
                        c.TamanhoBytes += fi.Length;
                        if (f.EndsWith(".sto", StringComparison.OrdinalIgnoreCase))
                        {
                            c.ArquivosSto++;
                            if (fi.LastWriteTime > c.Data || c.ArquivosSto == 1) c.Data = fi.LastWriteTime;
                        }
                    }
                }
                catch { }

                c.Motivo += c.ArquivosSto > 0 ? $" com {c.ArquivosSto} setup(s)" : " (sem setups)";
                candidatos.Add(c);
            }

            // ---- 2. Arquivos .sto com marca no nome ----
            List<string> arquivos;
            try { arquivos = Directory.GetFiles(raizSetups, "*.sto", SearchOption.AllDirectories).ToList(); }
            catch { arquivos = new List<string>(); }

            foreach (var arquivo in arquivos)
            {
                if (jaCobertas.Any(p => EstaDentro(arquivo, p))) continue;

                string semMarca = NomeSemMarca(Path.GetFileNameWithoutExtension(arquivo), out string marca);
                if (semMarca == null) continue;

                FileInfo fiBackup;
                try { fiBackup = new FileInfo(arquivo); }
                catch { continue; }

                var c = new CandidatoBackup
                {
                    Caminho = arquivo,
                    EhPasta = false,
                    Data = fiBackup.LastWriteTime,
                    TamanhoBytes = fiBackup.Length,
                    ArquivosSto = 1
                };

                string atual = Path.Combine(fiBackup.DirectoryName ?? "", semMarca + fiBackup.Extension);
                if (File.Exists(atual) && !SetupOrganizador.MesmoArquivo(atual, arquivo))
                {
                    var fiAtual = new FileInfo(atual);
                    c.AtualCorrespondente = atual;
                    c.DataAtual = fiAtual.LastWriteTime;

                    if (fiAtual.LastWriteTime >= fiBackup.LastWriteTime)
                    {
                        c.Selecionado = true;
                        c.Motivo = SetupOrganizador.ArquivosIdenticos(atual, arquivo)
                            ? $"\"{marca}\" - cópia idêntica de {Path.GetFileName(atual)}"
                            : $"\"{marca}\" - {Path.GetFileName(atual)} é mais novo";
                    }
                    else
                    {
                        c.Selecionado = false;
                        c.Motivo = $"\"{marca}\" - ATENÇÃO: é mais novo que {Path.GetFileName(atual)}";
                    }
                }
                else
                {
                    c.Selecionado = false;
                    c.Motivo = $"\"{marca}\" no nome, sem versão atual ao lado";
                }

                candidatos.Add(c);
            }

            return candidatos
                .OrderByDescending(c => c.EhPasta)
                .ThenBy(c => c.Caminho, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static bool EstaDentro(string caminho, string pasta)
        {
            string p = pasta.TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
            string c = caminho.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
            p = p.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
            return c.StartsWith(p, StringComparison.OrdinalIgnoreCase);
        }

        private static DateTime SafeDirDate(string pasta)
        {
            try { return Directory.GetLastWriteTime(pasta); }
            catch { return DateTime.MinValue; }
        }
    }
}
