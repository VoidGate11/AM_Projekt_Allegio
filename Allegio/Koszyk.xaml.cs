using System.Collections.ObjectModel;
using Allegio.Services;

namespace Allegio;

public partial class Koszyk : ContentPage
{
    private readonly LightThemeService _lightThemeService;
    public ObservableCollection<Produkty> Produkty { get; } = new();

    private async void OnMainClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//MainPage");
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
    public Koszyk(LightThemeService lightThemeService)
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