using System;
using System.Collections.Generic;
using System.Text;

namespace Allegio
{
    public partial class Ulubione : ContentPage
    {
        private async void OnKoszykClicked(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync(nameof(Koszyk));
        }
        private async void OnWiecejClicked(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync(nameof(Wiecej));
        }

        private async void OnProfilClicked(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync(nameof(Profil));
        }
    }
}
