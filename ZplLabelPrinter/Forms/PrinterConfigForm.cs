using ZplLabelPrinter.Helpers;
using System;
using System.Drawing;
using System.Drawing.Printing;
using PrinterSettings = ZplLabelPrinter.Models.PrinterSettings;
using System.Windows.Forms;
using ZplLabelPrinter.Models;
using ZplLabelPrinter.Services;

namespace ZplLabelPrinter.Forms
{
    public class PrinterConfigForm : Form
    {
        private RadioButton _rbTcp, _rbSpooler;
        private TextBox _txtIp;
        private NumericUpDown _numPorta, _numTimeout;
        private ComboBox _cbImpressoras, _cbTema;
        private CheckBox _chkAjuste;
        private NumericUpDown _numVertical, _numHorizontal;

        public bool TemaClaro { get; private set; }

        public PrinterSettings Settings { get; private set; }

        public PrinterConfigForm(PrinterSettings atuais, bool temaClaro)
        {
            TemaClaro = temaClaro;
            Settings = atuais ?? new PrinterSettings();
            MontarUi();
            CarregarValores();
        }

        private void MontarUi()
        {
            Text = "Configurações";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            ClientSize = new Size(465, 415);

            var grpTcp = new GroupBox { Text = "Rede (TCP/IP — porta 9100)", Left = 10, Top = 10, Width = 445, Height = 90 };
            _rbTcp = new RadioButton { Text = "Usar TCP/IP", Left = 10, Top = 22, Width = 120 };
            var lblIp = new Label { Text = "IP:", Left = 10, Top = 52, Width = 30 };
            _txtIp = new TextBox { Left = 40, Top = 49, Width = 200 };
            var lblPorta = new Label { Text = "Porta:", Left = 250, Top = 52, Width = 40 };
            _numPorta = new NumericUpDown { Left = 290, Top = 49, Width = 80, Minimum = 1, Maximum = 65535, Value = 9100 };
            grpTcp.Controls.AddRange(new Control[] { _rbTcp, lblIp, _txtIp, lblPorta, _numPorta });

            var grpSpooler = new GroupBox { Text = "Spooler do Windows (RAW)", Left = 10, Top = 110, Width = 445, Height = 90 };
            _rbSpooler = new RadioButton { Text = "Usar impressora instalada", Left = 10, Top = 22, Width = 220 };
            _cbImpressoras = new ComboBox { Left = 10, Top = 48, Width = 425, DropDownStyle = ComboBoxStyle.DropDownList };
            grpSpooler.Controls.AddRange(new Control[] { _rbSpooler, _cbImpressoras });

            var grpAjuste = new GroupBox { Text = "Ajuste de margens (use se a impressão sai deslocada ou cortada)", Left = 10, Top = 205, Width = 445, Height = 110 };
            _chkAjuste = new CheckBox { Text = "Usar ajuste de margens", Left = 10, Top = 20, Width = 300 };
            var lblV = new Label { Text = "Vertical:", Left = 10, Top = 53, Width = 70 };
            _numVertical = new NumericUpDown { Left = 85, Top = 50, Width = 80, Minimum = -120, Maximum = 120 };
            var dicaV = new Label { Text = "pontos (positivo = desce)", Left = 175, Top = 53, Width = 260 };
            var lblH = new Label { Text = "Horizontal:", Left = 10, Top = 81, Width = 70 };
            _numHorizontal = new NumericUpDown { Left = 85, Top = 78, Width = 80, Minimum = -999, Maximum = 999 };
            var dicaH = new Label { Text = "pontos (positivo = vai para a direita)", Left = 175, Top = 81, Width = 260 };
            grpAjuste.Controls.AddRange(new Control[] { _chkAjuste, lblV, _numVertical, dicaV, lblH, _numHorizontal, dicaH });
            _chkAjuste.CheckedChanged += (s, e) => AtualizarHabilitacao();

            var lblTimeout = new Label { Text = "Timeout (ms):", Left = 10, Top = 335, Width = 100 };
            _numTimeout = new NumericUpDown { Left = 110, Top = 332, Width = 100, Minimum = 500, Maximum = 60000, Increment = 500, Value = 5000 };

            var lblTema = new Label { Text = "Tema:", Left = 245, Top = 335, Width = 50 };
            _cbTema = new ComboBox { Left = 295, Top = 332, Width = 160, DropDownStyle = ComboBoxStyle.DropDownList };
            _cbTema.Items.AddRange(new object[] { "Escuro", "Claro" });

            var btnSalvar = new Button { Text = "Salvar", Left = 245, Top = 370, Width = 100, DialogResult = DialogResult.OK };
            var btnCancelar = new Button { Text = "Cancelar", Left = 355, Top = 370, Width = 100, DialogResult = DialogResult.Cancel };
            btnSalvar.Click += (s, e) => Salvar();

            AcceptButton = btnSalvar;
            CancelButton = btnCancelar;

            _rbTcp.CheckedChanged += (s, e) =>
            {
                if (_rbTcp.Checked) _rbSpooler.Checked = false;
                AtualizarHabilitacao();
            };
            _rbSpooler.CheckedChanged += (s, e) =>
            {
                if (_rbSpooler.Checked) _rbTcp.Checked = false;
                AtualizarHabilitacao();
            };

            Controls.AddRange(new Control[] { grpTcp, grpSpooler, grpAjuste, lblTimeout, _numTimeout, lblTema, _cbTema, btnSalvar, btnCancelar });
            Theme.Aplicar(this);
            Theme.Primario(btnSalvar);

            try
            {
                foreach (string p in System.Drawing.Printing.PrinterSettings.InstalledPrinters) _cbImpressoras.Items.Add(p);
            }
            catch (Exception ex) { LogService.Erro("Erro listando impressoras", ex); }
        }

        private void CarregarValores()
        {
            _rbTcp.Checked = Settings.Modo == ModoEnvio.Tcp;
            _rbSpooler.Checked = Settings.Modo == ModoEnvio.Spooler;
            _txtIp.Text = Settings.Ip ?? "";
            _numPorta.Value = Math.Max(1, Math.Min(65535, Settings.Porta));
            _numTimeout.Value = Math.Max(500, Math.Min(60000, Settings.TimeoutMs));
            if (!string.IsNullOrEmpty(Settings.NomeSpooler))
            {
                var idx = _cbImpressoras.Items.IndexOf(Settings.NomeSpooler);
                if (idx >= 0) _cbImpressoras.SelectedIndex = idx;
            }
            _chkAjuste.Checked = Settings.AjusteMargens;
            _numVertical.Value = Math.Max(_numVertical.Minimum, Math.Min(_numVertical.Maximum, Settings.AjusteVertical));
            _numHorizontal.Value = Math.Max(_numHorizontal.Minimum, Math.Min(_numHorizontal.Maximum, Settings.AjusteHorizontal));
            _cbTema.SelectedIndex = TemaClaro ? 1 : 0;
            AtualizarHabilitacao();
        }

        private void AtualizarHabilitacao()
        {
            _txtIp.Enabled = _numPorta.Enabled = _rbTcp.Checked;
            _cbImpressoras.Enabled = _rbSpooler.Checked;
            _numVertical.Enabled = _numHorizontal.Enabled = _chkAjuste.Checked;
        }

        private void Salvar()
        {
            if (_rbTcp.Checked && string.IsNullOrWhiteSpace(_txtIp.Text))
            {
                MessageBox.Show(this, "Informe o IP da impressora.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                DialogResult = DialogResult.None; return;
            }
            if (_rbSpooler.Checked && _cbImpressoras.SelectedIndex < 0)
            {
                MessageBox.Show(this, "Selecione uma impressora instalada.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                DialogResult = DialogResult.None; return;
            }

            TemaClaro = _cbTema.SelectedIndex == 1;
            Settings = new PrinterSettings
            {
                Modo = _rbTcp.Checked ? ModoEnvio.Tcp : ModoEnvio.Spooler,
                Ip = _txtIp.Text.Trim(),
                Porta = (int)_numPorta.Value,
                NomeSpooler = _cbImpressoras.SelectedItem?.ToString() ?? "",
                TimeoutMs = (int)_numTimeout.Value,
                AjusteMargens = _chkAjuste.Checked,
                AjusteVertical = (int)_numVertical.Value,
                AjusteHorizontal = (int)_numHorizontal.Value
            };
        }
    }
}