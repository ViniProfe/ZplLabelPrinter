using System;
using System.IO;

namespace ZplLabelPrinter.Services
{
    public static class LogService
    {
        private static readonly object _lock = new object();
        private static readonly string _logDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ZplLabelPrinter", "logs");

        public static void Info(string msg) => Escrever("INFO", msg, null);
        public static void Erro(string msg, Exception ex = null) => Escrever("ERRO", msg, ex);

        private static void Escrever(string nivel, string msg, Exception ex)
        {
            try
            {
                lock (_lock)
                {
                    if (!Directory.Exists(_logDir)) Directory.CreateDirectory(_logDir);
                    string arquivo = Path.Combine(_logDir, $"app_{DateTime.Now:yyyyMMdd}.log");
                    string linha = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{nivel}] {msg}";
                    if (ex != null)
                        linha += Environment.NewLine + $"   {ex.GetType().Name}: {ex.Message}" + Environment.NewLine + ex.StackTrace;
                    File.AppendAllText(arquivo, linha + Environment.NewLine);
                }
            }
            catch { /* log nunca deve derrubar o app */ }
        }
    }
}