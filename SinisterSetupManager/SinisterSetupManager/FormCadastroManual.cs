using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace SinisterSetupManager
{
    public class FormCadastroManual : Form
    {
        public string ValorSelecionado { get; private set; } = "";
        private ComboBox cmbOpcoes;
        private Button btnSalvar;

        public FormCadastroManual(string nomeArquivo, string siglaEncontrada, List<string> opcoesExistentes)
        {
            this.Text = "Cadastrar Item Desconhecido";
            this.Size = new Size(450, 220);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = Color.FromArgb(30, 30, 38);
            this.ForeColor = Color.White;

            Label lblInfo = new Label();
            lblInfo.Text = $"Arquivo: {nomeArquivo}\nSigla detectada: [{siglaEncontrada}]\nSelecione ou digite a pasta oficial correspondente:";
            lblInfo.Location = new Point(20, 20);
            lblInfo.Size = new Size(390, 50);
            this.Controls.Add(lblInfo);

            cmbOpcoes = new ComboBox();
            cmbOpcoes.Location = new Point(20, 85);
            cmbOpcoes.Size = new Size(390, 25);
            cmbOpcoes.DropDownStyle = ComboBoxStyle.DropDown; // Permite selecionar da lista ou digitar
            cmbOpcoes.BackColor = Color.FromArgb(45, 45, 55);
            cmbOpcoes.ForeColor = Color.White;

            // Popula com as opções já cadastradas no dicionário
            foreach (var opcao in opcoesExistentes)
            {
                cmbOpcoes.Items.Add(opcao);
            }
            if (opcoesExistentes.Count > 0) cmbOpcoes.SelectedIndex = 0;
            this.Controls.Add(cmbOpcoes);

            btnSalvar = new Button();
            btnSalvar.Text = "Salvar e Ensinar";
            btnSalvar.Location = new Point(280, 130);
            btnSalvar.Size = new Size(130, 32);
            btnSalvar.BackColor = Color.FromArgb(37, 99, 235);
            btnSalvar.ForeColor = Color.White;
            btnSalvar.FlatStyle = FlatStyle.Flat;
            btnSalvar.Click += (s, e) => {
                ValorSelecionado = cmbOpcoes.Text.Trim();
                this.DialogResult = DialogResult.OK;
                this.Close();
            };
            this.Controls.Add(btnSalvar);
        }
    }
}