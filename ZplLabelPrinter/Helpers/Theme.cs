using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ZplLabelPrinter.Helpers
{
    /// <summary>Tema escuro da aplicação. Para mudar as cores, altere apenas aqui.</summary>
    public static class Theme
    {
        public static bool Claro { get; set; } // false = tema escuro

        public static Color Fundo => Cor(240, 240, 240, 30, 30, 30);
        public static Color Barra => Cor(225, 225, 225, 45, 45, 45);
        public static Color Campo => Cor(255, 255, 255, 58, 58, 58);
        public static Color Borda => Cor(190, 190, 190, 70, 70, 70);
        public static Color Texto => Cor(30, 30, 30, 230, 230, 230);
        public static Color TextoSuave => Cor(90, 90, 90, 160, 160, 160);
        public static Color Destaque => Color.FromArgb(20, 115, 230);
        public static Color Sucesso => Cor(20, 120, 65, 75, 200, 130);
        public static Color Alerta => Cor(165, 95, 0, 245, 170, 60);
        public static Color Erro => Cor(185, 30, 30, 245, 100, 100);

        private static Color Cor(int rc, int gc, int bc, int re, int ge, int be) =>
            Claro ? Color.FromArgb(rc, gc, bc) : Color.FromArgb(re, ge, be);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int atributo, ref int valor, int tamanho);

        public static void Aplicar(Form form)
        {
            form.BackColor = Fundo;
            form.ForeColor = Texto;
            form.HandleCreated += (s, e) => EscurecerTitulo(form);
            if (form.IsHandleCreated) EscurecerTitulo(form);
            AplicarControles(form);
        }

        private static void EscurecerTitulo(Form form)
        {
            try
            {
                int escuro = Claro ? 0 : 1;
                DwmSetWindowAttribute(form.Handle, 20, ref escuro, sizeof(int)); // Windows 10 2004 ou superior
            }
            catch { /* Windows sem suporte: mantém o título padrão */ }
        }

        public static void AplicarControles(Control pai)
        {
            foreach (Control c in pai.Controls)
            {
                if (c is Button btn) Botao(btn);
                else if (c is TextBox txt)
                {
                    txt.BackColor = Campo; txt.ForeColor = Texto; txt.BorderStyle = BorderStyle.FixedSingle;
                }
                else if (c is ComboBox cb)
                {
                    cb.BackColor = Campo; cb.ForeColor = Texto; cb.FlatStyle = FlatStyle.Flat;
                }
                else if (c is ListBox lst)
                {
                    lst.BackColor = Barra; lst.ForeColor = Texto; lst.BorderStyle = BorderStyle.None;
                }
                else if (c is NumericUpDown num)
                {
                    num.BackColor = Campo; num.ForeColor = Texto; num.BorderStyle = BorderStyle.FixedSingle;
                    continue; // não estiliza os controles internos
                }
                else if (c is PictureBox pic)
                {
                    pic.BorderStyle = BorderStyle.None; pic.BackColor = Color.Empty;
                }
                else if (c is SplitContainer split)
                {
                    split.BackColor = Borda;
                    split.Panel1.BackColor = Fundo;
                    split.Panel2.BackColor = Fundo;
                    AplicarControles(split.Panel1);
                    AplicarControles(split.Panel2);
                    continue;
                }
                else if (c is Panel pnl) pnl.BackColor = Color.Empty; // herda a cor do pai
                else if (c is Label && "titulo".Equals(c.Tag))
                {
                    c.BackColor = Barra; c.ForeColor = TextoSuave;
                }
                else if (c is Label || c is GroupBox || c is RadioButton) c.ForeColor = Texto;

                AplicarControles(c);
            }
        }

        private static void Botao(Button btn)
        {
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = Borda;
            btn.BackColor = Campo;
            btn.ForeColor = Texto;
            btn.Cursor = Cursors.Hand;
        }

        /// <summary>Botão principal da tela (azul).</summary>
        public static void Primario(Button btn)
        {
            Botao(btn);
            btn.FlatAppearance.BorderSize = 0;
            Action pintar = () => btn.BackColor = btn.Enabled ? Destaque : Campo;
            btn.EnabledChanged += (s, e) => pintar();
            btn.ForeColor = Color.White;
            pintar();
        }

        /// <summary>Título de seção, como nos painéis de programas de design.</summary>
        public static Label Titulo(string texto)
        {
            return new Label
            {
                Text = texto.ToUpperInvariant(),
                Tag = "titulo",
                Dock = DockStyle.Top,
                Height = 34,
                Padding = new Padding(15, 0, 0, 0),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                BackColor = Barra,
                ForeColor = TextoSuave
            };
        }
    }
}