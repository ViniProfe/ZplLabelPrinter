using System;
using System.Windows.Forms;
using ZplLabelPrinter.Forms;
using ZplLabelPrinter.Services;

namespace ZplLabelPrinter
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => LogService.Erro("Exceção não tratada (UI)", e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => LogService.Erro("Exceção fatal", e.ExceptionObject as Exception);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}