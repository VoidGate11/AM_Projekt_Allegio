using System.Collections.ObjectModel;
namespace Allegio;

public partial class Koszyk : ContentPage
{
    private readonly ILightSensorService _lightSensor;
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
    private void UpdateBackgroundColor(float lux)
    {
        Color color;

        if (lux <= 50)
            color = Colors.Black;
        else if (lux <= 200)
            color = Colors.DarkGray;
        else if (lux <= 500)
            color = Colors.White;
        else if (lux <= 5000)
            color = Colors.White;
        else
            color = Colors.Orange;

        MainThread.BeginInvokeOnMainThread(() =>
        {
            BackgroundColor = color;
        });
    }

    public Koszyk(ILightSensorService lightSensor)
    {
        InitializeComponent();

        _lightSensor = lightSensor;

        BindingContext = this;

        _lightSensor.LightChanged += (sender, lux) =>
        {
            UpdateBackgroundColor(lux);
        };

        _lightSensor.Start();
    }
    private void OnLightChanged(object sender, float lux)
    {
        UpdateBackgroundColor(lux);
    }
    protected override void OnAppearing()
    {
        base.OnAppearing();

        _lightSensor.LightChanged += OnLightChanged;
        _lightSensor.Start();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        _lightSensor.LightChanged -= OnLightChanged;
        _lightSensor.Stop();
    }
}