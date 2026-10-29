
namespace Allegio
{
    public partial class Profil : ContentPage
    {
        public Profil()
        {
            InitializeComponent();
        }

        private async void OnKoszykClicked(object sender, EventArgs e)
        {
        }

        private async void OnProfilClicked(object sender, EventArgs e){

            await Shell.Current.GoToAsync(nameof(Profil));
        }
    }
}
