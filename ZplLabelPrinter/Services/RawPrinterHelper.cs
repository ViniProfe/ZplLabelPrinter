using System;
using System.Runtime.InteropServices;

namespace ZplLabelPrinter.Services
{
    /// <summary>Envio RAW direto via winspool.drv (P/Invoke) — padrão para ZPL no Windows.</summary>
    public static class RawPrinterHelper
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        public class DOCINFOA
        {
            [MarshalAs(UnmanagedType.LPStr)] public string pDocName;
            [MarshalAs(UnmanagedType.LPStr)] public string pOutputFile;
            [MarshalAs(UnmanagedType.LPStr)] public string pDataType;
        }

        [DllImport("winspool.Drv", EntryPoint = "OpenPrinterA", SetLastError = true, CharSet = CharSet.Ansi)]
        public static extern bool OpenPrinter(string szPrinter, out IntPtr hPrinter, IntPtr pd);

        [DllImport("winspool.Drv", EntryPoint = "ClosePrinter", SetLastError = true)]
        public static extern bool ClosePrinter(IntPtr hPrinter);

        [DllImport("winspool.Drv", EntryPoint = "StartDocPrinterA", SetLastError = true, CharSet = CharSet.Ansi)]
        public static extern bool StartDocPrinter(IntPtr hPrinter, int level,
            [In, MarshalAs(UnmanagedType.LPStruct)] DOCINFOA di);

        [DllImport("winspool.Drv", EntryPoint = "EndDocPrinter", SetLastError = true)]
        public static extern bool EndDocPrinter(IntPtr hPrinter);

        [DllImport("winspool.Drv", EntryPoint = "StartPagePrinter", SetLastError = true)]
        public static extern bool StartPagePrinter(IntPtr hPrinter);

        [DllImport("winspool.Drv", EntryPoint = "EndPagePrinter", SetLastError = true)]
        public static extern bool EndPagePrinter(IntPtr hPrinter);

        [DllImport("winspool.Drv", EntryPoint = "WritePrinter", SetLastError = true)]
        public static extern bool WritePrinter(IntPtr hPrinter, IntPtr pBytes, int dwCount, out int dwWritten);

        public static void EnviarString(string nomeImpressora, string dados)
        {
            byte[] bytes = Helpers.EncodingHelper.ZplEncoding.GetBytes(dados);
            EnviarBytes(nomeImpressora, bytes);
        }

        public static void EnviarBytes(string nomeImpressora, byte[] bytes)
        {
            if (string.IsNullOrWhiteSpace(nomeImpressora))
                throw new ArgumentException("Nome da impressora não informado.");

            IntPtr hPrinter = IntPtr.Zero;
            IntPtr pBytes = IntPtr.Zero;
            try
            {
                if (!OpenPrinter(nomeImpressora, out hPrinter, IntPtr.Zero))
                    throw new Exception($"Não foi possível abrir '{nomeImpressora}'. Win32: {Marshal.GetLastWin32Error()}");

                var di = new DOCINFOA { pDocName = "Etiqueta ZPL", pDataType = "RAW" };
                if (!StartDocPrinter(hPrinter, 1, di))
                    throw new Exception($"StartDocPrinter falhou. Win32: {Marshal.GetLastWin32Error()}");
                if (!StartPagePrinter(hPrinter))
                    throw new Exception($"StartPagePrinter falhou. Win32: {Marshal.GetLastWin32Error()}");

                pBytes = Marshal.AllocCoTaskMem(bytes.Length);
                Marshal.Copy(bytes, 0, pBytes, bytes.Length);

                if (!WritePrinter(hPrinter, pBytes, bytes.Length, out int written))
                    throw new Exception($"WritePrinter falhou. Win32: {Marshal.GetLastWin32Error()}");

                EndPagePrinter(hPrinter);
                EndDocPrinter(hPrinter);
            }
            finally
            {
                if (pBytes != IntPtr.Zero) Marshal.FreeCoTaskMem(pBytes);
                if (hPrinter != IntPtr.Zero) ClosePrinter(hPrinter);
            }
        }
    }
}