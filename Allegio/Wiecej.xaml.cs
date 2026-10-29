using System;
using System.Collections.Generic;
using System.Text;

namespace Allegio
{
    public partial class Wiecej : ContentPage
    {
        public Wiecej()
        {
            InitializeComponent();
        }
        private async void OnUlubioneClicked(object sender, EventArgs e)
            {
                await Shell.Current.GoToAsync(nameof(Ulubione));
            }
            private async void OnProfilClicked(object sender, EventArgs e)
            {
                await Shell.Current.GoToAsync(nameof(Profil));
            }
            private async void OnKoszykClicked(object sender, EventArgs e)
            {
                await Shell.Current.GoToAsync(nameof(Koszyk));
            }

        }
    }



