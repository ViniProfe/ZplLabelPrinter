using System;
using System.Collections.Generic;

namespace ZplLabelPrinter.Models
{
    public class TemplateModel
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N").Substring(0, 8);
        public string Nome { get; set; }
        public string CodigoZpl { get; set; }

        // NOVO: Armazena a imagem em Base64 para ficar tudo dentro do JSON
        public string ImagemPreview { get; set; }

        // Ordem de preenchimento dos campos escolhida na tela principal
        public List<string> OrdemCampos { get; set; } = new List<string>();

        public List<CampoPlaceholder> Campos { get; set; } = new List<CampoPlaceholder>();
        public DateTime DataCriacao { get; set; } = DateTime.Now;
    }
}