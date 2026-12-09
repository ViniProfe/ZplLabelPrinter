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

        // Ajuste de margens: útil quando a impressão sai deslocada ou cortada em alguma impressora
        public bool AjusteMargens { get; set; } = false;
        public int AjusteVertical { get; set; } = 0;    // pontos (8 pontos ≈ 1 mm): positivo = para baixo
        public int AjusteHorizontal { get; set; } = 0;  // pontos: positivo = para a direita
    }
}