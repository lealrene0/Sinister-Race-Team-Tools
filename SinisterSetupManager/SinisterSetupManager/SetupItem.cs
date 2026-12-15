#nullable disable
using System.IO;

namespace SinisterSetupManager
{
    public class SetupItem
    {
        public string CaminhoOriginal { get; set; }
        /// <summary>
        /// Rotulo mostrado na grade - pode vir com prefixo "[ZIP] ".
        /// NUNCA usar para montar caminho de arquivo: foi assim que surgiram
        /// arquivos chamados literalmente "[ZIP] HYMO_R.sto" em _NAO_IDENTIFICADOS.
        /// Para caminho, use Path.GetFileName(CaminhoOriginal).
        /// </summary>
        public string NomeArquivo { get; set; }
        public string Carro { get; set; } = "";
        public string Pista { get; set; } = "";
        public string Loja { get; set; } = "";
        public string Season { get; set; } = "";

        /// <summary>
        /// Semana dentro da season, quando o downloader (Track Titan e afins) guarda
        /// isso como pasta ("Week 3", "Semana 3") em vez de escrever no nome do
        /// arquivo. Formato "01".."99", vazio quando nao ha semana separada da season
        /// (o proprio Season, tipo "S04W01", ja carrega os dois juntos).
        /// </summary>
        public string Semana { get; set; } = "";

        /// <summary>
        /// Chave usada para agrupar/filtrar no detector de seasons: junta Season e
        /// Semana quando os dois existem separados, senao usa so o que tiver.
        /// </summary>
        public string SeasonSemanaChave =>
            string.IsNullOrEmpty(Semana) ? (Season ?? "") : $"{Season} W{Semana}".Trim();

        public string SetupType { get; set; } = "";
        public string Pasta { get; set; } = "";
        public string Subpasta { get; set; } = "";
        public bool IsDuplicate { get; set; }
        public string NovoNome { get; set; } = "";
        public string DestinoFinal { get; set; } = "";

        public SetupItem(string caminhoCompleto)
        {
            CaminhoOriginal = caminhoCompleto;
            NomeArquivo = Path.GetFileName(caminhoCompleto);
            NovoNome = NomeArquivo;

            try
            {
                FileInfo fi = new FileInfo(caminhoCompleto);
                if (fi.Directory != null)
                {
                    Pasta = fi.Directory.Name;
                    if (fi.Directory.Parent != null)
                    {
                        Subpasta = fi.Directory.Parent.Name;
                    }
                }
            }
            catch { }
        }
    }
}