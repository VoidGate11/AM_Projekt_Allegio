using Allegio.Services;
using Microsoft.Maui.Media;
using SkiaSharp;

namespace Allegio;

public partial class Profil : ContentPage
{
    private readonly FirebaseAuthService _authService;
    private readonly FirebaseDatabaseService _databaseService;
    private readonly LightThemeService _lightThemeService;

    public Profil(
        FirebaseAuthService authService,
        FirebaseDatabaseService databaseService,
        LightThemeService lightThemeService)
    {
        InitializeComponent();
        _authService = authService;
        _databaseService = databaseService;
        _lightThemeService = lightThemeService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _lightThemeService.ActivatePage(this);
        await LoadUserProfileAsync();
    }

    private async Task LoadUserProfileAsync()
    {
        ProfileLoadingIndicator.IsVisible = true;
        ProfileLoadingIndicator.IsRunning = true;
        ProfileStatusLabel.Text = string.Empty;

        try
        {
            var profile = await _databaseService.GetUserProfileAsync();

            if (profile == null)
            {
                ProfileStatusLabel.Text = "Nie znaleziono profilu użytkownika.";
                return;
            }

            UserNameLabel.Text = profile.Nazwa;
            UserEmailLabel.Text = profile.Email;
            UserRoleLabel.Text = profile.Rola;

            if (DateTimeOffset.TryParse(profile.DataStworzenia, out var createdDate))
                UserCreatedLabel.Text = createdDate.ToLocalTime().ToString("dd.MM.yyyy HH:mm");
            else
                UserCreatedLabel.Text = profile.DataStworzenia;

            if (!string.IsNullOrEmpty(profile.ProfileImageBase64))
            {
                byte[] imageBytes = Convert.FromBase64String(profile.ProfileImageBase64);
                ProfileImage.Source = ImageSource.FromStream(() => new MemoryStream(imageBytes));
            }
        }
        catch (Exception)
        {
            ProfileStatusLabel.Text = "Nie udało się pobrać danych profilu.";
        }
        finally
        {
            ProfileLoadingIndicator.IsRunning = false;
            ProfileLoadingIndicator.IsVisible = false;
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _lightThemeService.DeactivatePage(this);
    }

    private async void OnChooseImageClicked(object sender, EventArgs e)
    {
        try
        {
            var result = await MediaPicker.Default.PickPhotoAsync();
            if (result == null)
                return;

            using var stream = await result.OpenReadAsync();
            using var originalBitmap = SKBitmap.Decode(stream);
            if (originalBitmap == null)
                throw new Exception("Nie udało się odczytać zdjęcia.");

            int cropSize = Math.Min(originalBitmap.Width, originalBitmap.Height);
            int cropX = (originalBitmap.Width - cropSize) / 2;
            int cropY = (originalBitmap.Height - cropSize) / 2;

            var sourceRect = new SKRect(cropX, cropY, cropX + cropSize, cropY + cropSize);
            var destinationRect = new SKRect(0, 0, 256, 256);

            using var resizedBitmap = new SKBitmap(256, 256);
            using (var canvas = new SKCanvas(resizedBitmap))
            {
                canvas.Clear(SKColors.White);
                using var paint = new SKPaint { IsAntialias = true };
                canvas.DrawBitmap(originalBitmap, sourceRect, destinationRect, paint);
            }

            using var image = SKImage.FromBitmap(resizedBitmap);
            using var encodedImage = image.Encode(SKEncodedImageFormat.Jpeg, 75);
            if (encodedImage == null)
                throw new Exception("Nie udało się skompresować zdjęcia.");

            byte[] imageBytes = encodedImage.ToArray();
            string imageBase64 = Convert.ToBase64String(imageBytes);

            await _databaseService.SaveProfileImageAsync(imageBase64);

            ProfileImage.Source = ImageSource.FromStream(() => new MemoryStream(imageBytes));
            ProfileStatusLabel.Text = "Zdjęcie profilowe zostało zapisane.";
        }
        catch (Exception ex)
        {
            await DisplayAlert("Błąd", $"Nie udało się zapisać zdjęcia: {ex.Message}", "OK");
        }
    }

    private async void OnBackToMainClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//MainPage");
    }

    private async void OnLogoutClicked(object sender, EventArgs e)
    {
        await _authService.LogoutAsync();

        if (Application.Current is App app)
            app.ShowLoginPage();
    }
}