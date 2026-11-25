using Allegio.Services;

namespace Allegio;

public sealed class StartupPage : ContentPage
{
    private readonly FirebaseAuthService _authService;
    private bool _checkedSession;

    public StartupPage(FirebaseAuthService authService)
    {
        _authService = authService;
        BackgroundColor = Color.FromArgb("#F3F5F9");

        Content = new VerticalStackLayout
        {
            VerticalOptions = LayoutOptions.Center,
            HorizontalOptions = LayoutOptions.Center,
            Spacing = 15,
            Children =
            {
                new ActivityIndicator
                {
                    IsRunning = true,
                    Color = Color.FromArgb("#3157C8")
                },
                new Label
                {
                    Text = "Sprawdzanie sesji...",
                    TextColor = Color.FromArgb("#202A44"),
                    FontSize = 16
                }
            }
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_checkedSession)
            return;

        _checkedSession = true;

        try
        {
            await FirebaseConfig.LoadAsync();
            bool isLoggedIn = await _authService.IsLoggedInAsync();

            if (Application.Current is App app)
            {
                if (isLoggedIn)
                    app.ShowMainShell();
                else
                    app.ShowLoginPage();
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Błąd konfiguracji", ex.Message, "OK");

            if (Application.Current is App app)
                app.ShowLoginPage();
        }
    }
}