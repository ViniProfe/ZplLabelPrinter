using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO; // Necessário para ler a imagem
using System.Linq;
using System.Text.RegularExpressions;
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
        private SplitContainer _splitCentral;
        private Panel _pnlCampos, _pnlTopo, _pnlRodape;
        private PictureBox _picTemplate;
        private Button _btnImprimir, _btnConfig, _btnEditor, _btnAmpliar;
        private Label _lblStatus;
        private readonly ToolTip _dica = new ToolTip();
        private readonly Dictionary<string, TextBox> _txtCampos = new Dictionary<string, TextBox>();
        private List<CampoPlaceholder> _camposAtuais = new List<CampoPlaceholder>();
        private TemplateModel _templateAtual;
        private readonly AppState _state;
        private bool _imprimindo = false;

        public MainForm()
        {
            _state = SettingsRepository.Carregar();
            Theme.Claro = _state.TemaClaro; // antes de montar a tela
            MontarUi();
            AplicarTema();
            CarregarTemplates();
        }

        private void AplicarTema()
        {
            Theme.Aplicar(this);
            Theme.Primario(_btnImprimir);
            _pnlTopo.BackColor = _pnlRodape.BackColor = Theme.Barra;
            _lblStatus.ForeColor = Theme.Sucesso;
        }

        private void MontarUi()
        {
            Text = "Impressora de Etiquetas ZPL";
            StartPosition = FormStartPosition.CenterScreen;
            Width = 950; Height = 650; // Mais largo para caber a imagem
            MinimumSize = new Size(700, 500);
            KeyPreview = true;

            var pnlTop = new TableLayoutPanel { Dock = DockStyle.Top, Height = 60, ColumnCount = 4, RowCount = 1, Padding = new Padding(10, 12, 10, 0) };
            pnlTop.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            pnlTop.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            pnlTop.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            pnlTop.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var lblTemplate = new Label { Text = "Template:", AutoSize = true, Anchor = AnchorStyles.Left };
            _cbTemplates = new ComboBox
            {
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10F)
            };
            _cbTemplates.SelectedIndexChanged += (s, e) => CarregarTemplateSelecionado();

            _btnConfig = new Button { Text = "Configurar", Width = 90, Height = 30 };
            _btnEditor = new Button { Text = "Editor", Width = 90, Height = 30 };

            _btnConfig.Click += (s, e) => AbrirConfig();
            _btnEditor.Click += (s, e) => AbrirEditor();

            _pnlTopo = pnlTop;
            pnlTop.Controls.Add(lblTemplate, 0, 0);
            pnlTop.Controls.Add(_cbTemplates, 1, 0);
            pnlTop.Controls.Add(_btnConfig, 2, 0);
            pnlTop.Controls.Add(_btnEditor, 3, 0);

            // Área Central Dividida (Campos vs Imagem)
            // Os dois lados crescem na proporção da janela
            _splitCentral = new SplitContainer
            {
                Dock = DockStyle.Fill,
                SplitterWidth = 6
            };

            _pnlCampos = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(15), BackColor = Color.FromArgb(250, 250, 250) };

            _picTemplate = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                Cursor = Cursors.Hand
            };
            _picTemplate.Click += (s, e) => AmpliarImagem();
            // Adiciona um padding na imagem para não colar na borda
            var pnlImgContainer = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
            _btnAmpliar = new Button { Text = "Ampliar imagem", Dock = DockStyle.Bottom, Height = 35, Enabled = false };
            _btnAmpliar.Click += (s, e) => AmpliarImagem();
            pnlImgContainer.Controls.Add(_picTemplate);
            pnlImgContainer.Controls.Add(_btnAmpliar);

            _splitCentral.Panel1.Controls.Add(_pnlCampos);
            _splitCentral.Panel2.Controls.Add(pnlImgContainer);
            // Títulos dos painéis (adicionados depois para ficarem no topo)
            _splitCentral.Panel1.Controls.Add(Theme.Titulo("Dados da etiqueta"));
            _splitCentral.Panel2.Controls.Add(Theme.Titulo("Modelo de exemplo"));

            var pnlBottom = new Panel { Dock = DockStyle.Bottom, Height = 100, Padding = new Padding(10) };
            _btnImprimir = new Button
            {
                Text = "Imprimir  (F5)",
                Left = 10,
                Top = 20,
                Width = 200,
                Height = 45,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold)
            };
            _pnlRodape = pnlBottom;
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
            _lblStatus.AutoEllipsis = true;
            pnlBottom.Layout += (s, e) => _lblStatus.Width = Math.Max(0, pnlBottom.ClientSize.Width - _lblStatus.Left - 10);

            Controls.Add(_splitCentral);
            Controls.Add(pnlBottom);
            Controls.Add(pnlTop);

            KeyDown += MainForm_KeyDown;

            // 60% para os campos, 40% para a imagem (a divisória pode ser arrastada)
            Load += (s, e) => _splitCentral.SplitterDistance = (int)(_splitCentral.Width * 0.6);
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
                _lblStatus.Text = "⚠ Nenhum template cadastrado. Abra o Editor.";
                _lblStatus.ForeColor = Theme.Alerta;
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

            _camposAtuais = ZplParserService.ExtrairCampos(t.CodigoZpl);
            AplicarOrdemSalva(_camposAtuais, t.OrdemCampos);

            CarregarImagem(t.ImagemPreview);
            MontarCampos(null, null);

            _btnImprimir.Enabled = _txtCampos.Count > 0;
            AtualizarStatus("Pronto. Escaneie ou digite os campos.");
        }

        /// <summary>Monta a linha de cada campo: nome, caixa de texto e botões ▲ ▼ para mudar a ordem.</summary>
        private void MontarCampos(Dictionary<string, string> valores, string focar)
        {
            _pnlCampos.SuspendLayout();
            foreach (Control c in _pnlCampos.Controls.Cast<Control>().ToList()) c.Dispose();
            _pnlCampos.Controls.Clear();
            _txtCampos.Clear();

            var lista = _camposAtuais.OrderBy(c => c.Ordem).ToList();

            var tabela = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 3 };
            tabela.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tabela.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tabela.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            for (int i = 0; i < lista.Count; i++)
            {
                var campo = lista[i];
                string nome = campo.Nome;

                var lbl = new Label
                {
                    Text = nome + ":",
                    AutoSize = true,
                    Anchor = AnchorStyles.Left,
                    Font = new Font("Segoe UI", 11F, FontStyle.Bold)
                };
                var txt = new TextBox
                {
                    Anchor = AnchorStyles.Left | AnchorStyles.Right,
                    Margin = new Padding(8, 6, 3, 6),
                    Font = new Font("Consolas", 12F),
                    Tag = nome
                };
                if (valores != null && valores.TryGetValue(nome, out string antigo)) txt.Text = antigo;
                txt.KeyDown += Txt_KeyDown;

                // Campo MAC: letras sempre maiúsculas e só aceita 0-9, A-F e ":"
                if (nome == "MAC")
                {
                    txt.CharacterCasing = CharacterCasing.Upper; // minúsculas viram maiúsculas na hora
                    txt.MaxLength = 17;                          // 12 caracteres + até 5 ":"
                    txt.KeyPress += (s, e) =>
                    {
                        if (!char.IsControl(e.KeyChar) && !Uri.IsHexDigit(e.KeyChar) && e.KeyChar != ':')
                            e.Handled = true;
                    };
                }

                // TabStop = false: os botões não atrapalham o Tab/Enter do leitor de código de barras
                var btnCima = new Button { Text = "▲", Width = 30, Height = 28, Margin = new Padding(2, 4, 2, 4), TabStop = false, Enabled = i > 0 };
                var btnBaixo = new Button { Text = "▼", Width = 30, Height = 28, Margin = new Padding(2, 4, 3, 4), TabStop = false, Enabled = i < lista.Count - 1 };
                btnCima.Click += (s, e) => MoverCampo(nome, -1);
                btnBaixo.Click += (s, e) => MoverCampo(nome, +1);
                _dica.SetToolTip(btnCima, "Mover para cima");
                _dica.SetToolTip(btnBaixo, "Mover para baixo");
                var botoes = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0), Anchor = AnchorStyles.Left };
                botoes.Controls.Add(btnCima);
                botoes.Controls.Add(btnBaixo);

                tabela.Controls.Add(lbl);
                tabela.Controls.Add(txt);
                tabela.Controls.Add(botoes);
                _txtCampos[nome] = txt;
            }
            Theme.AplicarControles(tabela);
            _pnlCampos.Controls.Add(tabela);
            _pnlCampos.ResumeLayout(true);

            if (_txtCampos.Count > 0)
            {
                string alvo = (focar != null && _txtCampos.ContainsKey(focar)) ? focar : lista[0].Nome;
                _txtCampos[alvo].Focus();
            }
        }

        private void MoverCampo(string nome, int direcao)
        {
            var lista = _camposAtuais.OrderBy(c => c.Ordem).ToList();
            int i = lista.FindIndex(c => c.Nome == nome);
            int j = i + direcao;
            if (i < 0 || j < 0 || j >= lista.Count) return;

            var tmp = lista[i]; lista[i] = lista[j]; lista[j] = tmp;
            for (int k = 0; k < lista.Count; k++) lista[k].Ordem = k + 1;
            _camposAtuais = lista;

            // guarda a ordem no template, para continuar assim na próxima vez
            if (_templateAtual != null)
            {
                try
                {
                    _templateAtual.OrdemCampos = lista.Select(c => c.Nome).ToList();
                    TemplateRepository.Salvar(_templateAtual);
                }
                catch (Exception ex) { LogService.Erro("Erro salvando a ordem dos campos", ex); }
            }

            // refaz a lista mantendo o que já foi digitado
            var valores = _txtCampos.ToDictionary(p => p.Key, p => p.Value.Text);
            MontarCampos(valores, nome);
        }

        /// <summary>Aplica a ordem salva; campos novos (que não estavam salvos) vão para o fim.</summary>
        private static void AplicarOrdemSalva(List<CampoPlaceholder> campos, List<string> salva)
        {
            if (salva == null || salva.Count == 0) return;
            var usados = new HashSet<string>();
            int pos = 1;
            foreach (string nome in salva)
            {
                var c = campos.FirstOrDefault(x => x.Nome == nome);
                if (c != null && usados.Add(nome)) c.Ordem = pos++;
            }
            foreach (var c in campos.Where(x => !usados.Contains(x.Nome)).OrderBy(x => x.Ordem).ToList())
                c.Ordem = pos++;
        }

        private void CarregarImagem(string base64)
        {
            var anterior = _picTemplate.Image;
            _picTemplate.Image = null;
            anterior?.Dispose();
            _btnAmpliar.Enabled = false;

            if (string.IsNullOrEmpty(base64)) return;

            try
            {
                byte[] imgBytes = Convert.FromBase64String(base64);
                using (var ms = new MemoryStream(imgBytes))
                using (var original = Image.FromStream(ms))
                {
                    _picTemplate.Image = new Bitmap(original); // cópia que não depende do stream
                    _btnAmpliar.Enabled = true;
                }
            }
            catch (Exception ex)
            {
                LogService.Erro("Erro carregando imagem do template", ex);
            }
        }

        private void AmpliarImagem()
        {
            var imagem = _picTemplate.Image;
            if (imagem == null) return;

            using (var janela = new Form
            {
                Text = "Visualização da etiqueta",
                StartPosition = FormStartPosition.CenterParent,
                WindowState = FormWindowState.Maximized,
                ShowInTaskbar = false
            })
            {
                var pic = new PictureBox { Image = imagem, Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom };
                pic.Click += (s, e) => janela.Close(); // clicar na imagem também fecha
                var btnFechar = new Button { Text = "Fechar", Dock = DockStyle.Bottom, Height = 40 };
                btnFechar.Click += (s, e) => janela.Close();

                janela.Controls.Add(pic);
                janela.Controls.Add(btnFechar);
                janela.CancelButton = btnFechar; // Esc também fecha
                Theme.Aplicar(janela);
                Theme.Primario(btnFechar); // depois do tema, senão volta a ficar cinza

                janela.ShowDialog(this);
            }
        }

        private void Txt_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;
            e.Handled = e.SuppressKeyPress = true;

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
                _ = ImprimirAsync();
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

                // Campo MAC: exatamente 12 caracteres hexadecimais (0-9 e A-F), ignorando os ":"
                if (campo.Nome == "MAC")
                {
                    string semDoisPontos = valor.Replace(":", "");
                    if (!Regex.IsMatch(semDoisPontos, "^[0-9A-F]{12}$"))
                    {
                        MessageBox.Show(this,
                            "O campo 'MAC' deve ter exatamente 12 caracteres (0-9 e A-F), exceto \":\".\n\n" +
                            $"Informado: {valor}  ({semDoisPontos.Length} caracteres)",
                            "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        _txtCampos[campo.Nome].Focus();
                        _txtCampos[campo.Nome].SelectAll();
                        return;
                    }
                }

                valores[campo.Nome] = valor;
            }

            string zplFinal;
            try
            {
                zplFinal = ZplParserService.Substituir(_templateAtual.CodigoZpl, valores);
                zplFinal = ZplParserService.AplicarAjuste(zplFinal, _state.Impressora); // margens da impressora
            }
            catch (Exception ex)
            {
                LogService.Erro("Erro gerando ZPL", ex);
                MessageBox.Show(this, "Erro ao gerar ZPL: " + ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Confirmação final: o operador confere os dados antes de imprimir
            string resumo = string.Join("\n", _camposAtuais.OrderBy(c => c.Ordem)
                                                           .Select(c => $"{c.Nome}: {valores[c.Nome]}"));
            var confirmar = MessageBox.Show(this,
                "Confira os dados antes da impressão:\n\n" + resumo,
                "Confirmar impressão",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (confirmar != DialogResult.Yes)
            {
                AtualizarStatus("Impressão cancelada. Revise os dados.", Theme.Alerta);
                return;
            }

            _imprimindo = true;
            _btnImprimir.Enabled = false;
            AtualizarStatus("Enviando etiqueta...", Theme.Alerta);

            try
            {
                await PrinterService.EnviarAsync(_state.Impressora, zplFinal);
                AtualizarStatus($"✅ Impresso {DateTime.Now:HH:mm:ss}", Theme.Sucesso);
                foreach (var t in _txtCampos.Values) t.Clear();
                if (_txtCampos.Count > 0)
                    _txtCampos[_camposAtuais.OrderBy(c => c.Ordem).First().Nome].Focus();
            }
            catch (Exception ex)
            {
                LogService.Erro("Falha na impressão", ex);
                AtualizarStatus("❌ " + ex.Message, Theme.Erro);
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
            _lblStatus.ForeColor = cor ?? Theme.Sucesso;
        }

        private void AbrirConfig()
        {
            using (var f = new PrinterConfigForm(_state.Impressora, _state.TemaClaro))
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                {
                    _state.Impressora = f.Settings;
                    _state.TemaClaro = f.TemaClaro;
                    SettingsRepository.Salvar(_state);
                    Theme.Claro = f.TemaClaro;
                    AplicarTema(); // troca na hora, sem reiniciar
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