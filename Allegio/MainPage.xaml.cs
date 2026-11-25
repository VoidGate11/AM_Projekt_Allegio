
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
            var displayProducts = products.Select(product => new Produkty
            {
                Nazwa = product.Nazwa,
                Cena = product.Cena,
                Opis = product.Opis,
                Stan = string.Empty,
                Image = string.IsNullOrWhiteSpace(product.ImageBase64)
                    ? null
                    : ImageSource.FromStream(() =>
                        new MemoryStream(Convert.FromBase64String(product.ImageBase64)))
            }).ToList();

            Produkty.Clear();
            foreach (var product in displayProducts)
                Produkty.Add(product);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Błąd",
                $"Nie udało się pobrać produktów: {ex.Message}",
                "OK");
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
