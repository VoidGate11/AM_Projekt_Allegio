using System;
using System.Collections.Generic;
using System.Text;

using System.Collections.ObjectModel;
using Allegio.Services;

namespace Allegio
{
    public partial class Wiecej : ContentPage
    {
        private readonly LightThemeService _lightThemeService;
        public Wiecej(LightThemeService lightThemeService)
        {
            InitializeComponent();
            _lightThemeService = lightThemeService;
            BindingContext = this;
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
        private async void OnMainClicked(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync("//MainPage");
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
    }



