using System.Net.Http.Json;
using Allegio.Models;

namespace Allegio.Services;

public class FirebaseDatabaseService
{
    private readonly HttpClient _httpClient;
    private readonly FirebaseAuthService _authService;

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

        return response.IsSuccessStatusCode;
    }

    public async Task<List<ProductModel>> GetProductsAsync()
    {
        string? token = await _authService.GetIdTokenAsync();
        if (string.IsNullOrEmpty(token))
            throw new InvalidOperationException("Nie udało się pobrać tokenu Firebase.");

        // Pobieramy wszystkie produkty ze wspólnego węzła
        string url = $"{FirebaseConfig.DatabaseUrl}/products.json?auth={token}";
        var productsDict = await _httpClient.GetFromJsonAsync<Dictionary<string, ProductModel>>(url);

        if (productsDict == null)
            return new List<ProductModel>();

        var productList = new List<ProductModel>();
        foreach (var kvp in productsDict)
        {
            if (kvp.Value != null)
            {
                var product = kvp.Value;
                product.Id = kvp.Key;
                productList.Add(product);
            }
        }

        return productList;
    }

    public async Task<bool> DeleteProductAsync(string productId)
    {
        string? token = await _authService.GetIdTokenAsync();
        if (string.IsNullOrEmpty(token))
            throw new Exception("Nie udało się pobrać tokenu Firebase.");

        // Usuwamy ze wspólnego węzła po ID produktu
        string url = $"{FirebaseConfig.DatabaseUrl}/products/{productId}.json?auth={token}";

        var response = await _httpClient.DeleteAsync(url);
        return response.IsSuccessStatusCode;
    }
}