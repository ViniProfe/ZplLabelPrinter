using System;
using System.IO;
using ZplLabelPrinter.Helpers;
using ZplLabelPrinter.Models;

namespace ZplLabelPrinter.Services
{
    public static class SettingsRepository
    {
        private static readonly string _path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ZplLabelPrinter", "settings.json");

        public static AppState Carregar()
        {
            try
            {
                if (!File.Exists(_path)) return new AppState();
                return JsonHelper.Deserialize<AppState>(File.ReadAllText(_path)) ?? new AppState();
            }
            catch (Exception ex) { LogService.Erro("Erro carregando settings", ex); return new AppState(); }
        }

        public static void Salvar(AppState state)
        {
            try
            {
                var dir = Path.GetDirectoryName(_path);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(_path, JsonHelper.Serialize(state));
            }
            catch (Exception ex) { LogService.Erro("Erro salvando settings", ex); }
        }
    }
}