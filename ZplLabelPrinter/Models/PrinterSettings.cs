namespace ZplLabelPrinter.Models
{
    public enum ModoEnvio { Tcp = 0, Spooler = 1 }

    public class PrinterSettings
    {
        public ModoEnvio Modo { get; set; } = ModoEnvio.Tcp;
        public string Ip { get; set; } = "192.168.0.50";
        public int Porta { get; set; } = 9100;
        public string NomeSpooler { get; set; } = "";
        public int TimeoutMs { get; set; } = 5000;
    }
}