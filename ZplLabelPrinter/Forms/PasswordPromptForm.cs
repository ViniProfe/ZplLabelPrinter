using System.Drawing;
using System.Windows.Forms;

namespace ZplLabelPrinter.Forms
{
    public class PasswordPromptForm : Form
    {
        private const string SENHA_CORRETA = "4080";
        private readonly TextBox _txtSenha;

        public PasswordPromptForm()
        {
            Text = "Acesso restrito ao Editor";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            ClientSize = new Size(320, 110);

            var lbl = new Label { Text = "Senha do Modo Editor:", Left = 15, Top = 15, Width = 290 };
            _txtSenha = new TextBox { Left = 15, Top = 38, Width = 290, UseSystemPasswordChar = true, Font = new Font("Consolas", 12F) };

            // ATENÇÃO AQUI: O DialogResult.OK foi removido daqui
            var btnOk = new Button { Text = "OK", Left = 15, Top = 72, Width = 140 };
            var btnCancelar = new Button { Text = "Cancelar", Left = 165, Top = 72, Width = 140, DialogResult = DialogResult.Cancel };

            btnOk.Click += (s, e) =>
            {
                if (_txtSenha.Text == SENHA_CORRETA)
                {
                    // Define o resultado manualmente apenas se a senha estiver correta
                    DialogResult = DialogResult.OK;
                    Close();
                }
                else
                {
                    MessageBox.Show(this, "Senha incorreta.", "Negado", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    _txtSenha.SelectAll();
                    _txtSenha.Focus();
                }
            };

            AcceptButton = btnOk;
            CancelButton = btnCancelar;
            Controls.AddRange(new Control[] { lbl, _txtSenha, btnOk, btnCancelar });
        }
    }
}