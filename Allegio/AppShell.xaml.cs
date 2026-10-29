namespace Allegio
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            Routing.RegisterRoute(
            nameof(Koszyk),
            typeof(Koszyk));

            Routing.RegisterRoute(
            nameof(Profil),
            typeof(Profil));

            Routing.RegisterRoute(
            nameof(Wiecej),
            typeof(Wiecej));

            Routing.RegisterRoute(
            nameof(Ulubione),
            typeof(Ulubione));
        }
    }
}
