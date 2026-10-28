
using System.Collections.ObjectModel;


//using Xamarin.KotlinX.Coroutines.Channels;

namespace Allegio;

public partial class MainPage : ContentPage
{
    public ObservableCollection<Produkty> Produkty { get; } = new();

    public MainPage()
    {
        InitializeComponent();

        BindingContext = this;


        Produkty.Add(new Produkty
        {
            Nazwa = "MACBOOK AIR 13'",
            Cena = 4000m,
            Image = "test.jpg"
        });

        Produkty.Add(new Produkty
        {
            Nazwa = "MACBOOK AIR 13'",
            Cena = 4000m,
            Image = "test.jpg"
        });

        Produkty.Add(new Produkty
        {
            Nazwa = "MACBOOK AIR 13'",
            Cena = 4000m,
            Image = "test.jpg"
        });

        Produkty.Add(new Produkty
        {
            Nazwa = "MACBOOK AIR 13'",
            Cena = 4000m,
            Image = "test.jpg"
        });

        Produkty.Add(new Produkty
        {
            Nazwa = "MACBOOK AIR 13'",
            Cena = 4000m,
            Image = "test.jpg"
        });

        Produkty.Add(new Produkty
        {
            Nazwa = "MACBOOK AIR 13'",
            Cena = 4000m,
            Image = "test.jpg"
        });

        Produkty.Add(new Produkty
        {
            Nazwa = "MACBOOK AIR 13'",
            Cena = 4000m,
            Image = "test.jpg"
        });
        Produkty.Add(new Produkty
        {
            Nazwa = "MACBOOK AIR 13'",
            Cena = 4000m,
            Image = "test.jpg"
        });
        Produkty.Add(new Produkty
        {
            Nazwa = "MACBOOK AIR 13'",
            Cena = 4000m,
            Image = "test.jpg"
        });
    }
}
