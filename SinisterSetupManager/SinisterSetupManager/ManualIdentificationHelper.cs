#nullable disable
using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace SinisterSetupManager
{
    public class ManualIdentificationHelper
    {
        private DetectionCatalog _catalog;

        public ManualIdentificationHelper()
        {
            _catalog = new DetectionCatalog();
        }

        public (string carro, string pista) MostrarDialogoIdentificacao(string nomeArquivo, string caminhoAtual)
        {
            var form = new Form
            {
                Text = "Identificar Setup Não Reconhecido",
                Size = new System.Drawing.Size(500, 400),
                StartPosition = FormStartPosition.CenterParent,
                BackColor = System.Drawing.Color.FromArgb(40, 40, 40),
                ForeColor = System.Drawing.Color.White
            };

            // Informações do arquivo
            var lblInfo = new Label
            {
                Text = $"Arquivo: {nomeArquivo}\nCaminho: {caminhoAtual}",
                Location = new System.Drawing.Point(20, 20),
                Size = new System.Drawing.Size(440, 50),
                ForeColor = System.Drawing.Color.Cyan
            };

            // Dropdown de carros
            var lblCarro = new Label
            {
                Text = "Selecione o Carro:",
                Location = new System.Drawing.Point(20, 90),
                AutoSize = true,
                ForeColor = System.Drawing.Color.White
            };

            var cmbCarros = new ComboBox
            {
                Location = new System.Drawing.Point(20, 115),
                Size = new System.Drawing.Size(440, 30),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = System.Drawing.Color.FromArgb(60, 60, 60),
                ForeColor = System.Drawing.Color.White
            };

            // Adicionar carros ordenados
            var carrosOrdenados = new List<string>(_catalog.CarrosMap.Keys);
            carrosOrdenados.Sort();
            foreach (var carro in carrosOrdenados)
            {
                cmbCarros.Items.Add(carro);
            }

            // Dropdown de pistas
            var lblPista = new Label
            {
                Text = "Selecione a Pista:",
                Location = new System.Drawing.Point(20, 160),
                AutoSize = true,
                ForeColor = System.Drawing.Color.White
            };

            var cmbPistas = new ComboBox
            {
                Location = new System.Drawing.Point(20, 185),
                Size = new System.Drawing.Size(440, 30),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = System.Drawing.Color.FromArgb(60, 60, 60),
                ForeColor = System.Drawing.Color.White
            };

            // Adicionar pistas ordenadas
            var pistasOrdenadas = new List<string>(_catalog.PistasMap.Keys);
            pistasOrdenadas.Sort();
            foreach (var pista in pistasOrdenadas)
            {
                cmbPistas.Items.Add(pista);
            }

            // Checkbox para salvar aprendizado
            var chkSalvar = new CheckBox
            {
                Text = "Salvar esta identificação para futuros scans",
                Location = new System.Drawing.Point(20, 230),
                AutoSize = true,
                Checked = true,
                ForeColor = System.Drawing.Color.LightGreen
            };

            // Botões
            var btnOK = new Button
            {
                Text = "OK",
                Location = new System.Drawing.Point(20, 280),
                Size = new System.Drawing.Size(100, 35),
                BackColor = System.Drawing.Color.FromArgb(60, 60, 60),
                ForeColor = System.Drawing.Color.White,
                DialogResult = DialogResult.OK
            };

            var btnCancelar = new Button
            {
                Text = "Cancelar",
                Location = new System.Drawing.Point(140, 280),
                Size = new System.Drawing.Size(100, 35),
                BackColor = System.Drawing.Color.FromArgb(60, 60, 60),
                ForeColor = System.Drawing.Color.White,
                DialogResult = DialogResult.Cancel
            };

            var btnPular = new Button
            {
                Text = "Pular este arquivo",
                Location = new System.Drawing.Point(260, 280),
                Size = new System.Drawing.Size(120, 35),
                BackColor = System.Drawing.Color.FromArgb(60, 60, 60),
                ForeColor = System.Drawing.Color.White,
                DialogResult = DialogResult.Ignore
            };

            form.Controls.AddRange(new Control[] { lblInfo, lblCarro, cmbCarros, lblPista, cmbPistas, chkSalvar, btnOK, btnCancelar, btnPular });

            // Tentar sugerir carro/pista baseado no nome do arquivo
            SugerirAutomaticamente(nomeArquivo, cmbCarros, cmbPistas);

            var resultado = form.ShowDialog();

            if (resultado == DialogResult.OK)
            {
                string carroSelecionado = cmbCarros.SelectedItem?.ToString();
                string pistaSelecionada = cmbPistas.SelectedItem?.ToString();

                if (chkSalvar.Checked && !string.IsNullOrEmpty(carroSelecionado))
                {
                    // Salvar no aprendizado usando método existente
                    var aprendizado = new AprendizadoAutomatico();
                    aprendizado.RegistrarCarroAprendido(carroSelecionado, nomeArquivo);
                }

                if (chkSalvar.Checked && !string.IsNullOrEmpty(pistaSelecionada))
                {
                    // Salvar no aprendizado usando método existente
                    var aprendizado = new AprendizadoAutomatico();
                    aprendizado.RegistrarPistaAprendida(pistaSelecionada, nomeArquivo);
                }

                return (carroSelecionado, pistaSelecionada);
            }
            else if (resultado == DialogResult.Ignore)
            {
                return (null, null); // Pular
            }
            else
            {
                return (null, null); // Cancelar
            }
        }

        private void SugerirAutomaticamente(string nomeArquivo, ComboBox cmbCarros, ComboBox cmbPistas)
        {
            string nomeLimpo = System.IO.Path.GetFileNameWithoutExtension(nomeArquivo);
            string[] partes = nomeLimpo.Split(new char[] { '_', '-', ' ' }, StringSplitOptions.RemoveEmptyEntries);

            // Tentar sugerir carro
            foreach (var parte in partes)
            {
                foreach (var carro in _catalog.CarrosMap.Keys)
                {
                    if (parte.Equals(carro, StringComparison.OrdinalIgnoreCase) ||
                        parte.Contains(carro) ||
                        carro.Contains(parte))
                    {
                        cmbCarros.SelectedItem = carro;
                        break;
                    }
                }
                if (cmbCarros.SelectedItem != null) break;
            }

            // Tentar sugerir pista
            foreach (var parte in partes)
            {
                foreach (var pista in _catalog.PistasMap.Keys)
                {
                    if (parte.Equals(pista, StringComparison.OrdinalIgnoreCase) ||
                        parte.Contains(pista) ||
                        pista.Contains(parte))
                    {
                        cmbPistas.SelectedItem = pista;
                        break;
                    }
                }
                if (cmbPistas.SelectedItem != null) break;
            }
        }
    }
}