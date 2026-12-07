using System.Text.RegularExpressions;

namespace ZplLabelPrinter.Helpers
{
    public static class InputSanitizer
    {
        private static readonly Regex EspacosMultiplos = new Regex(@"\s+", RegexOptions.Compiled);

        /// <summary>Remove CR/LF/Tab e colapsa espaços — pistolas costumam anexar Enter/Tab.</summary>
        public static string Limpar(string entrada)
        {
            if (string.IsNullOrEmpty(entrada)) return "";
            string s = entrada.Replace("\r", "").Replace("\n", "").Replace("\t", "");
            s = EspacosMultiplos.Replace(s, " ").Trim();
            return s;
        }
    }
}