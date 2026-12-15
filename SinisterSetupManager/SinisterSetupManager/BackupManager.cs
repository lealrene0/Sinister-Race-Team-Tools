#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace SinisterSetupManager
{
    public class BackupManager
    {
        private readonly string _backupBasePath;

        public BackupManager(string backupBasePath = null)
        {
            _backupBasePath = backupBasePath ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "iRacing", "setups_backup");
        }

        /// <summary>
        /// Nome novo a cada backup. Antes o nome era fixado no construtor e o zip
        /// anterior com o mesmo nome era APAGADO - como o organizador guarda uma
        /// instancia so, organizar duas vezes na mesma sessao destruia o 1o backup.
        /// </summary>
        private string NovoCaminhoBackup(string extensao)
        {
            string baseNome = $"backup_{DateTime.Now:yyyyMMdd_HHmmss}";
            string caminho = Path.Combine(_backupBasePath, baseNome + extensao);
            int n = 2;
            while (File.Exists(caminho) || Directory.Exists(caminho))
                caminho = Path.Combine(_backupBasePath, $"{baseNome}_{n++}{extensao}");
            return caminho;
        }

        public string CriarBackupPasta(string pastaOrigem, bool compactar = true)
        {
            try
            {
                if (!Directory.Exists(pastaOrigem))
                    throw new Exception("Pasta de origem não existe");

                Directory.CreateDirectory(_backupBasePath);

                if (compactar)
                {
                    string zipPath = NovoCaminhoBackup(".zip");
                    ZipFile.CreateFromDirectory(pastaOrigem, zipPath, CompressionLevel.Optimal, false);
                    return zipPath;
                }

                string backupPath = NovoCaminhoBackup("");
                Directory.CreateDirectory(backupPath);
                CopiarDiretorio(pastaOrigem, backupPath);
                return backupPath;
            }
            catch (Exception ex)
            {
                throw new Exception($"Erro ao criar backup: {ex.Message}");
            }
        }

        /// <summary>
        /// Copia os arquivos preservando o caminho relativo a partir da pasta comum
        /// a todos. Antes cada arquivo ia solto pelo nome, e dois "HYMO_R.sto" de
        /// pastas diferentes se sobrescreviam dentro do backup.
        /// </summary>
        public string CriarBackupArquivos(string[] arquivos, bool compactar = true)
        {
            try
            {
                Directory.CreateDirectory(_backupBasePath);

                var existentes = (arquivos ?? Array.Empty<string>()).Where(File.Exists).ToList();
                string raizComum = PastaComum(existentes);

                string pastaDados = compactar
                    ? Path.Combine(_backupBasePath, "temp_" + Guid.NewGuid().ToString("N"))
                    : NovoCaminhoBackup("");
                Directory.CreateDirectory(pastaDados);

                foreach (var arquivo in existentes)
                {
                    string relativo = string.IsNullOrEmpty(raizComum)
                        ? Path.GetFileName(arquivo)
                        : Path.GetRelativePath(raizComum, arquivo);

                    // Caminho relativo nunca pode escapar da pasta de dados
                    if (relativo.StartsWith("..") || Path.IsPathRooted(relativo))
                        relativo = Path.GetFileName(arquivo);

                    string alvo = Path.Combine(pastaDados, relativo);
                    Directory.CreateDirectory(Path.GetDirectoryName(alvo));
                    if (File.Exists(alvo)) alvo = SetupOrganizador.GerarCaminhoUnico(alvo);
                    File.Copy(arquivo, alvo, false);
                }

                if (!compactar) return pastaDados;

                string zipPath = NovoCaminhoBackup(".zip");
                ZipFile.CreateFromDirectory(pastaDados, zipPath, CompressionLevel.Optimal, false);
                try { Directory.Delete(pastaDados, true); } catch { }
                return zipPath;
            }
            catch (Exception ex)
            {
                throw new Exception($"Erro ao criar backup de arquivos: {ex.Message}");
            }
        }

        private static string PastaComum(List<string> arquivos)
        {
            if (arquivos.Count == 0) return "";

            var partes = arquivos
                .Select(a => (Path.GetDirectoryName(Path.GetFullPath(a)) ?? "")
                    .Split(new[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries))
                .ToList();

            var cmp = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
            int n = partes.Min(p => p.Length);
            int comum = 0;
            while (comum < n && partes.All(p => cmp.Equals(p[comum], partes[0][comum]))) comum++;
            if (comum == 0) return "";

            string primeiro = Path.GetDirectoryName(Path.GetFullPath(arquivos[0])) ?? "";
            // Reconstroi a partir do primeiro caminho, subindo ate ter 'comum' segmentos
            string atual = primeiro;
            int segs = partes[0].Length;
            while (segs > comum && !string.IsNullOrEmpty(atual))
            {
                atual = Path.GetDirectoryName(atual);
                segs--;
            }
            return atual ?? "";
        }

        public void RestaurarBackup(string backupPath, string destino)
        {
            try
            {
                if (File.Exists(backupPath) && backupPath.EndsWith(".zip"))
                {
                    ZipFile.ExtractToDirectory(backupPath, destino, true);
                }
                else if (Directory.Exists(backupPath))
                {
                    CopiarDiretorio(backupPath, destino);
                }
                else
                {
                    throw new Exception("Backup não encontrado");
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Erro ao restaurar backup: {ex.Message}");
            }
        }

        public void LimparBackupsAntigos(int diasParaManter = 30)
        {
            try
            {
                if (!Directory.Exists(_backupBasePath))
                    return;

                var cutoffDate = DateTime.Now.AddDays(-diasParaManter);

                var arquivosAntigos = Directory.GetFiles(_backupBasePath, "*.zip")
                    .Where(f => File.GetCreationTime(f) < cutoffDate);

                foreach (var arquivo in arquivosAntigos)
                {
                    try
                    {
                        File.Delete(arquivo);
                    }
                    catch { }
                }

                var pastasAntigas = Directory.GetDirectories(_backupBasePath)
                    .Where(d => Directory.GetCreationTime(d) < cutoffDate);

                foreach (var pasta in pastasAntigas)
                {
                    try
                    {
                        Directory.Delete(pasta, true);
                    }
                    catch { }
                }
            }
            catch { }
        }

        public string PastaBackups => _backupBasePath;

        public class InfoBackup
        {
            public string Caminho { get; set; } = "";
            public string Nome { get; set; } = "";
            public bool EhZip { get; set; }
            public DateTime Data { get; set; }
            public long TamanhoBytes { get; set; }
        }

        /// <summary>
        /// Backups que o proprio programa criou (zips e pastas em setups_backup),
        /// do mais novo para o mais antigo. Cada apagar/mover gera um zip novo,
        /// entao isso cresce sem parar se ninguem limpar.
        /// </summary>
        public List<InfoBackup> ListarBackups()
        {
            var lista = new List<InfoBackup>();
            if (!Directory.Exists(_backupBasePath)) return lista;

            try
            {
                foreach (var arquivo in Directory.GetFiles(_backupBasePath, "*.zip"))
                {
                    var fi = new FileInfo(arquivo);
                    lista.Add(new InfoBackup
                    {
                        Caminho = arquivo,
                        Nome = fi.Name,
                        EhZip = true,
                        Data = DataDoNome(fi.Name) ?? fi.LastWriteTime,
                        TamanhoBytes = fi.Length
                    });
                }

                foreach (var pasta in Directory.GetDirectories(_backupBasePath))
                {
                    string nome = Path.GetFileName(pasta);
                    var di = new DirectoryInfo(pasta);
                    lista.Add(new InfoBackup
                    {
                        Caminho = pasta,
                        Nome = nome,
                        EhZip = false,
                        Data = DataDoNome(nome) ?? di.LastWriteTime,
                        TamanhoBytes = ObterTamanhoDiretorio(pasta)
                    });
                }
            }
            catch { }

            return lista.OrderByDescending(b => b.Data).ToList();
        }

        /// <summary>"backup_20260928_161300.zip" -> 28/09/2026 16:13:00</summary>
        private static DateTime? DataDoNome(string nome)
        {
            var m = System.Text.RegularExpressions.Regex.Match(nome ?? "", @"(\d{8})_(\d{6})");
            if (m.Success && DateTime.TryParseExact(m.Groups[1].Value + m.Groups[2].Value, "yyyyMMddHHmmss",
                    System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var d))
                return d;
            return null;
        }

        /// <summary>Apaga os backups informados (zip ou pasta). Nao para no primeiro erro.</summary>
        public static (int apagados, long bytes, List<string> erros) ApagarBackups(IEnumerable<InfoBackup> backups)
        {
            int apagados = 0;
            long bytes = 0;
            var erros = new List<string>();

            foreach (var b in backups)
            {
                try
                {
                    if (b.EhZip)
                    {
                        if (!File.Exists(b.Caminho)) continue;
                        File.Delete(b.Caminho);
                    }
                    else
                    {
                        if (!Directory.Exists(b.Caminho)) continue;
                        Directory.Delete(b.Caminho, true);
                    }
                    apagados++;
                    bytes += b.TamanhoBytes;
                }
                catch (Exception ex)
                {
                    erros.Add($"{b.Nome}: {ex.Message}");
                }
            }

            return (apagados, bytes, erros);
        }

        public long ObterTamanhoTotalBackups()
        {
            try
            {
                if (!Directory.Exists(_backupBasePath))
                    return 0;

                long total = 0;

                foreach (var arquivo in Directory.GetFiles(_backupBasePath, "*.zip"))
                {
                    total += new FileInfo(arquivo).Length;
                }

                foreach (var pasta in Directory.GetDirectories(_backupBasePath))
                {
                    total += ObterTamanhoDiretorio(pasta);
                }

                return total;
            }
            catch
            {
                return 0;
            }
        }

        private long ObterTamanhoDiretorio(string caminho)
        {
            try
            {
                long total = 0;

                foreach (var arquivo in Directory.GetFiles(caminho))
                {
                    total += new FileInfo(arquivo).Length;
                }

                foreach (var subpasta in Directory.GetDirectories(caminho))
                {
                    total += ObterTamanhoDiretorio(subpasta);
                }

                return total;
            }
            catch
            {
                return 0;
            }
        }

        private void CopiarDiretorio(string origem, string destino)
        {
            DirectoryInfo dir = new DirectoryInfo(origem);

            if (!dir.Exists)
                throw new DirectoryNotFoundException("Diretório de origem não existe: " + origem);

            DirectoryInfo[] dirs = dir.GetDirectories();

            if (!Directory.Exists(destino))
            {
                Directory.CreateDirectory(destino);
            }

            FileInfo[] files = dir.GetFiles();
            foreach (FileInfo file in files)
            {
                string tempPath = Path.Combine(destino, file.Name);
                file.CopyTo(tempPath, true);
            }

            foreach (DirectoryInfo subdir in dirs)
            {
                string tempPath = Path.Combine(destino, subdir.Name);
                CopiarDiretorio(subdir.FullName, tempPath);
            }
        }
    }
}