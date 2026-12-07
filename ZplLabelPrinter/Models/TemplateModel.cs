using System;
using System.Collections.Generic;

namespace ZplLabelPrinter.Models
{
    public class TemplateModel
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N").Substring(0, 8);
        public string Nome { get; set; }
        public string CodigoZpl { get; set; }
        public List<CampoPlaceholder> Campos { get; set; } = new List<CampoPlaceholder>();
        public DateTime DataCriacao { get; set; } = DateTime.Now;
    }
}