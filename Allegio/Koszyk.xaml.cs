using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using Allegio.Services;

namespace Allegio;

public partial class Koszyk : ContentPage, INotifyPropertyChanged
{
    private const decimal DeliveryCost = 15m;
    private readonly LightThemeService _lightThemeService;
    private readonly FirebaseDatabaseService _databaseService;
    private bool _isLoading;

    public ObservableCollection<CartProductViewModel> Produkty { get; } = new();
    public decimal ProductsTotal => Produkty.Sum(item => checked(item.Cena * item.Quantity));
    public decimal DeliveryTotal => DeliveryCost;
    public decimal OrderTotal => checked(ProductsTotal + DeliveryCost);
    public bool HasItems => Produkty.Count > 0;
    public string ProductsTotalText => ProductsTotal.ToString("C2", CultureInfo.GetCultureInfo("pl-PL"));
    public string DeliveryTotalText => DeliveryTotal.ToString("C2", CultureInfo.GetCultureInfo("pl-PL"));
    public string OrderTotalText => OrderTotal.ToString("C2", CultureInfo.GetCultureInfo("pl-PL"));

    public new event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    public Koszyk(LightThemeService lightThemeService, FirebaseDatabaseService databaseService)
    {
        InitializeComponent();
        _lightThemeService = lightThemeService;
        _databaseService = databaseService;
        Produkty.CollectionChanged += OnCartCollectionChanged;
        BindingContext = this;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _lightThemeService.ActivatePage(this);
        await LoadCartAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _lightThemeService.DeactivatePage(this);
    }

    private async Task LoadCartAsync()
    {
        try
        {
            var cartItems = await _databaseService.GetCartItemsAsync();
            var productsById = (await _databaseService.GetProductsAsync())
                .Where(product => !string.IsNullOrWhiteSpace(product.Id))
                .ToDictionary(product => product.Id!, StringComparer.Ordinal);

            _isLoading = true;
            try
            {
                Produkty.Clear();
                foreach (var entry in cartItems)
                {
                    productsById.TryGetValue(entry.Key, out var product);
                    Produkty.Add(new CartProductViewModel
                    {
                        Id = entry.Key,
                        Nazwa = product?.Nazwa ?? "Produkt niedostępny",
                        Cena = product?.Cena ?? 0,
                        Opis = product?.Opis ?? "Produkt nie jest już dostępny w katalogu.",
                        ProductModel = product,
                        Image = product is null || string.IsNullOrWhiteSpace(product.ImageBase64)
                            ? null
                            : ImageSource.FromStream(() => new MemoryStream(Convert.FromBase64String(product.ImageBase64))),
                        Quantity = Math.Max(1, entry.Value.Quantity)
                    });
                }
            }
            finally
            {
                _isLoading = false;
                RefreshSummary();
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Koszyk", $"Nie udało się pobrać koszyka z Firebase: {ex.Message}", "OK");
        }
    }

    private async void OnProductTapped(object sender, TappedEventArgs e)
    {
        if (sender is not BindableObject { BindingContext: CartProductViewModel { ProductModel: not null } item })
            return;

        await Shell.Current.GoToAsync(nameof(ProductDetailsPage), new Dictionary<string, object>
        {
            ["Product"] = item.ProductModel
        });
    }

    private async void OnIncreaseQuantityClicked(object sender, EventArgs e)
    {
        System.Diagnostics.Debug.WriteLine($"[Cart] Plus clicked. Sender={sender?.GetType().Name ?? "null"}");
        if (sender is not Button button)
        {
            System.Diagnostics.Debug.WriteLine("[Cart] Plus rejected: sender is not a Button.");
            return;
        }

        var item = button.CommandParameter as CartProductViewModel;
        System.Diagnostics.Debug.WriteLine($"[Cart] Plus context. BindingContext={button.BindingContext?.GetType().Name ?? "null"}, CommandParameter={button.CommandParameter?.GetType().Name ?? "null"}");
        if (item is null || string.IsNullOrWhiteSpace(item.Id))
        {
            System.Diagnostics.Debug.WriteLine($"[Cart] Plus rejected: invalid item or product Id. Id='{item?.Id ?? "null"}'");
            return;
        }

        System.Diagnostics.Debug.WriteLine($"[Cart] Plus item bound. Id='{item.Id}', quantity={item.Quantity}");
        if (item.IsUpdating)
            return;

        item.IsUpdating = true;
        try
        {
            System.Diagnostics.Debug.WriteLine($"[Cart] Plus requesting Firebase quantity change. Id='{item.Id}', delta=1");
            int quantity = await Task.Run(() => _databaseService.ChangeCartItemQuantityAsync(item.Id, 1));
            System.Diagnostics.Debug.WriteLine($"[Cart] Plus Firebase succeeded. Id='{item.Id}', quantity={quantity}");
            item.Quantity = quantity;
            System.Diagnostics.Debug.WriteLine($"[Cart] Plus model updated. Id='{item.Id}', quantity={item.Quantity}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Cart] Plus failed. Id='{item.Id}', exception={ex}");
            await DisplayAlertAsync("Koszyk", $"Nie udało się zwiększyć ilości: {ex.Message}", "OK");
        }
        finally
        {
            item.IsUpdating = false;
        }
    }

    private async void OnDecreaseQuantityClicked(object sender, EventArgs e)
    {
        System.Diagnostics.Debug.WriteLine($"[Cart] Minus clicked. Sender={sender?.GetType().Name ?? "null"}");
        if (sender is not Button button)
        {
            System.Diagnostics.Debug.WriteLine("[Cart] Minus rejected: sender is not a Button.");
            return;
        }

        var item = button.CommandParameter as CartProductViewModel;
        System.Diagnostics.Debug.WriteLine($"[Cart] Minus context. BindingContext={button.BindingContext?.GetType().Name ?? "null"}, CommandParameter={button.CommandParameter?.GetType().Name ?? "null"}");
        if (item is null || string.IsNullOrWhiteSpace(item.Id))
        {
            System.Diagnostics.Debug.WriteLine($"[Cart] Minus rejected: invalid item or product Id. Id='{item?.Id ?? "null"}'");
            return;
        }

        System.Diagnostics.Debug.WriteLine($"[Cart] Minus item bound. Id='{item.Id}', quantity={item.Quantity}");
        if (item.Quantity <= 1 || item.IsUpdating)
        {
            System.Diagnostics.Debug.WriteLine($"[Cart] Minus ignored. Id='{item.Id}', quantity={item.Quantity}, updating={item.IsUpdating}");
            return;
        }

        item.IsUpdating = true;
        try
        {
            System.Diagnostics.Debug.WriteLine($"[Cart] Minus requesting Firebase quantity change. Id='{item.Id}', delta=-1");
            int quantity = await Task.Run(() => _databaseService.ChangeCartItemQuantityAsync(item.Id, -1));
            System.Diagnostics.Debug.WriteLine($"[Cart] Minus Firebase succeeded. Id='{item.Id}', quantity={quantity}");
            item.Quantity = Math.Max(1, quantity);
            System.Diagnostics.Debug.WriteLine($"[Cart] Minus model updated. Id='{item.Id}', quantity={item.Quantity}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Cart] Minus failed. Id='{item.Id}', exception={ex}");
            await DisplayAlertAsync("Koszyk", $"Nie udało się zmniejszyć ilości: {ex.Message}", "OK");
        }
        finally
        {
            item.IsUpdating = false;
        }
    }

    private async void OnRemoveFromCartClicked(object sender, EventArgs e)
    {
        if (sender is not BindableObject { BindingContext: CartProductViewModel item })
            return;

        try
        {
            await _databaseService.SetCartItemQuantityAsync(item.Id, 0);
            Produkty.Remove(item);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Koszyk", $"Nie udało się usunąć produktu: {ex.Message}", "OK");
        }
    }

    private void OnCartCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems is not null)
        {
            foreach (CartProductViewModel item in e.OldItems)
                item.PropertyChanged -= OnCartItemPropertyChanged;
        }

        if (e.NewItems is not null)
        {
            foreach (CartProductViewModel item in e.NewItems)
                item.PropertyChanged += OnCartItemPropertyChanged;
        }

        if (!_isLoading)
            RefreshSummary();
    }

    private void OnCartItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(CartProductViewModel.Quantity) or nameof(CartProductViewModel.LineTotal))
            RefreshSummary();
    }

    private void RefreshSummary()
    {
        OnPropertyChanged(nameof(ProductsTotal));
        OnPropertyChanged(nameof(ProductsTotalText));
        OnPropertyChanged(nameof(DeliveryTotal));
        OnPropertyChanged(nameof(DeliveryTotalText));
        OnPropertyChanged(nameof(OrderTotal));
        OnPropertyChanged(nameof(OrderTotalText));
        OnPropertyChanged(nameof(HasItems));
    }

    private async void OnCheckoutClicked(object sender, EventArgs e)
    {
        if (!HasItems)
            return;

        await DisplayAlertAsync("Zamówienie", "Proces zamówienia nie jest jeszcze dostępny.", "OK");
    }

    private async void OnMainClicked(object sender, EventArgs e) => await Shell.Current.GoToAsync("//MainPage");
    private async void OnProfilClicked(object sender, EventArgs e) => await Shell.Current.GoToAsync(nameof(Profil));
    private async void OnWiecejClicked(object sender, EventArgs e) => await Shell.Current.GoToAsync(nameof(Wiecej));
    private async void OnUlubioneClicked(object sender, EventArgs e) => await Shell.Current.GoToAsync(nameof(Ulubione));
}