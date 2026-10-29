using System;
using System.Collections.Generic;
using System.Text;

namespace Allegio
{
    public partial class Profil : ContentPage
    {
        private async void OnUlubioneClicked(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync(nameof(Ulubione));
        }
        private async void OnWiecejClicked(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync(nameof(Wiecej));
        }
        //private async void OnKoszykClicked(object sender, EventArgs e)
        //{
        //    await Shell.Current.GoToAsync(nameof(Koszyk));
        //}
    }
}
