using System.Globalization;
using Allegio.Models;
using Allegio.Services;
using Microsoft.Maui.Media;
using SkiaSharp;

namespace Allegio;

public partial class AddProductPage : ContentPage
{
    private readonly FirebaseDatabaseService _databaseService;
    private readonly LightThemeService _lightThemeService;
    private string _imageBase64 = string.Empty;

    public AddProductPage(
        FirebaseDatabaseService databaseService,
        LightThemeService lightThemeService)
    {
        InitializeComponent();
        _databaseService = databaseService;
        _lightThemeService = lightThemeService;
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

    private async void OnChooseImageClicked(object sender, EventArgs e)
    {
        try
        {
            var result = await MediaPicker.Default.PickPhotoAsync();
            if (result == null) return;

            using var stream = await result.OpenReadAsync();
            using var originalBitmap = SKBitmap.Decode(stream);
            if (originalBitmap == null) throw new Exception("Nie udało się odczytać zdjęcia.");

            // Skalujemy zachowując proporcje (maksymalny wymiar to np. 500px)
            int maxDimension = 500;
            float scale = Math.Min((float)maxDimension / originalBitmap.Width, (float)maxDimension / originalBitmap.Height);

            // Jeśli obrazek jest mniejszy niż 500px, zostawiamy oryginalny rozmiar
            if (scale > 1) scale = 1;

            int newWidth = (int)(originalBitmap.Width * scale);
            int newHeight = (int)(originalBitmap.Height * scale);

            var info = new SKImageInfo(newWidth, newHeight);
            using var resizedBitmap = new SKBitmap(info);

            using (var canvas = new SKCanvas(resizedBitmap))
            {
                canvas.Clear(SKColors.White);

                // Użycie SKSamplingOptions zamiast przestarzałego SKFilterQuality w SKPaint
                using var paint = new SKPaint
                {
                    IsAntialias = true
                };

                // Opcje próbkowania odpowiadające wysokiej jakości (np. filtr liniowy z mipmapami)
                var samplingOptions = new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear);

                canvas.DrawBitmap(originalBitmap, new SKRect(0, 0, newWidth, newHeight), samplingOptions, paint);
            }

            using var image = SKImage.FromBitmap(resizedBitmap);
            using var encodedImage = image.Encode(SKEncodedImageFormat.Jpeg, 80);
            if (encodedImage == null) throw new Exception("Nie udało się skompresować zdjęcia.");

            byte[] imageBytes = encodedImage.ToArray();
            _imageBase64 = Convert.ToBase64String(imageBytes);

            // Wyświetlenie podglądu
            ProductImageView.Source = ImageSource.FromStream(() => new MemoryStream(imageBytes));
        }
        catch (Exception ex)
        {
            await DisplayAlert("Błąd", $"Nie udało się wybrać zdjęcia: {ex.Message}", "OK");
        }
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        string name = NameEntry.Text?.Trim() ?? "";
        string priceText = PriceEntry.Text?.Trim() ?? "";
        string description = DescriptionEditor.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(name))
        {
            ShowMessage("Wpisz nazwę produktu.");
            return;
        }

        priceText = priceText.Replace(',', '.');
        if (string.IsNullOrWhiteSpace(priceText) || !decimal.TryParse(priceText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal price))
        {
            ShowMessage("Wpisz poprawną cenę (np. 4.99).");
            return;
        }

        SetLoading(true);

        try
        {
            var product = new ProductModel
            {
                Nazwa = name,
                Cena = price,
                Opis = description,
                ImageBase64 = _imageBase64
            };

            bool success = await _databaseService.AddProductAsync(product);

            if (success)
            {
                await Shell.Current.GoToAsync("..");
            }
            else
            {
                ShowMessage("Nie udało się zapisać produktu w bazie.");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Szczegóły błędu", ex.Message, "OK");
        }
        finally
        {
            SetLoading(false);
        }
    }

    private async void OnCancelClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }

    private void SetLoading(bool isLoading)
    {
        SaveButton.IsEnabled = !isLoading;
        CancelButton.IsEnabled = !isLoading;
        LoadingIndicator.IsVisible = isLoading;
        LoadingIndicator.IsRunning = isLoading;
    }

    private void ShowMessage(string message)
    {
        StatusLabel.Text = message;
    }
}