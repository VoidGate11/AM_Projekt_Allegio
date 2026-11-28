using System.ComponentModel;
using System.Runtime.CompilerServices;
using Allegio.Models;

namespace Allegio;

public sealed class CartProductViewModel : INotifyPropertyChanged
{
    private int _quantity;
    private bool _isUpdating;

    public string Id { get; init; } = string.Empty;
    public string Nazwa { get; init; } = string.Empty;
    public decimal Cena { get; init; }
    public string Opis { get; init; } = string.Empty;
    public ImageSource? Image { get; init; }
    public ProductModel? ProductModel { get; init; }

    public int Quantity
    {
        get => _quantity;
        set
        {
            if (_quantity == value)
                return;

            int oldQuantity = _quantity;
            _quantity = value;
            System.Diagnostics.Debug.WriteLine($"[Cart] Quantity property changed. Id='{Id}', {oldQuantity} -> {_quantity}");
            OnPropertyChanged();
            OnPropertyChanged(nameof(LineTotal));
            OnPropertyChanged(nameof(CanDecrease));
        }
    }

    public bool IsUpdating
    {
        get => _isUpdating;
        set
        {
            if (_isUpdating == value)
                return;

            _isUpdating = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CanIncrease));
            OnPropertyChanged(nameof(CanDecrease));
        }
    }

    public bool CanIncrease => !IsUpdating;
    public bool CanDecrease => Quantity > 1 && !IsUpdating;

    public decimal LineTotal => checked(Cena * Quantity);

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
