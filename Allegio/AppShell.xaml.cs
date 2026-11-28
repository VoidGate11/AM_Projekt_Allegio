namespace Allegio;

public partial class AppShell : Shell
{
    public AppShell(MainPage mainPage)
    {
        InitializeComponent();
        mainPageContent.Content = mainPage;

        Routing.RegisterRoute(
            nameof(Koszyk),
            typeof(Koszyk));

        Routing.RegisterRoute(
            nameof(AddProductPage),
            typeof(AddProductPage));

        Routing.RegisterRoute(
            nameof(Profil),
            typeof(Profil));

        Routing.RegisterRoute(
            nameof(Wiecej),
            typeof(Wiecej));

        Routing.RegisterRoute(
            nameof(Ulubione),
            typeof(Ulubione));

        Routing.RegisterRoute(
            nameof(ProductDetailsPage),
            typeof(ProductDetailsPage));
    }
}
