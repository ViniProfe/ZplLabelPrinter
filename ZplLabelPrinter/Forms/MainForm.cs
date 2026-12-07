using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using ZplLabelPrinter.Helpers;
using ZplLabelPrinter.Models;
using ZplLabelPrinter.Services;

namespace ZplLabelPrinter.Forms
{
    public class MainForm : Form
    {
        private ComboBox _cbTemplates;
        private Panel _pnlCampos;
        private Button _btnImprimir, _btnConfig, _btnEditor;
        private Label _lblStatus;
        private readonly Dictionary<string, TextBox> _txtCampos = new Dictionary<string, TextBox>();
        private List<CampoPlaceholder> _camposAtuais = new List<CampoPlaceholder>();
        private TemplateModel _templateAtual;
        private readonly AppState _state;
        private bool _imprimindo = false;

        public MainForm()
        {
            _state = SettingsRepository.Carregar();
            MontarUi();
            CarregarTemplates();
        }

        private void MontarUi()
        {
            Text = "Impressora de Etiquetas ZPL";
            StartPosition = FormStartPosition.CenterScreen;
            Width = 700; Height = 620;
            MinimumSize = new Size(560, 480);
            KeyPreview = true;

            var pnlTop = new Panel { Dock = DockStyle.Top, Height = 60, Padding = new Padding(10) };
            var lblTemplate = new Label { Text = "Template:", Left = 10, Top = 20, Width = 70 };
            _cbTemplates = new ComboBox
            {
                Left = 85,
                Top = 16,
                Width = 380,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10F)
            };
            _cbTemplates.SelectedIndexChanged += (s, e) => CarregarTemplateSelecionado();

            _btnConfig = new Button { Text = "⚙ Config.", Left = 480, Top = 14, Width = 90, Height = 30 };
            _btnEditor = new Button { Text = "🔒 Editor", Left = 575, Top = 14, Width = 90, Height = 30 };
            _btnConfig.Click += (s, e) => AbrirConfig();
            _btnEditor.Click += (s, e) => AbrirEditor();

            pnlTop.Controls.AddRange(new Control[] { lblTemplate, _cbTemplates, _btnConfig, _btnEditor });

            _pnlCampos = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(15) };

            var pnlBottom = new Panel { Dock = DockStyle.Bottom, Height = 100, Padding = new Padding(10) };
            _btnImprimir = new Button
            {
                Text = "🖨 Imprimir (F5)",
                Left = 10,
                Top = 20,
                Width = 200,
                Height = 45,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold)
            };
            _btnImprimir.Click += async (s, e) => await ImprimirAsync();
            _lblStatus = new Label
            {
                Left = 230,
                Top = 30,
                Width = 450,
                Height = 30,
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.DarkGreen
            };
            pnlBottom.Controls.AddRange(new Control[] { _btnImprimir, _lblStatus });

            Controls.Add(_pnlCampos);
            Controls.Add(pnlBottom);
            Controls.Add(pnlTop);

            KeyDown += MainForm_KeyDown;
        }

        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F5 || (e.Control && e.KeyCode == Keys.P))
            {
                e.Handled = e.SuppressKeyPress = true;
                _ = ImprimirAsync();
            }
        }

        private void CarregarTemplates()
        {
            var lista = TemplateRepository.ListarTodos();
            _cbTemplates.Items.Clear();
            foreach (var t in lista) _cbTemplates.Items.Add(t);
            _cbTemplates.DisplayMember = "Nome";

            if (_cbTemplates.Items.Count == 0)
            {
                _lblStatus.Text = "⚠ Nenhum template cadastrado. Abra o Editor (🔒).";
                _lblStatus.ForeColor = Color.OrangeRed;
                _btnImprimir.Enabled = false;
                return;
            }

            int idx = 0;
            if (!string.IsNullOrEmpty(_state.UltimoTemplateId))
                for (int i = 0; i < _cbTemplates.Items.Count; i++)
                    if (((TemplateModel)_cbTemplates.Items[i]).Id == _state.UltimoTemplateId) { idx = i; break; }
            _cbTemplates.SelectedIndex = idx;
        }

        private void CarregarTemplateSelecionado()
        {
            if (!(_cbTemplates.SelectedItem is TemplateModel t)) return;
            _templateAtual = t;
            _state.UltimoTemplateId = t.Id;
            SettingsRepository.Salvar(_state);

            _pnlCampos.Controls.Clear();
            _txtCampos.Clear();
            _camposAtuais = ZplParserService.ExtrairCampos(t.CodigoZpl);

            int y = 10;
            const int labelW = 140, fieldW = 380;

            foreach (var campo in _camposAtuais.OrderBy(c => c.Ordem))
            {
                var lbl = new Label
                {
                    Text = campo.Nome + ":",
                    Left = 15,
                    Top = y + 4,
                    Width = labelW,
                    Font = new Font("Segoe UI", 11F, FontStyle.Bold)
                };
                var txt = new TextBox
                {
                    Left = 15 + labelW,
                    Top = y,
                    Width = fieldW,
                    Height = 30,
                    Font = new Font("Consolas", 12F),
                    Tag = campo.Nome
                };
                txt.KeyDown += Txt_KeyDown;
                _pnlCampos.Controls.Add(lbl);
                _pnlCampos.Controls.Add(txt);
                _txtCampos[campo.Nome] = txt;
                y += 42;
            }

            if (_txtCampos.Count > 0)
                _txtCampos[_camposAtuais.OrderBy(c => c.Ordem).First().Nome].Focus();

            _btnImprimir.Enabled = _txtCampos.Count > 0;
            AtualizarStatus("Pronto. Escaneie ou digite os campos.");
        }

        /// <summary>Trata Enter para avançar/imprimir. Tab continua funcionando naturalmente.</summary>
        private void Txt_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;
            e.Handled = e.SuppressKeyPress = true; // evita "ding"

            var txt = (TextBox)sender;
            string nomeCampo = txt.Tag as string;
            var lista = _camposAtuais.OrderBy(c => c.Ordem).ToList();
            int idx = lista.FindIndex(c => c.Nome == nomeCampo);

            if (idx >= 0 && idx < lista.Count - 1)
            {
                var proximo = lista[idx + 1].Nome;
                if (_txtCampos.TryGetValue(proximo, out var txtProx))
                { txtProx.Focus(); txtProx.SelectAll(); }
            }
            else
            {
                _ = ImprimirAsync(); // último campo: dispara
            }
        }

        private async Task ImprimirAsync()
        {
            if (_imprimindo) return;
            if (_templateAtual == null)
            { MessageBox.Show(this, "Selecione um template.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

            var valores = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var campo in _camposAtuais)
            {
                string valor = InputSanitizer.Limpar(_txtCampos[campo.Nome].Text);
                if (campo.Obrigatorio && string.IsNullOrEmpty(valor))
                {
                    MessageBox.Show(this, $"O campo '{campo.Nome}' é obrigatório.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    _txtCampos[campo.Nome].Focus(); return;
                }
                valores[campo.Nome] = valor;
            }

            string zplFinal;
            try { zplFinal = ZplParserService.Substituir(_templateAtual.CodigoZpl, valores); }
            catch (Exception ex)
            {
                LogService.Erro("Erro gerando ZPL", ex);
                MessageBox.Show(this, "Erro ao gerar ZPL: " + ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            _imprimindo = true;
            _btnImprimir.Enabled = false;
            AtualizarStatus("Enviando etiqueta...", Color.DarkOrange);

            try
            {
                await PrinterService.EnviarAsync(_state.Impressora, zplFinal);
                AtualizarStatus($"✅ Impresso {DateTime.Now:HH:mm:ss}", Color.DarkGreen);
                foreach (var t in _txtCampos.Values) t.Clear();
                if (_txtCampos.Count > 0)
                    _txtCampos[_camposAtuais.OrderBy(c => c.Ordem).First().Nome].Focus();
            }
            catch (Exception ex)
            {
                LogService.Erro("Falha na impressão", ex);
                AtualizarStatus("❌ " + ex.Message, Color.DarkRed);
                MessageBox.Show(this, "Falha ao imprimir:\n\n" + ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _imprimindo = false;
                _btnImprimir.Enabled = _txtCampos.Count > 0;
            }
        }

        private void AtualizarStatus(string txt, Color? cor = null)
        {
            _lblStatus.Text = txt;
            _lblStatus.ForeColor = cor ?? Color.DarkGreen;
        }

        private void AbrirConfig()
        {
            using (var f = new PrinterConfigForm(_state.Impressora))
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                {
                    _state.Impressora = f.Settings;
                    SettingsRepository.Salvar(_state);
                    AtualizarStatus("Configuração salva.");
                }
            }
        }

        private void AbrirEditor()
        {
            using (var pwd = new PasswordPromptForm())
                if (pwd.ShowDialog(this) != DialogResult.OK) return;

            using (var editor = new TemplateEditorForm())
                editor.ShowDialog(this);
            CarregarTemplates();
        }
    }
}