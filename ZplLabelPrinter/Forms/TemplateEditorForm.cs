using ZplLabelPrinter.Helpers;
using System;
using System.Drawing;
using System.IO; // Necessário para ler arquivos de imagem
using System.Linq;
using System.Windows.Forms;
using ZplLabelPrinter.Models;
using ZplLabelPrinter.Services;

namespace ZplLabelPrinter.Forms
{
    public class TemplateEditorForm : Form
    {
        private ListBox _lstTemplates;
        private TextBox _txtNome, _txtZpl;
        private Label _lblCampos;
        private PictureBox _picPreview;
        private Button _btnAnexarImg;
        private TemplateModel _templateAtual;

        public TemplateEditorForm()
        {
            MontarUi();
            RecarregarLista();
        }

        private void MontarUi()
        {
            Text = "Editor de Templates ZPL";
            StartPosition = FormStartPosition.CenterParent;
            Width = 1100; Height = 700; // Aumentei um pouco para caber a imagem
            MinimumSize = new Size(800, 500);

            var split = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 220, FixedPanel = FixedPanel.Panel1 };

            // === Painel esquerdo (Lista) ===
            var pnlEsq = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
            var lblLista = new Label { Text = "Templates salvos:", Dock = DockStyle.Top, Height = 22, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
            _lstTemplates = new ListBox { Dock = DockStyle.Fill };
            _lstTemplates.SelectedIndexChanged += (s, e) => CarregarSelecionado();

            var flowBtns = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 90, Padding = new Padding(0, 6, 0, 0) };
            var btnNovo = new Button { Text = "Novo", Width = 100, Height = 30 };
            var btnDuplicar = new Button { Text = "Duplicar", Width = 100, Height = 30 };
            var btnExcluir = new Button { Text = "Excluir", Width = 100, Height = 30 };
            var btnImportar = new Button { Text = "Importar .zpl", Width = 100, Height = 30 };
            btnNovo.Click += (s, e) => Novo();
            btnDuplicar.Click += (s, e) => Duplicar();
            btnExcluir.Click += (s, e) => Excluir();
            btnImportar.Click += (s, e) => ImportarArquivo();
            flowBtns.Controls.AddRange(new Control[] { btnNovo, btnDuplicar, btnExcluir, btnImportar });

            pnlEsq.Controls.Add(_lstTemplates);
            pnlEsq.Controls.Add(flowBtns);
            pnlEsq.Controls.Add(lblLista);

            // === Painel direito (Editor e Imagem) ===
            var pnlDir = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };

            var lblNome = new Label { Text = "Nome do template:", Dock = DockStyle.Top, Height = 22 };
            _txtNome = new TextBox { Dock = DockStyle.Top, Height = 26, Font = new Font("Segoe UI", 10F) };

            var lblZpl = new Label { Text = "Código ZPL (use {{CAMPO}} para variáveis):", Dock = DockStyle.Top, Height = 22, Padding = new Padding(0, 8, 0, 0) };

            _txtZpl = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ScrollBars = ScrollBars.Both,
                WordWrap = false,
                AcceptsTab = true,
                Font = new Font("Consolas", 10F),
                MaxLength = 5 * 1024 * 1024
            };
            _txtZpl.TextChanged += (s, e) => AtualizarCampos();

            _lblCampos = new Label { Dock = DockStyle.Bottom, Height = 40, Padding = new Padding(0, 6, 0, 0), ForeColor = Color.DarkBlue };

            var flowDir = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 42, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 6, 0, 0) };
            var btnSalvar = new Button { Text = "Salvar", Width = 110, Height = 32 };
            var btnFechar = new Button { Text = "Fechar", Width = 90, Height = 32 };
            btnSalvar.Click += (s, e) => Salvar();
            btnFechar.Click += (s, e) => Close();
            flowDir.Controls.AddRange(new Control[] { btnFechar, btnSalvar });

            // === NOVO: Painel de Imagem de Referência ===
            var pnlImagem = new Panel { Dock = DockStyle.Right, Width = 300, Padding = new Padding(10, 0, 0, 0) };
            _picPreview = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.WhiteSmoke
            };
            _btnAnexarImg = new Button { Text = "Anexar imagem da etiqueta", Dock = DockStyle.Bottom, Height = 35 };
            _btnAnexarImg.Click += (s, e) => AnexarImagem();
            pnlImagem.Controls.Add(_picPreview);
            pnlImagem.Controls.Add(_btnAnexarImg);
            // ==========================================

            // Ordem de inserção para o Dock funcionar corretamente
            pnlDir.Controls.Add(_txtZpl);
            pnlDir.Controls.Add(pnlImagem); // Imagem entra à direita
            pnlDir.Controls.Add(_lblCampos);
            pnlDir.Controls.Add(flowDir);
            pnlDir.Controls.Add(lblZpl);
            pnlDir.Controls.Add(_txtNome);
            pnlDir.Controls.Add(lblNome);

            split.Panel1.Controls.Add(pnlEsq);
            split.Panel2.Controls.Add(pnlDir);
            Controls.Add(split);
            Load += (s, e) => split.SplitterDistance = 240; // largura real da lista
            Theme.Aplicar(this);
            Theme.Primario(btnSalvar);
            _lblCampos.ForeColor = Theme.TextoSuave;
        }

        private void RecarregarLista()
        {
            _lstTemplates.Items.Clear();
            foreach (var t in TemplateRepository.ListarTodos()) _lstTemplates.Items.Add(t);
            _lstTemplates.DisplayMember = "Nome";
        }

        private void CarregarSelecionado()
        {
            if (_lstTemplates.SelectedItem is TemplateModel t)
            {
                _templateAtual = t;
                _txtNome.Text = t.Nome;
                _txtZpl.Text = t.CodigoZpl;
                ExibirImagem(t.ImagemPreview);
                AtualizarCampos();
            }
        }

        private void AtualizarCampos()
        {
            var c = ZplParserService.ExtrairCampos(_txtZpl.Text);
            _lblCampos.Text = c.Count == 0
                ? "⚠ Nenhum placeholder {{CAMPO}} detectado."
                : $"✅ {c.Count} campo(s): {string.Join(", ", c.Select(x => "{{" + x.Nome + "}}"))}";
        }

        private void AnexarImagem()
        {
            using (var ofd = new OpenFileDialog { Filter = "Imagens (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png" })
            {
                if (ofd.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        byte[] imgBytes = File.ReadAllBytes(ofd.FileName);
                        string base64 = Convert.ToBase64String(imgBytes);

                        if (_templateAtual == null) _templateAtual = new TemplateModel();
                        _templateAtual.ImagemPreview = base64;

                        ExibirImagem(base64);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, "Erro ao carregar imagem: " + ex.Message);
                    }
                }
            }
        }

        private void ExibirImagem(string base64)
        {
            if (string.IsNullOrEmpty(base64)) { _picPreview.Image = null; return; }
            try
            {
                byte[] imgBytes = Convert.FromBase64String(base64);
                using (var ms = new MemoryStream(imgBytes))
                {
                    _picPreview.Image = Image.FromStream(ms);
                }
            }
            catch { _picPreview.Image = null; }
        }

        private void Novo()
        {
            _templateAtual = new TemplateModel
            {
                Nome = "Novo template",
                CodigoZpl = "^XA\n^CI28\n^FO50,50^A0N,30,30^FD{{CAMPO1}}^FS\n^XZ",
                ImagemPreview = null
            };
            _lstTemplates.ClearSelected();
            _txtNome.Text = _templateAtual.Nome;
            _txtZpl.Text = _templateAtual.CodigoZpl;
            ExibirImagem(null);
            _txtNome.Focus();
        }

        private void Duplicar()
        {
            if (!(_lstTemplates.SelectedItem is TemplateModel t))
            { MessageBox.Show(this, "Selecione um template para duplicar."); return; }
            var copia = new TemplateModel { Nome = t.Nome + " (cópia)", CodigoZpl = t.CodigoZpl, ImagemPreview = t.ImagemPreview };
            TemplateRepository.Salvar(copia);
            RecarregarLista();
        }

        private void Excluir()
        {
            if (!(_lstTemplates.SelectedItem is TemplateModel t)) return;
            if (MessageBox.Show(this, $"Excluir '{t.Nome}'?", "Confirmar",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            TemplateRepository.Excluir(t.Id);
            LimparEdicao(); // senão "Salvar" recriaria o template excluído
            RecarregarLista();
        }

        private void LimparEdicao()
        {
            _templateAtual = null;
            _txtNome.Clear();
            _txtZpl.Clear();
            ExibirImagem(null);
        }

        private void ImportarArquivo()
        {
            using (var ofd = new OpenFileDialog { Filter = "ZPL/TXT (*.zpl;*.txt)|*.zpl;*.txt|Todos (*.*)|*.*" })
            {
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var novo = new TemplateModel
                    {
                        Nome = Path.GetFileNameWithoutExtension(ofd.FileName),
                        CodigoZpl = File.ReadAllText(ofd.FileName)
                    };
                    TemplateRepository.Salvar(novo);
                    RecarregarLista();
                    MessageBox.Show(this, "Template importado.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    LogService.Erro("Erro importando", ex);
                    MessageBox.Show(this, "Erro: " + ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void Salvar()
        {
            if (string.IsNullOrWhiteSpace(_txtNome.Text))
            { MessageBox.Show(this, "Informe o nome do template."); return; }

            if (!ZplParserService.ValidarZpl(_txtZpl.Text, out string erro))
            {
                if (MessageBox.Show(this, erro + "\n\nSalvar mesmo assim?", "Aviso",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            }

            var t = _templateAtual ?? new TemplateModel();
            t.Nome = _txtNome.Text.Trim();
            t.CodigoZpl = _txtZpl.Text;
            t.Campos = ZplParserService.ExtrairCampos(t.CodigoZpl);
            // A ImagemPreview já está salva no _templateAtual, então o repository vai pegar ela
            TemplateRepository.Salvar(t);

            _templateAtual = t;
            RecarregarLista();
            for (int i = 0; i < _lstTemplates.Items.Count; i++)
                if (((TemplateModel)_lstTemplates.Items[i]).Id == t.Id) { _lstTemplates.SelectedIndex = i; break; }
            MessageBox.Show(this, "Template salvo.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}