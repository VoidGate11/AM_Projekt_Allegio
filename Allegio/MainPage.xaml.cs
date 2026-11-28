
using Allegio.Services;
using System.Collections.ObjectModel;

//using Xamarin.KotlinX.Coroutines.Channels;

namespace Allegio;

public partial class MainPage : ContentPage
{
    private readonly LightThemeService _lightThemeService;
    private readonly FirebaseAuthService _authService;
    private readonly FirebaseDatabaseService _databaseService;

    public ObservableCollection<Produkty> Produkty { get; } = new();
    private async Task LoadProductsAsync()
    {
        try
        {
            var products = await _databaseService.GetProductsAsync();
            HashSet<string> favoriteIds;
            try
            {
                favoriteIds = await _databaseService.GetFavoriteProductIdsAsync();
            }
            catch (Exception ex)
            {
                favoriteIds = new HashSet<string>(StringComparer.Ordinal);
                await DisplayAlertAsync("Ulubione", $"Nie udało się zsynchronizować ulubionych: {ex.Message}", "OK");
            }

            Produkty.Clear();
            foreach (var product in products)
            {
                Produkty.Add(new Produkty
                {
                    Id = product.Id ?? string.Empty,
                    Nazwa = product.Nazwa,
                    Cena = product.Cena,
                    Opis = product.Opis,
                    Stan = string.Empty,
                    ProductModel = product,
                    IsFavorite = product.Id is not null && favoriteIds.Contains(product.Id),
                    Image = string.IsNullOrWhiteSpace(product.ImageBase64)
                        ? null
                        : ImageSource.FromStream(() =>
                            new MemoryStream(Convert.FromBase64String(product.ImageBase64)))
                });
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Błąd",
                $"Nie udało się pobrać produktów: {ex.Message}",
                "OK");
        }
    }

    private async void OnProductTapped(object sender, TappedEventArgs e)
    {
        if (sender is not BindableObject { BindingContext: Produkty { ProductModel: not null } product })
            return;

        await Shell.Current.GoToAsync(nameof(ProductDetailsPage), new Dictionary<string, object>
        {
            ["Product"] = product.ProductModel
        });
    }

    private async void OnAddToCartClicked(object sender, EventArgs e)
    {
        if (sender is not Button { BindingContext: Produkty product } || string.IsNullOrWhiteSpace(product.Id))
            return;

        try
        {
            int quantity = await _databaseService.AddToCartAsync(product.Id);
            await DisplayAlertAsync("Koszyk", $"Dodano produkt. Ilość w koszyku: {quantity}.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Koszyk", $"Nie udało się zapisać produktu: {ex.Message}", "OK");
        }
    }

    private async void OnFavoriteClicked(object sender, EventArgs e)
    {
        if (sender is not Button { BindingContext: Produkty product } || string.IsNullOrWhiteSpace(product.Id))
            return;

        bool newFavoriteState = !product.IsFavorite;
        try
        {
            await _databaseService.SetFavoriteAsync(product.Id, newFavoriteState);
            product.IsFavorite = newFavoriteState;
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Ulubione", $"Nie udało się zapisać zmiany: {ex.Message}", "OK");
        }
    }

    private async void OnKoszykClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(Koszyk));
    }

    private async void OnProfilClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(Profil));
    }

    private async void OnWiecejClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(Wiecej));
    }

    private async void OnUlubioneClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(Ulubione));
    }
    public MainPage(
        FirebaseAuthService authService,
        FirebaseDatabaseService databaseService,
        LightThemeService lightThemeService)
    {
        InitializeComponent();

        _authService = authService;
        _databaseService = databaseService;
        _lightThemeService = lightThemeService;
        BindingContext = this;
    }


    protected override async void OnAppearing()
    {
        base.OnAppearing();

        _lightThemeService.ActivatePage(this);
        await LoadProductsAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _lightThemeService.DeactivatePage(this);
    }

}
