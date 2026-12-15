#nullable disable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace SinisterSetupManager
{
    public class AmbiguityResolver
    {
        private Dictionary<string, List<string>> _ambiguousTerms;

        public AmbiguityResolver()
        {
            InitializeAmbiguousTerms();
        }

        private void InitializeAmbiguousTerms()
        {
            _ambiguousTerms = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase)
            {
                // Termos ambíguos que podem se referir a múltiplos carros
                { "MGT3", new List<string> { "fordmustanggt3", "mercedesamgevogt3", "mclaren720sgt3" } },
                { "Mustang", new List<string> { "fordmustanggt3", "fordmustanggt4" } },
                { "Merc", new List<string> { "mercedesamgevogt3", "mercedesamggt4", "mercedesw12", "mercedesw13" } },
                { "Porsche", new List<string> { "porsche992rgt3", "porsche963gtp", "porsche919", "porsche718gt4", "porsche9922cup" } },
                { "BMW", new List<string> { "bmwm4gt3", "bmwlmdh", "bmwm4gt4", "bmwm8gte" } },
                { "Ferrari", new List<string> { "ferrari296gt3", "ferrari499p", "ferrari488gte", "ferrari296challenge" } },
                { "Audi", new List<string> { "audir8lmsevo2gt3", "audir18", "audirs3lms" } },
                { "Lambo", new List<string> { "lamborghinievogt3", "lamborghinievogt3evo" } },
                { "Aston", new List<string> { "amvantageevogt3", "amvantagegt4" } },
                { "Corvette", new List<string> { "chevyvettez06rgt3", "c8rvettegte", "c6r" } },
                { "Honda", new List<string> { "hondacivictyper", "acuransxevo22gt3" } },
                { "Toyota", new List<string> { "toyotagr86", "supercars\\holden2019" } },
                { "Ford", new List<string> { "fordmustanggt3", "fordgt2017", "fordmustanggt4" } },
                { "McLaren", new List<string> { "mclaren720sgt3", "mclaren570sgt4", "mclarenmp430" } },
                { "Cupra", new List<string> { "porsche9922cup", "porsche718gt4" } },
                { "GT3", new List<string> { "bmwm4gt3", "ferrari296gt3", "porsche992rgt3", "lamborghinievogt3", "mercedesamgevogt3", "chevyvettez06rgt3", "fordmustanggt3", "mclaren720sgt3", "amvantageevogt3", "acuransxevo22gt3", "audir8lmsevo2gt3" } },
                { "GTE", new List<string> { "bmwm8gte", "fordgt2017", "porsche991rsr", "c8rvettegte", "ferrari488gte" } },
                { "GTP", new List<string> { "cadillacvseriesgtp", "porsche963gtp", "bmwlmdh", "ferrari499p", "acuraarx06gtp", "nissangtpzxt" } },
                { "GT4", new List<string> { "bmwm4gt4", "porsche718gt4", "mercedesamggt4", "fordmustanggt4", "amvantagegt4", "mclaren570sgt4" } }
            };
        }

        // Verifica se um termo é ambíguo
        public bool IsAmbiguous(string term)
        {
            string normalized = FuzzyMatcher.NormalizeText(term);
            return _ambiguousTerms.ContainsKey(normalized);
        }

        // Obtém as possíveis correspondências para um termo ambíguo
        public List<string> GetPossibleMatches(string term)
        {
            string normalized = FuzzyMatcher.NormalizeText(term);
            if (_ambiguousTerms.ContainsKey(normalized))
            {
                return new List<string>(_ambiguousTerms[normalized]);
            }
            return new List<string>();
        }

        // Diálogo para resolver ambiguidade
        public string ResolveAmbiguity(string term, List<string> possibleMatches, string idioma = "PT")
        {
            using (Form dlg = new Form())
            {
                dlg.Text = idioma == "EN" ? $"Resolve Ambiguity: {term}" : $"Resolver Ambiguidade: {term}";
                dlg.Size = new Size(500, 300);
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.BackColor = Color.FromArgb(30, 30, 38);
                dlg.ForeColor = Color.White;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;

                Label lblInfo = new Label
                {
                    Text = idioma == "EN"
                        ? $"The term '{term}' is ambiguous and could refer to multiple cars. Please select the correct one:"
                        : $"O termo '{term}' é ambíguo e pode se referir a múltiplos carros. Selecione o correto:",
                    Location = new Point(20, 20),
                    Size = new Size(440, 40),
                    ForeColor = Color.White
                };

                ComboBox cmbOptions = new ComboBox
                {
                    Location = new Point(20, 70),
                    Size = new Size(440, 25),
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    BackColor = Color.FromArgb(40, 40, 40),
                    ForeColor = Color.White
                };

                foreach (var match in possibleMatches)
                {
                    cmbOptions.Items.Add(match);
                }
                if (cmbOptions.Items.Count > 0) cmbOptions.SelectedIndex = 0;

                CheckBox chkAlwaysThis = new CheckBox
                {
                    Text = idioma == "EN" ? "Always use this choice for this term" : "Sempre usar esta escolha para este termo",
                    Location = new Point(20, 110),
                    AutoSize = true,
                    Checked = true,
                    ForeColor = Color.White
                };

                Button btnConfirm = new Button
                {
                    Text = idioma == "EN" ? "Confirm" : "Confirmar",
                    Location = new Point(300, 150),
                    Size = new Size(160, 35),
                    BackColor = Color.FromArgb(37, 99, 235),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat
                };

                string selectedCar = null;
                bool alwaysUse = true;

                btnConfirm.Click += (s, e) =>
                {
                    if (cmbOptions.SelectedItem != null)
                    {
                        selectedCar = cmbOptions.SelectedItem.ToString();
                        alwaysUse = chkAlwaysThis.Checked;
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                };

                dlg.Controls.AddRange(new Control[] { lblInfo, cmbOptions, chkAlwaysThis, btnConfirm });

                if (dlg.ShowDialog() == DialogResult.OK && !string.IsNullOrEmpty(selectedCar))
                {
                    if (alwaysUse)
                    {
                        // Salva a associação permanente
                        string normalized = FuzzyMatcher.NormalizeText(term);
                        if (!_ambiguousTerms.ContainsKey(normalized))
                        {
                            _ambiguousTerms[normalized] = new List<string> { selectedCar };
                        }
                        else
                        {
                            _ambiguousTerms[normalized] = new List<string> { selectedCar };
                        }
                    }

                    return selectedCar;
                }
            }

            return null;
        }

        // Adiciona nova regra de ambiguidade
        public void AddAmbiguityRule(string term, string correctCar)
        {
            string normalized = FuzzyMatcher.NormalizeText(term);
            _ambiguousTerms[normalized] = new List<string> { correctCar };
        }

        // Remove regra de ambiguidade (volta a ser ambíguo)
        public void RemoveAmbiguityRule(string term)
        {
            string normalized = FuzzyMatcher.NormalizeText(term);
            if (_ambiguousTerms.ContainsKey(normalized))
            {
                _ambiguousTerms.Remove(normalized);
            }
        }
    }
}