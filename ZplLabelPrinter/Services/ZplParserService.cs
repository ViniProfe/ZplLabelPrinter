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