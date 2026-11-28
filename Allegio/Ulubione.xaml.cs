using System.Collections.ObjectModel;
using Allegio.Services;

namespace Allegio;

public partial class Ulubione : ContentPage
{
    private readonly LightThemeService _lightThemeService;
    private readonly FirebaseDatabaseService _databaseService;

    public ObservableCollection<Produkty> Produkty { get; } = new();

    public Ulubione(LightThemeService lightThemeService, FirebaseDatabaseService databaseService)
    {
        InitializeComponent();
        _lightThemeService = lightThemeService;
        _databaseService = databaseService;
        BindingContext = this;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _lightThemeService.ActivatePage(this);
        await LoadFavoritesAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _lightThemeService.DeactivatePage(this);
    }

    private async Task LoadFavoritesAsync()
    {
        try
        {
            var favoriteIds = await _databaseService.GetFavoriteProductIdsAsync();
            var products = await _databaseService.GetProductsAsync();

            Produkty.Clear();
            foreach (var product in products.Where(product => product.Id is not null && favoriteIds.Contains(product.Id)))
            {
                Produkty.Add(new Produkty
                {
                    Id = product.Id!,
                    Nazwa = product.Nazwa,
                    Cena = product.Cena,
                    Opis = product.Opis,
                    ProductModel = product,
                    IsFavorite = true,
                    Image = string.IsNullOrWhiteSpace(product.ImageBase64)
                        ? null
                        : ImageSource.FromStream(() => new MemoryStream(Convert.FromBase64String(product.ImageBase64)))
                });
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Ulubione", $"Nie udało się pobrać ulubionych z Firebase: {ex.Message}", "OK");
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

    private async void OnRemoveFavoriteClicked(object sender, EventArgs e)
    {
        if (sender is not Button { BindingContext: Produkty product })
            return;

        try
        {
            await _databaseService.SetFavoriteAsync(product.Id, false);
            Produkty.Remove(product);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Ulubione", $"Nie udało się usunąć produktu: {ex.Message}", "OK");
        }
    }

    private async void OnAddToCartClicked(object sender, EventArgs e)
    {
        if (sender is not Button { BindingContext: Produkty product })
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

    private async void OnKoszykClicked(object sender, EventArgs e) => await Shell.Current.GoToAsync(nameof(Koszyk));
    private async void OnProfilClicked(object sender, EventArgs e) => await Shell.Current.GoToAsync(nameof(Profil));
    private async void OnWiecejClicked(object sender, EventArgs e) => await Shell.Current.GoToAsync(nameof(Wiecej));
    private async void OnMainClicked(object sender, EventArgs e) => await Shell.Current.GoToAsync("//MainPage");
}