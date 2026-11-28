using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Allegio.Models;
using Allegio.Services;

namespace Allegio;

public partial class ProductDetailsPage : ContentPage, IQueryAttributable, INotifyPropertyChanged
{
    private readonly FirebaseDatabaseService _databaseService;
    private readonly LightThemeService _lightThemeService;
    private string? _loadedProductId;
    private ProductModel? _product;
    private bool _isFavorite;
    private bool _isAddingToCart;
    private bool _isChangingFavorite;
    private bool _isLoadingSimilarProducts;
    private string _similarProductsMessage = "Nie znaleziono podobnych produktów.";

    public ObservableCollection<ProductModel> SimilarProducts { get; } = new();
    public ObservableCollection<ImageSource> ProductImages { get; } = new();
    public bool HasProductGallery => ProductImages.Count > 1;
    public bool HasSingleProductImage => ProductImages.Count == 1;

    public ProductModel? Product
    {
        get => _product;
        private set
        {
            _product = value;
            OnPropertyChanged();
        }
    }

    public bool IsFavorite
    {
        get => _isFavorite;
        private set
        {
            if (_isFavorite == value)
                return;

            _isFavorite = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(FavoriteButtonText));
        }
    }

    public string FavoriteButtonText => IsFavorite ? "Usuń z ulubionych" : "Dodaj do ulubionych";
    public bool CanAddToCart => !_isAddingToCart && Product is not null;
    public bool CanChangeFavorite => !_isChangingFavorite && Product is not null;
    public bool IsLoadingSimilarProducts
    {
        get => _isLoadingSimilarProducts;
        private set
        {
            if (_isLoadingSimilarProducts == value)
                return;

            _isLoadingSimilarProducts = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasNoSimilarProducts));
        }
    }

    public bool HasSimilarProducts => SimilarProducts.Count > 0;
    public bool HasNoSimilarProducts => !IsLoadingSimilarProducts && !HasSimilarProducts;
    public string SimilarProductsMessage
    {
        get => _similarProductsMessage;
        private set
        {
            _similarProductsMessage = value;
            OnPropertyChanged();
        }
    }

    public new event PropertyChangedEventHandler? PropertyChanged;

    public ProductDetailsPage(FirebaseDatabaseService databaseService, LightThemeService lightThemeService)
    {
        InitializeComponent();
        _databaseService = databaseService;
        _lightThemeService = lightThemeService;
        BindingContext = this;
        SimilarProducts.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasSimilarProducts));
            OnPropertyChanged(nameof(HasNoSimilarProducts));
        };
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (!query.TryGetValue("Product", out var value) || value is not ProductModel product)
        {
            Product = null;
            _loadedProductId = null;
            return;
        }

        ProductImages.Clear();
        var imageData = new List<string>();
        if (!string.IsNullOrWhiteSpace(product.ImageBase64))
            imageData.Add(product.ImageBase64);

        foreach (string image in (product.ImagesBase64 ?? new List<string>()).Where(image => !string.IsNullOrWhiteSpace(image)))
        {
            if (!imageData.Contains(image, StringComparer.Ordinal))
                imageData.Add(image);
        }

        foreach (string image in imageData)
            ProductImages.Add(CreateImageSource(image)!);

        product.DisplayImage = ProductImages.FirstOrDefault();
        Product = product;
        IsFavorite = false;
        _loadedProductId = null;
        SimilarProducts.Clear();
        OnPropertyChanged(nameof(HasProductGallery));
        OnPropertyChanged(nameof(HasSingleProductImage));
        SimilarProductsMessage = "Nie znaleziono podobnych produktów.";
        OnPropertyChanged(nameof(CanAddToCart));
        OnPropertyChanged(nameof(CanChangeFavorite));
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _lightThemeService.ActivatePage(this);

        if (Product is null)
        {
            await DisplayAlertAsync("Produkt", "Nie przekazano danych produktu.", "OK");
            await Shell.Current.GoToAsync("..");
            return;
        }

        if (string.Equals(_loadedProductId, Product.Id, StringComparison.Ordinal))
            return;

        _loadedProductId = Product.Id;
        await LoadDetailsAsync(Product);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _lightThemeService.DeactivatePage(this);
    }

    private async Task LoadDetailsAsync(ProductModel product)
    {
        IsLoadingSimilarProducts = true;
        SimilarProductsMessage = "Nie znaleziono podobnych produktów.";
        try
        {
            try
            {
                var favoriteIds = await _databaseService.GetFavoriteProductIdsAsync();
                IsFavorite = product.Id is not null && favoriteIds.Contains(product.Id);
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("Ulubione", $"Nie udało się sprawdzić ulubionych: {ex.Message}", "OK");
            }

            var similarProducts = await _databaseService.GetSimilarProductsAsync(product, 10);
            SimilarProducts.Clear();
            foreach (var similarProduct in similarProducts)
            {
                similarProduct.DisplayImage = CreateImageSource(similarProduct.ImageBase64);
                SimilarProducts.Add(similarProduct);
            }
        }
        catch (Exception ex)
        {
            SimilarProductsMessage = "Nie udało się pobrać podobnych produktów.";
            await DisplayAlertAsync("Podobne produkty", $"Nie udało się pobrać produktów: {ex.Message}", "OK");
        }
        finally
        {
            IsLoadingSimilarProducts = false;
            OnPropertyChanged(nameof(HasSimilarProducts));
            OnPropertyChanged(nameof(HasNoSimilarProducts));
        }
    }

    private async void OnAddToCartClicked(object sender, EventArgs e)
    {
        if (Product?.Id is not { Length: > 0 } productId || _isAddingToCart)
            return;

        _isAddingToCart = true;
        OnPropertyChanged(nameof(CanAddToCart));
        try
        {
            int quantity = await _databaseService.AddToCartAsync(productId);
            await DisplayAlertAsync("Koszyk", $"Dodano produkt. Ilość w koszyku: {quantity}.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Koszyk", $"Nie udało się zapisać produktu: {ex.Message}", "OK");
        }
        finally
        {
            _isAddingToCart = false;
            OnPropertyChanged(nameof(CanAddToCart));
        }
    }

    private async void OnFavoriteClicked(object sender, EventArgs e)
    {
        if (Product?.Id is not { Length: > 0 } productId || _isChangingFavorite)
            return;

        _isChangingFavorite = true;
        OnPropertyChanged(nameof(CanChangeFavorite));
        try
        {
            bool newFavoriteState = !IsFavorite;
            await _databaseService.SetFavoriteAsync(productId, newFavoriteState);
            IsFavorite = newFavoriteState;
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Ulubione", $"Nie udało się zapisać zmiany: {ex.Message}", "OK");
        }
        finally
        {
            _isChangingFavorite = false;
            OnPropertyChanged(nameof(CanChangeFavorite));
        }
    }

    private async void OnSimilarProductTapped(object sender, TappedEventArgs e)
    {
        if (sender is not BindableObject { BindingContext: ProductModel { Id: not null } product })
            return;

        await Shell.Current.GoToAsync(nameof(ProductDetailsPage), new Dictionary<string, object>
        {
            ["Product"] = product
        });
    }

    private static ImageSource? CreateImageSource(string? imageBase64) =>
        string.IsNullOrWhiteSpace(imageBase64)
            ? null
            : ImageSource.FromStream(() => new MemoryStream(Convert.FromBase64String(imageBase64)));

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
