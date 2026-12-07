using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ZplLabelPrinter.Helpers;
using ZplLabelPrinter.Models;

namespace ZplLabelPrinter.Services
{
    public static class TemplateRepository
    {
        private static readonly string _dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ZplLabelPrinter", "templates");

        public static List<TemplateModel> ListarTodos()
        {
            var lista = new List<TemplateModel>();
            if (!Directory.Exists(_dir)) return lista;
            foreach (var f in Directory.GetFiles(_dir, "*.json"))
            {
                try
                {
                    var t = JsonHelper.Deserialize<TemplateModel>(File.ReadAllText(f));
                    if (t != null) lista.Add(t);
                }
                catch (Exception ex) { LogService.Erro($"Erro lendo {f}", ex); }
            }
            return lista.OrderBy(t => t.Nome).ToList();
        }

        public static void Salvar(TemplateModel t)
        {
            if (t == null) throw new ArgumentNullException(nameof(t));
            if (string.IsNullOrWhiteSpace(t.Nome)) throw new ArgumentException("Nome do template é obrigatório.");
            if (!Directory.Exists(_dir)) Directory.CreateDirectory(_dir);
            File.WriteAllText(Path.Combine(_dir, t.Id + ".json"), JsonHelper.Serialize(t));
            LogService.Info($"Template '{t.Nome}' salvo.");
        }

        public static void Excluir(string id)
        {
            var path = Path.Combine(_dir, id + ".json");
            if (File.Exists(path)) File.Delete(path);
        }
    }
}