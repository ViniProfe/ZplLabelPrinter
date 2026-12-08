namespace ZplLabelPrinter.Models
{
    public class AppState
    {
        public string UltimoTemplateId { get; set; }
        public bool TemaClaro { get; set; }
        public PrinterSettings Impressora { get; set; } = new PrinterSettings();
    }
}