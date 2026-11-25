namespace Allegio.Models;

public class UserModel
{
    public string Email { get; set; } = string.Empty;

    public string Nazwa { get; set; } = string.Empty;

    public string Rola { get; set; } = "Klient";

    public string DataStworzenia { get; set; } = string.Empty;

    public string ProfileImageBase64 { get; set; } = string.Empty;
}