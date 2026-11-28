using System.ComponentModel;
using System.Runtime.CompilerServices;
using Allegio.Models;

namespace Allegio;

public sealed class Produkty : INotifyPropertyChanged
{
    private bool _isFavorite;

    public string Id { get; set; } = string.Empty;
    public string Nazwa { get; set; } = string.Empty;
    public decimal Cena { get; set; }
    public ImageSource? Image { get; set; }
    public string Stan { get; set; } = string.Empty;
    public string Opis { get; set; } = string.Empty;
    public ProductModel? ProductModel { get; set; }

    public bool IsFavorite
    {
        get => _isFavorite;
        set
        {
            if (_isFavorite == value)
                return;

            _isFavorite = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(FavoriteButtonText));
        }
    }

    public string FavoriteButtonText => IsFavorite ? "Usuń z ulubionych" : "Dodaj do ulubionych";

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
