using System.Collections.ObjectModel;
using Allegio.Services;

namespace Allegio;

public partial class Ulubione : ContentPage
{
    private readonly LightThemeService _lightThemeService;
    public ObservableCollection<Produkty> Produkty { get; } = new();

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

    private async void OnMainClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//MainPage");
    }
    public Ulubione(LightThemeService lightThemeService)
    {
        InitializeComponent();

        _lightThemeService = lightThemeService;
        BindingContext = this;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _lightThemeService.ActivatePage(this);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _lightThemeService.DeactivatePage(this);
    }

}