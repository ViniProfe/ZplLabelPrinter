using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ZplLabelPrinter.Models;

namespace ZplLabelPrinter.Services
{
    public static class ZplParserService
    {
        private static readonly Regex PlaceholderRegex = new Regex(
            @"\{\{\s*([A-Za-z0-9_]+)\s*\}\}",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        /// <summary>Extrai placeholders únicos na ordem em que aparecem.</summary>
        public static List<CampoPlaceholder> ExtrairCampos(string zpl)
        {
            var campos = new List<CampoPlaceholder>();
            if (string.IsNullOrWhiteSpace(zpl)) return campos;

            var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int ordem = 1;
            foreach (Match m in PlaceholderRegex.Matches(zpl))
            {
                string nome = m.Groups[1].Value.ToUpperInvariant();
                if (vistos.Add(nome))
                    campos.Add(new CampoPlaceholder { Nome = nome, Ordem = ordem++, Obrigatorio = true });
            }
            return campos;
        }

        /// <summary>Substitui placeholders com escape de ^ e ~ (evita injeção de comandos ZPL).</summary>
        public static string Substituir(string zpl, IDictionary<string, string> valores)
        {
            if (string.IsNullOrEmpty(zpl)) throw new ArgumentException("ZPL vazio.");
            return PlaceholderRegex.Replace(zpl, m =>
            {
                string nome = m.Groups[1].Value.ToUpperInvariant();
                string valor = valores.TryGetValue(nome, out var v) ? (v ?? "") : "";
                return valor.Replace("^", "").Replace("~", "");
            });
        }

        private static readonly Regex LtRegex = new Regex(@"\^LT-?\d*", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex LsRegex = new Regex(@"\^LS-?\d*", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex XaRegex = new Regex(@"\^XA", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        /// <summary>
        /// Aplica o ajuste de margens da impressora: troca os ^LT e ^LS do template pelos valores configurados.
        /// Sem o ajuste ligado, o ZPL segue exatamente como está.
        /// </summary>
        public static string AplicarAjuste(string zpl, PrinterSettings cfg)
        {
            if (cfg == null || !cfg.AjusteMargens || string.IsNullOrEmpty(zpl)) return zpl;

            int lt = Math.Max(-120, Math.Min(120, cfg.AjusteVertical));
            // No ZPL, ^LS positivo desloca para a esquerda; na tela, positivo = direita.
            int ls = -Math.Max(-9999, Math.Min(9999, cfg.AjusteHorizontal));

            zpl = LtRegex.Replace(zpl, "");
            zpl = LsRegex.Replace(zpl, "");

            var xas = XaRegex.Matches(zpl);
            if (xas.Count == 0) return zpl;
            var ultimo = xas[xas.Count - 1]; // o último ^XA é a etiqueta em si
            return zpl.Insert(ultimo.Index + ultimo.Length, "^LT" + lt + "^LS" + ls);
        }

        public static bool ValidarZpl(string zpl, out string erro)
        {
            erro = null;
            if (string.IsNullOrWhiteSpace(zpl)) { erro = "O código ZPL está vazio."; return false; }
            string t = zpl.Trim();
            if (!t.StartsWith("^XA", StringComparison.OrdinalIgnoreCase)) { erro = "O ZPL deve começar com ^XA."; return false; }
            if (!t.EndsWith("^XZ", StringComparison.OrdinalIgnoreCase)) { erro = "O ZPL deve terminar com ^XZ."; return false; }
            return true;
        }
    }
}