using System.Text;

namespace ZplLabelPrinter.Helpers
{
    public static class EncodingHelper
    {
        // UTF-8 sem BOM — recomendado para ZPL com ^CI28
        public static Encoding ZplEncoding => new UTF8Encoding(false);
    }
}