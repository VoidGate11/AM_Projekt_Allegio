using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Allegio.Models;

namespace Allegio.Services;

public class FirebaseDatabaseService
{
    private static readonly JsonSerializerOptions FirebaseJsonOptions = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _httpClient;
    private readonly FirebaseAuthService _authService;
    private readonly SemaphoreSlim _productsCacheLoadLock = new(1, 1);
    private readonly object _productsCacheSync = new();
    private List<ProductModel>? _productsCache;
    private DateTimeOffset _productsCacheExpiresAt;

    public FirebaseDatabaseService(
        HttpClient httpClient,
        FirebaseAuthService authService)
    {
        _httpClient = httpClient;
        _authService = authService;
    }

    public async Task CreateUserProfileAsync(string customName = "")
    {
        string? userId = _authService.UserId;
        string? email = _authService.Email;

        if (string.IsNullOrEmpty(userId) ||
            string.IsNullOrEmpty(email))
        {
            throw new Exception("Brak danych zalogowanego użytkownika.");
        }

        string? token = await _authService.GetIdTokenAsync();

        if (string.IsNullOrEmpty(token))
        {
            throw new Exception("Nie udało się pobrać tokenu Firebase.");
        }

        string url =
            $"{FirebaseConfig.DatabaseUrl}/users/{userId}.json?auth={token}";

        var existingProfile =
            await _httpClient.GetFromJsonAsync<UserModel>(url);

        if (existingProfile != null)
            return;

        var profile = new UserModel
        {
            Email = email,
            Nazwa = string.IsNullOrWhiteSpace(customName) ? email.Split('@')[0] : customName,
            Rola = "Klient",
            ProfileImageBase64 = string.Empty,
            DataStworzenia = DateTime.UtcNow.ToString("dd.MM.yyyy HH:mm:ss")
        };

        var response = await _httpClient.PutAsJsonAsync(url, profile);

        response.EnsureSuccessStatusCode();
    }

    public async Task<UserModel?> GetUserProfileAsync()
    {
        string? userId = _authService.UserId;

        if (string.IsNullOrEmpty(userId))
            return null;

        string? token = await _authService.GetIdTokenAsync();

        if (string.IsNullOrEmpty(token))
            return null;

        string url =
            $"{FirebaseConfig.DatabaseUrl}/users/{userId}.json?auth={token}";

        return await _httpClient.GetFromJsonAsync<UserModel>(url);
    }

    public async Task SaveProfileImageAsync(string imageBase64)
    {
        string? userId = _authService.UserId;

        if (string.IsNullOrEmpty(userId))
            throw new Exception("Brak zalogowanego użytkownika.");

        string? token = await _authService.GetIdTokenAsync();

        if (string.IsNullOrEmpty(token))
            throw new Exception("Nie udało się pobrać tokenu Firebase.");

        string url =
            $"{FirebaseConfig.DatabaseUrl}/users/{userId}/profileImageBase64.json?auth={token}";

        var response = await _httpClient.PutAsJsonAsync(url, imageBase64);

        response.EnsureSuccessStatusCode();
    }

    // ==========================================
    // SEKCJA PRODUKTÓW
    // ==========================================

    public async Task<bool> AddProductAsync(ProductModel product)
    {
        string? token = await _authService.GetIdTokenAsync();
        if (string.IsNullOrEmpty(token))
            throw new Exception("Nie udało się pobrać tokenu Firebase.");

        // Usunięto {userId} – teraz produkt trafia do wspólnej bazy produktów
        string url = $"{FirebaseConfig.DatabaseUrl}/products.json?auth={token}";

        product.DataStworzenia = DateTime.UtcNow.ToString("dd.MM.yyyy HH:mm:ss");

        var response = await _httpClient.PostAsJsonAsync(url, product);
        if (response.IsSuccessStatusCode)
            InvalidateProductsCache();

        return response.IsSuccessStatusCode;
    }

    public async Task<List<ProductModel>> GetProductsAsync()
    {
        if (TryGetCachedProducts(out var cachedProducts))
            return cachedProducts;

        await _productsCacheLoadLock.WaitAsync();
        try
        {
            if (TryGetCachedProducts(out cachedProducts))
                return cachedProducts;

            string? token = await _authService.GetIdTokenAsync();
            if (string.IsNullOrEmpty(token))
                throw new InvalidOperationException("Nie udało się pobrać tokenu Firebase.");

            string url = $"{FirebaseConfig.DatabaseUrl}/products.json?auth={token}";
            var productsDict = await _httpClient.GetFromJsonAsync<Dictionary<string, ProductModel>>(url);
            var productList = productsDict is null
                ? new List<ProductModel>()
                : productsDict
                    .Where(entry => entry.Value is not null)
                    .Select(entry =>
                    {
                        entry.Value.Id = entry.Key;
                        return entry.Value;
                    })
                    .ToList();

            lock (_productsCacheSync)
            {
                _productsCache = productList;
                _productsCacheExpiresAt = DateTimeOffset.UtcNow.AddMinutes(2);
            }

            return new List<ProductModel>(productList);
        }
        finally
        {
            _productsCacheLoadLock.Release();
        }
    }

    public async Task<List<ProductModel>> GetSimilarProductsAsync(ProductModel product, int maxResults = 10)
    {
        ArgumentNullException.ThrowIfNull(product);
        if (maxResults <= 0)
            return new List<ProductModel>();

        var currentNameWords = GetWords(product.Nazwa);
        var currentDescriptionWords = GetWords(product.Opis);
        var currentTags = GetTagSet(product.Tags);
        var candidates = await GetProductsAsync();
        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        var ranked = new List<(ProductModel Product, int Score)>();

        foreach (var candidate in candidates)
        {
            if (string.IsNullOrWhiteSpace(candidate.Id) ||
                string.Equals(candidate.Id, product.Id, StringComparison.Ordinal) ||
                !seenIds.Add(candidate.Id))
            {
                continue;
            }

            var candidateTags = GetTagSet(candidate.Tags);
            int score = currentTags.Intersect(candidateTags, StringComparer.OrdinalIgnoreCase).Count() * 5;
            score += currentNameWords.Intersect(GetWords(candidate.Nazwa), StringComparer.OrdinalIgnoreCase).Count() * 3;
            score += currentDescriptionWords.Intersect(GetWords(candidate.Opis), StringComparer.OrdinalIgnoreCase).Count();

            if (score > 0)
                ranked.Add((candidate, score));
        }

        return ranked
            .OrderByDescending(item => item.Score)
            .ThenBy(item => item.Product.Nazwa, StringComparer.OrdinalIgnoreCase)
            .Take(maxResults)
            .Select(item => item.Product)
            .ToList();
    }

    private bool TryGetCachedProducts(out List<ProductModel> products)
    {
        lock (_productsCacheSync)
        {
            if (_productsCache is not null && DateTimeOffset.UtcNow < _productsCacheExpiresAt)
            {
                products = new List<ProductModel>(_productsCache);
                return true;
            }
        }

        products = new List<ProductModel>();
        return false;
    }

    private void InvalidateProductsCache()
    {
        lock (_productsCacheSync)
        {
            _productsCache = null;
            _productsCacheExpiresAt = default;
        }
    }

    private static HashSet<string> GetWords(string? text) =>
        Regex.Matches(text ?? string.Empty, @"[\p{L}\p{N}]{3,}")
            .Select(match => match.Value.ToLowerInvariant())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    private static HashSet<string> GetTagSet(IEnumerable<string>? tags) =>
        (tags ?? Enumerable.Empty<string>())
            .Where(tag => !string.IsNullOrWhiteSpace(tag))
            .Select(tag => tag.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    public async Task<bool> DeleteProductAsync(string productId)
    {
        string? token = await _authService.GetIdTokenAsync();
        if (string.IsNullOrEmpty(token))
            throw new Exception("Nie udało się pobrać tokenu Firebase.");

        // Usuwamy ze wspólnego węzła po ID produktu
        string url = $"{FirebaseConfig.DatabaseUrl}/products/{productId}.json?auth={token}";

        var response = await _httpClient.DeleteAsync(url);
        if (response.IsSuccessStatusCode)
            InvalidateProductsCache();

        return response.IsSuccessStatusCode;
    }

    public async Task<HashSet<string>> GetFavoriteProductIdsAsync()
    {
        string url = await GetUserDataUrlAsync("favorites");
        var favorites = await _httpClient.GetFromJsonAsync<Dictionary<string, bool>>(url);

        return favorites is null
            ? new HashSet<string>(StringComparer.Ordinal)
            : favorites.Where(entry => entry.Value)
                .Select(entry => entry.Key)
                .ToHashSet(StringComparer.Ordinal);
    }

    public async Task SetFavoriteAsync(string productId, bool isFavorite)
    {
        ValidateProductId(productId);
        string url = await GetUserDataUrlAsync($"favorites/{Uri.EscapeDataString(productId)}");

        using var response = isFavorite
            ? await _httpClient.PutAsJsonAsync(url, true)
            : await _httpClient.DeleteAsync(url);
        response.EnsureSuccessStatusCode();
    }

    public async Task<Dictionary<string, CartItemModel>> GetCartItemsAsync()
    {
        string url = await GetUserDataUrlAsync("cart");
        var items = await _httpClient.GetFromJsonAsync<Dictionary<string, CartItemModel>>(url);

        if (items is null)
            return new Dictionary<string, CartItemModel>(StringComparer.Ordinal);

        return items
            .Where(entry => entry.Value is not null && entry.Value.Quantity > 0)
            .ToDictionary(
                entry => entry.Key,
                entry =>
                {
                    entry.Value.ProductId = entry.Key;
                    return entry.Value;
                },
                StringComparer.Ordinal);
    }

    public Task<int> AddToCartAsync(string productId) =>
        ChangeCartItemQuantityAsync(productId, 1);

    public async Task<int> ChangeCartItemQuantityAsync(string productId, int quantityChange)
    {
        ValidateProductId(productId);
        string url = await GetUserDataUrlAsync($"cart/{Uri.EscapeDataString(productId)}");
        System.Diagnostics.Debug.WriteLine($"[FirebaseCart] Begin quantity update. HasUserId={!string.IsNullOrWhiteSpace(_authService.UserId)}, ProductId='{productId}', Delta={quantityChange}");

        for (int attempt = 0; attempt < 5; attempt++)
        {
            System.Diagnostics.Debug.WriteLine($"[FirebaseCart] Read attempt {attempt + 1} for ProductId='{productId}'");
            using var getRequest = new HttpRequestMessage(HttpMethod.Get, url);
            getRequest.Headers.TryAddWithoutValidation("X-Firebase-ETag", "true");

            using var getResponse = await _httpClient.SendAsync(getRequest);
            System.Diagnostics.Debug.WriteLine($"[FirebaseCart] Read response. ProductId='{productId}', status={(int)getResponse.StatusCode} {getResponse.StatusCode}");
            getResponse.EnsureSuccessStatusCode();

            if (!getResponse.Headers.TryGetValues("ETag", out var etagValues))
                throw new InvalidOperationException("Firebase nie zwrócił znacznika wersji koszyka.");

            string etag = etagValues.Single();
            string content = await getResponse.Content.ReadAsStringAsync();
            var existing = JsonSerializer.Deserialize<CartItemModel>(content, FirebaseJsonOptions);
            int currentQuantity = existing?.Quantity > 0 ? existing.Quantity : 0;
            int updatedQuantity = Math.Max(0, checked(currentQuantity + quantityChange));
            System.Diagnostics.Debug.WriteLine($"[FirebaseCart] Calculated update. ProductId='{productId}', {currentQuantity} -> {updatedQuantity}");

            using var updateRequest = updatedQuantity == 0
                ? new HttpRequestMessage(HttpMethod.Delete, url)
                : new HttpRequestMessage(HttpMethod.Put, url)
                {
                    Content = JsonContent.Create(new CartItemModel
                    {
                        ProductId = productId,
                        Quantity = updatedQuantity
                    })
                };
            updateRequest.Headers.TryAddWithoutValidation("if-match", etag);

            System.Diagnostics.Debug.WriteLine($"[FirebaseCart] Writing update. ProductId='{productId}', quantity={updatedQuantity}");
            using var updateResponse = await _httpClient.SendAsync(updateRequest);
            System.Diagnostics.Debug.WriteLine($"[FirebaseCart] Write response. ProductId='{productId}', status={(int)updateResponse.StatusCode} {updateResponse.StatusCode}");
            if (updateResponse.StatusCode == HttpStatusCode.PreconditionFailed)
            {
                System.Diagnostics.Debug.WriteLine($"[FirebaseCart] ETag conflict; retrying ProductId='{productId}'");
                continue;
            }

            updateResponse.EnsureSuccessStatusCode();
            System.Diagnostics.Debug.WriteLine($"[FirebaseCart] Update saved. ProductId='{productId}', quantity={updatedQuantity}");
            return updatedQuantity;
        }

        throw new InvalidOperationException("Koszyk zmieniał się równocześnie. Spróbuj ponownie.");
    }

    public async Task SetCartItemQuantityAsync(string productId, int quantity)
    {
        ValidateProductId(productId);
        string url = await GetUserDataUrlAsync($"cart/{Uri.EscapeDataString(productId)}");

        if (quantity <= 0)
        {
            using var deleteResponse = await _httpClient.DeleteAsync(url);
            deleteResponse.EnsureSuccessStatusCode();
            return;
        }

        var item = new CartItemModel { ProductId = productId, Quantity = quantity };
        using var response = await _httpClient.PutAsJsonAsync(url, item);
        response.EnsureSuccessStatusCode();
    }

    private async Task<string> GetUserDataUrlAsync(string path)
    {
        string? userId = _authService.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            throw new InvalidOperationException("Zaloguj się, aby użyć ulubionych i koszyka.");

        string? token = await _authService.GetIdTokenAsync();
        if (string.IsNullOrWhiteSpace(token))
            throw new InvalidOperationException("Sesja Firebase wygasła. Zaloguj się ponownie.");

        return $"{FirebaseConfig.DatabaseUrl}/users/{Uri.EscapeDataString(userId)}/{path}.json?auth={Uri.EscapeDataString(token)}";
    }

    private static void ValidateProductId(string productId)
    {
        if (string.IsNullOrWhiteSpace(productId))
            throw new ArgumentException("Identyfikator produktu jest wymagany.", nameof(productId));
    }
}