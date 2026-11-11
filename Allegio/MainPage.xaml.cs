
using System.Collections.ObjectModel;


//using Xamarin.KotlinX.Coroutines.Channels;

namespace Allegio;

public partial class MainPage : ContentPage
{
    private readonly ILightSensorService _lightSensor;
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
            color = Colors.White;
        else if (lux <= 500)
            color = Colors.Green;
        else if (lux <= 5000)
            color = Colors.Yellow;
        else
            color = Colors.Orange;

        MainThread.BeginInvokeOnMainThread(() =>
        {
            BackgroundColor = color;
        });
    }

    public MainPage(ILightSensorService lightSensor)
    {
        InitializeComponent();

        _lightSensor = lightSensor;

        BindingContext = this;



        BindingContext = this;


        Produkty.Add(new Produkty
        {
            Nazwa = "MACBOOK AIR 13'",
            Cena = 4000m,
            Image = "test.jpg",
            Stan = "Stan jak nowy",
            Opis = "nie przyjmujemy zwroty"
        });

        Produkty.Add(new Produkty
        {
            Nazwa = "Acer Nitro",
            Cena = 4000m,
            Image = "lapt.jpg",
            Stan = "Stan jak nowy"
        });

        Produkty.Add(new Produkty
        {
            Nazwa = "MAC PRO",
            Cena = 4000m,
            Image = "test2.jpg",
            Stan = "Stan jak nowy"
        });

        Produkty.Add(new Produkty
        {
            Nazwa = "Komputer Gamingowy",
            Cena = 4000m,
            Image = "test3.jpg"
        });

        Produkty.Add(new Produkty
        {
            Nazwa = "PlayStation 5",
            Cena = 4000m,
            Image = "ps5.jpg"
        });

        Produkty.Add(new Produkty
        {
            Nazwa = "Rtx 9090",
            Cena = 4000m,
            Image = "rtx9090.jpg"
        });

    }


    private void OnLightChanged(object? sender, float lux)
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
