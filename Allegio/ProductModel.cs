using System.Text.Json.Serialization;

namespace Allegio.Models;

public class ProductModel
{
    public string? Id { get; set; }
    public string Nazwa { get; set; } = string.Empty;
    public string Opis { get; set; } = string.Empty;
    public decimal Cena { get; set; }
    public string DataStworzenia { get; set; } = string.Empty;
    public string ImageBase64 { get; set; } = string.Empty;

    [JsonIgnore]
    public ImageSource? DisplayImage { get; set; }
}