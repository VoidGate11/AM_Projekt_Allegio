using System;
using System.Collections.Generic;
using System.Text;

namespace Allegio
{
    public class Produkty
    {
        public string Nazwa { get; set; } = string.Empty;
        public decimal Cena { get; set; }
        public ImageSource? Image { get; set; }
        public string Stan { get; set; } = string.Empty;
        public string Opis { get; set; } = string.Empty;

    }
}
