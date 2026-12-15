#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace SinisterSetupManager
{
    public class SetupOrganizador
    {
        private readonly HistoricoManager _historico;
        private readonly BackupManager _backupManager;
        private readonly ConfiguracaoUsuario _config;

        public SetupOrganizador(ConfiguracaoUsuario config)
        {
            _historico = new HistoricoManager();
            _backupManager = new BackupManager(config.BackupPath);
            _config = config;
        }

        public HistoricoManager Historico => _historico;
        public BackupManager Backup => _backupManager;

        public void OrganizarArquivos(List<SetupItem> itens, OrganizacaoPreset preset, string pastaDestinoBase, bool apagarBlapRpy = true)
        {
            if (itens == null || itens.Count == 0)
                throw new Exception("Nenhum item para organizar");

            Resultado = new ResultadoOrganizacao();

            // Criar backup se configurado
            if (_config.SempreCriarBackup || preset.MoverArquivos)
            {
                var arquivosParaBackup = itens.Where(i => File.Exists(i.CaminhoOriginal)).Select(i => i.CaminhoOriginal).ToArray();
                if (arquivosParaBackup.Length > 0)
                {
                    string backupPath = _backupManager.CriarBackupArquivos(arquivosParaBackup);
                    Console.WriteLine($"Backup criado: {backupPath}");
                }
            }

            foreach (var item in itens)
            {
                if (!File.Exists(item.CaminhoOriginal))
                    continue;

                try
                {
                    string caminhoDestino = ObterCaminhoDestino(item, preset, pastaDestinoBase);
                    string diretorioDestino = Path.GetDirectoryName(caminhoDestino);

                    // Criar diretórios se não existirem
                    if (!string.IsNullOrEmpty(diretorioDestino) && !Directory.Exists(diretorioDestino))
                    {
                        Directory.CreateDirectory(diretorioDestino);
                        _historico.AdicionarOperacao(new OperacaoHistorico(
                            TipoOperacao.CriarPasta, "", diretorioDestino,
                            $"Criar pasta: {diretorioDestino}"));
                    }

                    // Apagar arquivos .blap e .rpy se configurado
                    if (apagarBlapRpy)
                    {
                        ApagarArquivosBlapRpy(item.CaminhoOriginal);
                    }

                    // =========================================================
                    // 1. Origem e destino sao o MESMO arquivo?
                    //    Era aqui o bug que apagava setup: o codigo antigo fazia
                    //    File.Delete(destino) antes do File.Copy, entao quando o
                    //    arquivo ja estava no lugar certo com o nome certo ele
                    //    apagava o proprio original e a copia falhava em seguida.
                    // =========================================================
                    if (MesmoArquivo(item.CaminhoOriginal, caminhoDestino))
                    {
                        Resultado.JaNoLugar++;
                        continue;
                    }

                    // =========================================================
                    // 2. Ja existe outro arquivo no destino?
                    // =========================================================
                    if (File.Exists(caminhoDestino))
                    {
                        if (ArquivosIdenticos(item.CaminhoOriginal, caminhoDestino))
                        {
                            // Copia byte a byte identica: nao ha o que preservar.
                            if (preset.MoverArquivos)
                            {
                                File.Delete(item.CaminhoOriginal);
                                _historico.AdicionarOperacao(new OperacaoHistorico(
                                    TipoOperacao.MoverArquivo, item.CaminhoOriginal, caminhoDestino,
                                    $"Duplicata removida: {item.NomeArquivo}"));
                            }

                            Resultado.DuplicatasIgnoradas++;
                            continue;
                        }

                        // Mesmo nome, conteudo diferente: NUNCA sobrescreve.
                        // O sufixo e o hash do CONTEUDO, nao um contador. Com contador
                        // (__1, __2...) cada nova execucao criava mais uma copia do
                        // mesmo arquivo, porque a comparacao so olhava o nome principal
                        // - foi assim que surgiram os __7 na pasta do mclaren720sgt3.
                        // Com hash, organizar duas vezes da exatamente o mesmo resultado.
                        caminhoDestino = CaminhoComHash(caminhoDestino, item.CaminhoOriginal);

                        if (File.Exists(caminhoDestino))
                        {
                            if (ArquivosIdenticos(item.CaminhoOriginal, caminhoDestino))
                            {
                                if (preset.MoverArquivos) File.Delete(item.CaminhoOriginal);
                                Resultado.DuplicatasIgnoradas++;
                                continue;
                            }

                            caminhoDestino = GerarCaminhoUnico(caminhoDestino);
                        }

                        Resultado.Renomeados++;
                    }

                    // =========================================================
                    // 3. Copia primeiro, apaga a origem so depois de dar certo
                    // =========================================================
                    File.Copy(item.CaminhoOriginal, caminhoDestino);

                    if (!File.Exists(caminhoDestino))
                        throw new IOException("A copia nao apareceu no destino - origem preservada.");

                    if (preset.MoverArquivos)
                    {
                        try
                        {
                            File.Delete(item.CaminhoOriginal);
                            _historico.AdicionarOperacao(new OperacaoHistorico(
                                TipoOperacao.MoverArquivo, item.CaminhoOriginal, caminhoDestino,
                                $"Mover: {item.NomeArquivo}"));
                            Resultado.Movidos++;
                        }
                        catch (Exception ex)
                        {
                            // A copia no destino fica. Pior caso: arquivo duplicado.
                            Console.WriteLine($"Aviso: copiado, mas a origem nao pode ser apagada: {ex.Message}");
                            Resultado.Copiados++;
                        }
                    }
                    else
                    {
                        _historico.AdicionarOperacao(new OperacaoHistorico(
                            TipoOperacao.CopiarArquivo, item.CaminhoOriginal, caminhoDestino,
                            $"Copiar: {item.NomeArquivo}"));
                        Resultado.Copiados++;
                    }
                }
                catch (Exception ex)
                {
                    Resultado.Erros++;
                    Resultado.MensagensErro.Add($"{item.NomeArquivo}: {ex.Message}");
                    Console.WriteLine($"Erro ao organizar {item.NomeArquivo}: {ex.Message}");
                }
            }
        }

        // =====================================================================
        // Seguranca de arquivo
        // =====================================================================

        public class ResultadoOrganizacao
        {
            public int Movidos { get; set; }
            public int Copiados { get; set; }
            public int JaNoLugar { get; set; }
            public int DuplicatasIgnoradas { get; set; }
            public int Renomeados { get; set; }
            public int Erros { get; set; }
            public List<string> MensagensErro { get; set; } = new List<string>();

            public int Total => Movidos + Copiados + JaNoLugar + DuplicatasIgnoradas;

            public string Resumo()
            {
                var partes = new List<string>();
                if (Movidos > 0) partes.Add($"{Movidos} movido(s)");
                if (Copiados > 0) partes.Add($"{Copiados} copiado(s)");
                if (JaNoLugar > 0) partes.Add($"{JaNoLugar} ja estava(m) no lugar");
                if (DuplicatasIgnoradas > 0) partes.Add($"{DuplicatasIgnoradas} duplicata(s)");
                if (Renomeados > 0) partes.Add($"{Renomeados} renomeado(s) por conflito");
                if (Erros > 0) partes.Add($"{Erros} erro(s)");
                return partes.Count > 0 ? string.Join(", ", partes) : "nada a fazer";
            }
        }

        /// <summary>Resultado da ultima chamada de OrganizarArquivos.</summary>
        public ResultadoOrganizacao Resultado { get; private set; } = new ResultadoOrganizacao();

        /// <summary>
        /// Mesmo arquivo em disco? Compara o caminho absoluto normalizado. No Windows
        /// a comparacao e sem diferenciar maiuscula de minuscula.
        /// </summary>
        public static bool MesmoArquivo(string a, string b)
        {
            if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b)) return false;

            try
            {
                string na = Path.GetFullPath(a).TrimEnd(Path.DirectorySeparatorChar);
                string nb = Path.GetFullPath(b).TrimEnd(Path.DirectorySeparatorChar);

                var comparacao = OperatingSystem.IsWindows()
                    ? StringComparison.OrdinalIgnoreCase
                    : StringComparison.Ordinal;

                return string.Equals(na, nb, comparacao);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>Conteudo identico? Tamanho primeiro, depois hash.</summary>
        public static bool ArquivosIdenticos(string a, string b)
        {
            try
            {
                var fa = new FileInfo(a);
                var fb = new FileInfo(b);

                if (!fa.Exists || !fb.Exists) return false;
                if (fa.Length != fb.Length) return false;

                using var sha = System.Security.Cryptography.SHA256.Create();
                using var sa = File.OpenRead(a);
                using var sb2 = File.OpenRead(b);

                return sha.ComputeHash(sa).SequenceEqual(sha.ComputeHash(sb2));
            }
            catch
            {
                return false;   // na duvida, trata como diferente e preserva os dois
            }
        }

        /// <summary>
        /// Acrescenta ao nome um sufixo curto derivado do conteudo do arquivo.
        /// O mesmo conteudo gera sempre o mesmo nome, entao reorganizar nao multiplica.
        /// </summary>
        public static string CaminhoComHash(string caminhoDestino, string arquivoOrigem)
        {
            string hash = "dup";

            try
            {
                using var sha = System.Security.Cryptography.SHA256.Create();
                using var stream = File.OpenRead(arquivoOrigem);
                hash = Convert.ToHexString(sha.ComputeHash(stream)).Substring(0, 6).ToLowerInvariant();
            }
            catch { }

            string dir = Path.GetDirectoryName(caminhoDestino) ?? "";
            string nome = Path.GetFileNameWithoutExtension(caminhoDestino);
            string ext = Path.GetExtension(caminhoDestino);

            return Path.Combine(dir, $"{nome}_{hash}{ext}");
        }

        /// <summary>Acha um nome livre: arquivo__1.sto, arquivo__2.sto...</summary>
        public static string GerarCaminhoUnico(string caminho)
        {
            string dir = Path.GetDirectoryName(caminho) ?? "";
            string nome = Path.GetFileNameWithoutExtension(caminho);
            string ext = Path.GetExtension(caminho);

            for (int n = 1; n < 10000; n++)
            {
                string tentativa = Path.Combine(dir, $"{nome}__{n}{ext}");
                if (!File.Exists(tentativa)) return tentativa;
            }

            return Path.Combine(dir, $"{nome}__{Guid.NewGuid():N}{ext}");
        }

        private void ApagarArquivosBlapRpy(string caminhoSto)
        {
            try
            {
                string diretorio = Path.GetDirectoryName(caminhoSto);
                string nomeBase = Path.GetFileNameWithoutExtension(caminhoSto);

                if (string.IsNullOrEmpty(diretorio) || !Directory.Exists(diretorio))
                    return;

                // Procura e apaga arquivos .blap correspondentes
                var arquivosBlap = Directory.GetFiles(diretorio, $"{nomeBase}*.blap");
                foreach (var arquivo in arquivosBlap)
                {
                    try
                    {
                        File.Delete(arquivo);
                        Console.WriteLine($"Arquivo .blap apagado: {Path.GetFileName(arquivo)}");
                    }
                    catch { }
                }

                // Procura e apaga arquivos .rpy correspondentes
                var arquivosRpy = Directory.GetFiles(diretorio, $"{nomeBase}*.rpy");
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

        public void RenomearArquivos(List<SetupItem> itens, OrganizacaoPreset preset)
        {
            if (itens == null || itens.Count == 0)
                throw new Exception("Nenhum item para renomear");

            foreach (var item in itens)
            {
                if (!File.Exists(item.CaminhoOriginal))
                    continue;

                try
                {
                    string novoNome = GerarNomeRenomeado(item, preset);
                    string novoCaminho = Path.Combine(Path.GetDirectoryName(item.CaminhoOriginal), novoNome);

                    if (File.Exists(novoCaminho))
                        continue; // Pular se já existe

                    File.Move(item.CaminhoOriginal, novoCaminho);
                    _historico.AdicionarOperacao(new OperacaoHistorico(
                        TipoOperacao.RenomearArquivo, item.CaminhoOriginal, novoCaminho,
                        $"Renomear: {item.NomeArquivo} -> {novoNome}"));

                    // Atualizar o item
                    item.CaminhoOriginal = novoCaminho;
                    item.NomeArquivo = novoNome;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Erro ao renomear {item.NomeArquivo}: {ex.Message}");
                }
            }
        }

        private string ObterCaminhoDestino(SetupItem item, OrganizacaoPreset preset, string pastaDestinoBase)
        {
            string pastaOficialIRacing = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "iRacing", "setups");

            string destinoBase = preset.ModoDestino switch
            {
                0 => pastaDestinoBase ?? pastaOficialIRacing, // Pasta do iRacing ou pasta customizada
                // Mesma pasta: a base e a RAIZ escaneada, nunca a pasta do arquivo.
                // Usar a pasta do arquivo fazia a arvore aninhar a cada execucao:
                // bmwm4gt3\daytona\bmwm4gt3\daytona\... e, quando o arquivo ja estava
                // no lugar certo, origem e destino nunca coincidiam para ser detectados.
                1 => pastaDestinoBase ?? Path.GetDirectoryName(item.CaminhoOriginal),
                2 => pastaDestinoBase ?? pastaOficialIRacing, // Apenas soltos na pasta oficial
                _ => pastaDestinoBase ?? pastaOficialIRacing
            };

            // Garantir que a pasta de destino existe (criar automaticamente)
            if (!Directory.Exists(destinoBase))
            {
                try
                {
                    Directory.CreateDirectory(destinoBase);
                    Console.WriteLine($"Pasta criada automaticamente: {destinoBase}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Erro ao criar pasta {destinoBase}: {ex.Message}");
                }
            }

            // =========================================================
            // ESTRUTURA PADRÃO iRacing: carro_oficial/pista_oficial/*.sto
            // =========================================================
            
            // Sem carro ou sem pista NAO monta a arvore oficial: o arquivo iria parar
            // solto na raiz de setups (Path.Combine com "" some com o segmento).
            // Vai para uma pasta de quarentena ate o cadastro manual resolver.
            string nomeCarroOficial = string.IsNullOrWhiteSpace(item.Carro) ? "" : item.Carro.ToLower();
            string nomePistaOficial = string.IsNullOrWhiteSpace(item.Pista) ? "" : item.Pista.ToLower();

            if (nomeCarroOficial.Length == 0)
            {
                // Sem carro nao da para montar nada: quarentena.
                return Path.Combine(destinoBase, "_NAO_IDENTIFICADOS", Path.GetFileName(item.CaminhoOriginal));
            }

            if (nomePistaOficial.Length == 0)
            {
                // Carro conhecido, pista desconhecida. O iRacing le setups da raiz da
                // pasta do carro, entao deixar ali e valido e nao perde o arquivo.
                if (preset.SemPistaNaRaizDoCarro)
                    return Path.Combine(destinoBase, nomeCarroOficial, item.NovoNome);

                return Path.Combine(destinoBase, "_NAO_IDENTIFICADOS", Path.GetFileName(item.CaminhoOriginal));
            }
            
            // Padrão HYMO para Discord: adiciona week e usa nomes HYMO
            if (preset.UsarPadraoHYMO)
            {
                string pastaWeek = IRacingCalendar.GerarNomePastaExportacao();
                string caminhoHierarquico = Path.Combine(destinoBase, pastaWeek, nomeCarroOficial, nomePistaOficial);
                string nomeHYMO = GerarNomeHYMO(item, preset);
                return Path.Combine(caminhoHierarquico, nomeHYMO);
            }

            // Padrão iRacing oficial (default): carro/pista com opção de subpastas extras
            string caminhoHierarquicoIRacing = Path.Combine(destinoBase, nomeCarroOficial, nomePistaOficial);
            
            // Adicionar subpastas opcionais (loja/season) se habilitado
            if (preset.CriarPastaLoja && !string.IsNullOrEmpty(item.Loja))
                caminhoHierarquicoIRacing = Path.Combine(caminhoHierarquicoIRacing, item.Loja);
            
            if (preset.CriarPastaSeason && !string.IsNullOrEmpty(item.Season))
                caminhoHierarquicoIRacing = Path.Combine(caminhoHierarquicoIRacing, item.Season);
            
            string nomeArquivo = item.NovoNome; // Sempre usar novo nome renomeado
            
            return Path.Combine(caminhoHierarquicoIRacing, nomeArquivo);
        }

        private string GerarNomeRenomeado(SetupItem item, OrganizacaoPreset preset)
        {
            var partes = new List<string>();

            if (preset.CriarPastaLoja && !string.IsNullOrEmpty(item.Loja))
                partes.Add(item.Loja);

            if (!string.IsNullOrEmpty(item.Carro))
                partes.Add(item.Carro);

            if (!string.IsNullOrEmpty(item.Pista))
                partes.Add(item.Pista.Replace("\\", "_"));

            if (preset.CriarPastaSeason && !string.IsNullOrEmpty(item.Season))
                partes.Add(item.Season);

            if (!string.IsNullOrEmpty(item.SetupType))
                partes.Add(item.SetupType);

            string novoNome = partes.Count > 0 ? string.Join("_", partes) + ".sto" : Path.GetFileName(item.CaminhoOriginal);
            return novoNome;
        }

        private string GerarNomeHYMO(SetupItem item, OrganizacaoPreset preset)
        {
            // Padrão HYMO: LOJA_SERIE_SEASON_CARRO_ABREV_PISTA_TIPO.sto
            // Exemplo: HYMO_IMSA_26S3_M4GT3_Daytona_CEND.sto

            var partes = new List<string>();

            // LOJA: a que veio no nome do arquivo. Nunca carimba a loja padrao num
            // setup que nao tem loja nenhuma - carro e pista e que identificam.
            if (!string.IsNullOrEmpty(item.Loja))
                partes.Add(item.Loja);

            // SÉRIE
            if (!string.IsNullOrEmpty(preset.SeriePadrao))
                partes.Add(preset.SeriePadrao);

            // SEASON
            if (!string.IsNullOrEmpty(preset.SeasonPadrao))
                partes.Add(preset.SeasonPadrao);

            // CARRO ABREVIADO (ex: M4GT3 em vez de bmwm4gt3)
            string carroAbrev = ObterAbreviacaoCarro(item.Carro);
            if (!string.IsNullOrEmpty(carroAbrev))
                partes.Add(carroAbrev);

            // PISTA (nome oficial iRacing)
            if (!string.IsNullOrEmpty(item.Pista))
            {
                string pistaOficial = item.Pista.Replace("\\", "_");
                partes.Add(pistaOficial);
            }

            // TIPO
            if (!string.IsNullOrEmpty(item.SetupType))
                partes.Add(item.SetupType);

            string nomeHYMO = partes.Count > 0 ? string.Join("_", partes) + ".sto" : Path.GetFileName(item.CaminhoOriginal);
            return nomeHYMO;
        }

        public static string ObterAbreviacaoCarro(string carroOficial)
        {
            // Mapeamento de nomes oficiais iRacing para abreviações HYMO
            if (string.IsNullOrEmpty(carroOficial))
                return "";

            string carroLower = carroOficial.ToLower();

            return carroLower switch
            {
                "bmwm4gt3" => "M4GT3",
                "bmwlmdh" => "LMDH",
                "fordmustanggt3" => "Mustang",
                "porsche992rgt3" => "PorscheGT3",
                "porsche9922cup" => "PorscheCup",
                "porsche963gtp" => "PorscheGTP",
                "lamborghinievogt3" => "Lambo",
                "mercedesamgevogt3" => "Merc",
                "mclaren720sgt3" => "McLaren",
                "ferrari296gt3" => "FerrariGT3",
                "ferrari499p" => "FerrariGTP",
                "chevyvettez06rgt3" => "Corvette",
                "amvantageevogt3" => "AMR",
                "dallarap217" => "Dallara",
                "cadillacvseriesrgtp" => "Cadillac",
                "acuransxevo22gt3" => "NSX",
                "astonmartinvantagev8gt3" => "Aston",
                "audi" => "Audi",
                "bentley" => "Bentley",
                "bmwz4" => "BMWZ4",
                "chevroletcorvettec8r" => "C8R",
                "corvettec8rgt3" => "C8GT3",
                "ferrari488gt3" => "Ferrari488",
                "ferrari488gte" => "FerrariGTE",
                "hondansxgt3" => "HondaNSX",
                "lexusrcf" => "Lexus",
                "mclaren570sgt3" => "McLaren570",
                "mclarenf1gtr" => "McLarenF1",
                "mercedesamggtr" => "MercGTR",
                "nissangt3" => "Nissan",
                "porsche911gt3r" => "Porsche991",
                "toyotagt300" => "Toyota",
                _ => carroOficial // Se não tiver mapeamento, usa o nome oficial
            };
        }

        public void LimparSeasonsAntigas(string pastaBase, List<string> seasonsParaApagar)
        {
            if (string.IsNullOrEmpty(pastaBase) || !Directory.Exists(pastaBase))
                throw new Exception("Pasta base inválida");

            if (seasonsParaApagar == null || seasonsParaApagar.Count == 0)
                throw new Exception("Nenhuma season selecionada para apagar");

            // Criar backup antes de deletar
            if (_config.SempreCriarBackup)
            {
                _backupManager.CriarBackupPasta(pastaBase);
            }

            foreach (var season in seasonsParaApagar)
            {
                try
                {
                    var pastasSeason = Directory.GetDirectories(pastaBase, $"*{season}*", SearchOption.AllDirectories);

                    foreach (var pasta in pastasSeason)
                    {
                        _historico.AdicionarOperacao(new OperacaoHistorico(
                            TipoOperacao.DeletarPasta, pasta, "",
                            $"Deletar pasta season: {pasta}"));

                        Directory.Delete(pasta, true);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Erro ao limpar season {season}: {ex.Message}");
                }
            }
        }
    }
}