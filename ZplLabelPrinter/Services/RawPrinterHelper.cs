using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace ZplLabelPrinter.Services
{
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
        public static extern bool StartDocPrinter(IntPtr hPrinter, int level, [In, MarshalAs(UnmanagedType.LPStruct)] DOCINFOA di);

        [DllImport("winspool.Drv", EntryPoint = "EndDocPrinter", SetLastError = true)]
        public static extern bool EndDocPrinter(IntPtr hPrinter);

        [DllImport("winspool.Drv", EntryPoint = "StartPagePrinter", SetLastError = true)]
        public static extern bool StartPagePrinter(IntPtr hPrinter);

        [DllImport("winspool.Drv", EntryPoint = "EndPagePrinter", SetLastError = true)]
        public static extern bool EndPagePrinter(IntPtr hPrinter);

        [DllImport("winspool.Drv", EntryPoint = "WritePrinter", SetLastError = true)]
        public static extern bool WritePrinter(IntPtr hPrinter, IntPtr pBytes, int dwCount, out int dwWritten);

        // Importações para checar o status da impressora
        [DllImport("winspool.Drv", EntryPoint = "GetPrinterA", SetLastError = true, CharSet = CharSet.Ansi)]
        public static extern bool GetPrinter(IntPtr hPrinter, int Level, IntPtr pPrinter, int cbBuf, out int pcbNeeded);

        [StructLayout(LayoutKind.Sequential)]
        public struct PRINTER_INFO_2
        {
            public string pServerName;
            public string pPrinterName;
            public string pShareName;
            public string pPortName;
            public string pDriverName;
            public string pComment;
            public string pLocation;
            public IntPtr pDevMode;
            public string pSepFile;
            public string pPrintProcessor;
            public string pDatatype;
            public string pParameters;
            public IntPtr pSecurityDescriptor;
            public uint Attributes;
            public uint Priority;
            public uint DefaultPriority;
            public uint StartTime;
            public uint UntilTime;
            public uint Status;
            public uint cJobs;
            public uint AveragePPM;
        }

        private const uint PRINTER_ATTRIBUTE_WORK_OFFLINE = 0x00000400;

        /// <summary>Valores PRINTER_STATUS_* do winspool. São bits: o Windows pode informar vários ao mesmo tempo.</summary>
        [Flags]
        public enum PrinterStatus : uint
        {
            Error = 0x00000002,
            PaperJam = 0x00000008,
            PaperOut = 0x00000010,
            PaperProblem = 0x00000040,
            Offline = 0x00000080,
            DoorOpen = 0x00400000
        }

        private const PrinterStatus StatusQueImpedem =
            PrinterStatus.Error | PrinterStatus.PaperJam | PrinterStatus.PaperOut |
            PrinterStatus.PaperProblem | PrinterStatus.Offline | PrinterStatus.DoorOpen;

        /// <summary>Indica se a impressora está offline ou com algum erro que impede a impressão.</summary>
        public static bool ImpedeImpressao(uint atributos, uint status)
        {
            return (atributos & PRINTER_ATTRIBUTE_WORK_OFFLINE) != 0
                || ((PrinterStatus)status & StatusQueImpedem) != 0;
        }

        public static void EnviarString(string nomeImpressora, string dados, int timeoutMs)
        {
            byte[] bytes = Helpers.EncodingHelper.ZplEncoding.GetBytes(dados);

            // 1. Checa o status ANTES de enviar
            ChecarStatusImpressora(nomeImpressora);

            EnviarBytes(nomeImpressora, bytes);
        }

        public static void ChecarStatusImpressora(string nomeImpressora)
        {
            IntPtr hPrinter = IntPtr.Zero;
            try
            {
                if (!OpenPrinter(nomeImpressora, out hPrinter, IntPtr.Zero))
                    throw new Exception($"Não foi possível abrir a impressora '{nomeImpressora}'.");

                int needed = 0;
                GetPrinter(hPrinter, 2, IntPtr.Zero, 0, out needed);

                if (needed > 0)
                {
                    IntPtr pPrinter = Marshal.AllocHGlobal((int)needed);
                    try
                    {
                        if (GetPrinter(hPrinter, 2, pPrinter, needed, out needed))
                        {
                            PRINTER_INFO_2 info = (PRINTER_INFO_2)Marshal.PtrToStructure(pPrinter, typeof(PRINTER_INFO_2));

                            // Verifica se a impressora está offline ou com erro
                            if (ImpedeImpressao(info.Attributes, info.Status))
                            {
                                throw new Exception("A impressora está offline ou com erro. Verifique o cabo/rede, o papel e a tampa e tente novamente.");
                            }
                        }
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(pPrinter);
                    }
                }
            }
            finally
            {
                if (hPrinter != IntPtr.Zero) ClosePrinter(hPrinter);
            }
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