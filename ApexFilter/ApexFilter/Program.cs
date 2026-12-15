using System;
using System.Threading;
using System.Windows.Forms;

namespace ApexFilter
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            // Trava de instância única: evita duas cópias do app brigando pelo mesmo idVjoy
            using var mutex = new Mutex(true, "ApexFilter_SingleInstance_Sinister", out bool isNovaInstancia);

            if (!isNovaInstancia)
            {
                MessageBox.Show("O ApexFilter já está rodando (verifique a bandeja do sistema).",
                    "Sinister Filter", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // Configurações modernas para o Windows Forms
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Inicia o nosso formulário personalizado
            Application.Run(new ApexForm());
        }
    }
}
