#nullable disable
using System;
using System.IO;
using System.Text;

namespace SinisterSetupManager
{
    /// <summary>
    /// Ultimo recurso de deteccao: olha DENTRO do arquivo .sto.
    ///
    /// O .sto tem um cabecalho legivel antes dos dados binarios. Em vez de depender
    /// do formato exato (que muda entre versoes do iRacing), extraimos todas as
    /// sequencias de texto imprimivel e jogamos no motor de deteccao. Se o nome da
    /// pista estiver escrito ali em algum lugar, ele acha. Se nao estiver, nao acha
    /// nada e o arquivo segue para o cadastro manual - nao inventa.
    /// </summary>
    public static class LeitorSetupSto
    {
        /// <summary>Quanto do arquivo vale a pena ler (o cabecalho fica no comeco).</summary>
        public const int BytesLidos = 64 * 1024;

        public static string ExtrairTexto(string caminho, int maxBytes = BytesLidos)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(caminho) || !File.Exists(caminho)) return "";

                byte[] buffer;
                using (var fs = new FileStream(caminho, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    int tamanho = (int)Math.Min(fs.Length, maxBytes);
                    buffer = new byte[tamanho];
                    int lidos = 0;
                    while (lidos < tamanho)
                    {
                        int n = fs.Read(buffer, lidos, tamanho - lidos);
                        if (n <= 0) break;
                        lidos += n;
                    }
                    if (lidos < tamanho) Array.Resize(ref buffer, lidos);
                }

                return ExtrairSequencias(buffer);
            }
            catch
            {
                return "";
            }
        }

        /// <summary>
        /// Sequencias de 4+ caracteres imprimiveis viram tokens separados por espaco.
        /// </summary>
        private static string ExtrairSequencias(byte[] dados, int minimo = 4)
        {
            var saida = new StringBuilder();
            var atual = new StringBuilder();

            void Fechar()
            {
                if (atual.Length >= minimo)
                {
                    if (saida.Length > 0) saida.Append(' ');
                    saida.Append(atual);
                }
                atual.Clear();
            }

            foreach (byte b in dados)
            {
                // ASCII imprimivel, sem espaco (espaco tambem separa)
                if (b > 32 && b < 127) atual.Append((char)b);
                else Fechar();
            }

            Fechar();
            return saida.ToString();
        }
    }
}
