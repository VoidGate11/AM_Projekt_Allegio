using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Maui.Storage;

namespace Allegio.Services
{
    public class FirebaseAuthService
    {
        private readonly HttpClient _httpClient;

        public event EventHandler? LoggedOut;

        private const string IdTokenKey = "firebase_id_token";
        private const string RefreshTokenKey = "firebase_refresh_token";
        private const string UserIdKey = "firebase_user_id";
        private const string EmailKey = "firebase_email";
        private const string ExpiryKey = "firebase_token_expiry";

        public FirebaseAuthService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public string? UserId =>
            Preferences.Default.Get<string?>(UserIdKey, null);

        public string? Email =>
            Preferences.Default.Get<string?>(EmailKey, null);

        public async Task<bool> IsLoggedInAsync()
        {
            var token = await GetIdTokenAsync();
            return !string.IsNullOrWhiteSpace(token);
        }

        public Task RegisterAsync(string email, string password)
        {
            return AuthenticateAsync(
                "accounts:signUp", email, password);
        }

        public Task LoginAsync(string email, string password)
        {
            return AuthenticateAsync(
                "accounts:signInWithPassword", email, password);
        }

        private async Task AuthenticateAsync(
            string endpoint,
            string email,
            string password)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("Podaj adres e-mail.");

            if (string.IsNullOrWhiteSpace(password))
                throw new ArgumentException("Podaj hasło.");

            var url =
                $"https://identitytoolkit.googleapis.com/v1/{endpoint}?key={FirebaseConfig.ApiKey}";

            var request = new
            {
                email = email.Trim(),
                password,
                returnSecureToken = true
            };

            var response = await _httpClient.PostAsJsonAsync(
                url, request);

            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new Exception(GetFirebaseError(json));

            var result = JsonSerializer.Deserialize<AuthResponse>(json)
                         ?? throw new Exception("Nieprawidłowa odpowiedź Firebase.");

            await SaveSessionAsync(result);
        }

        private async Task SaveSessionAsync(AuthResponse result)
        {
            await SecureStorage.Default.SetAsync(
                IdTokenKey, result.IdToken);

            await SecureStorage.Default.SetAsync(
                RefreshTokenKey, result.RefreshToken);

            Preferences.Default.Set(UserIdKey, result.LocalId);
            Preferences.Default.Set(EmailKey, result.Email);

            var expiry = DateTimeOffset.UtcNow
                .AddSeconds(double.Parse(result.ExpiresIn))
                .ToUnixTimeSeconds();

            Preferences.Default.Set(ExpiryKey, expiry);
        }

        public async Task<string?> GetIdTokenAsync()
        {
            try
            {
                var token = await SecureStorage.Default.GetAsync(IdTokenKey);
                var expiry = Preferences.Default.Get(ExpiryKey, 0L);

                if (string.IsNullOrWhiteSpace(token))
                    return null;

                // Odśwież token 60 sekund przed wygaśnięciem.
                if (DateTimeOffset.UtcNow.ToUnixTimeSeconds()
                    >= expiry - 60)
                {
                    return await RefreshIdTokenAsync();
                }

                return token;
            }
            catch
            {
                await LogoutAsync();
                return null;
            }
        }

        private async Task<string?> RefreshIdTokenAsync()
        {
            var refreshToken =
                await SecureStorage.Default.GetAsync(RefreshTokenKey);

            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                await LogoutAsync();
                return null;
            }

            var url =
                $"https://securetoken.googleapis.com/v1/token?key={FirebaseConfig.ApiKey}";

            var content = new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["grant_type"] = "refresh_token",
                    ["refresh_token"] = refreshToken
                });

            var response = await _httpClient.PostAsync(url, content);
            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                await LogoutAsync();
                throw new Exception(GetFirebaseError(json));
            }

            var result =
                JsonSerializer.Deserialize<RefreshResponse>(json)
                ?? throw new Exception("Nie udało się odświeżyć tokenu.");

            await SecureStorage.Default.SetAsync(
                IdTokenKey, result.IdToken);

            await SecureStorage.Default.SetAsync(
                RefreshTokenKey, result.RefreshToken);

            Preferences.Default.Set(UserIdKey, result.UserId);

            var expiry = DateTimeOffset.UtcNow
                .AddSeconds(double.Parse(result.ExpiresIn))
                .ToUnixTimeSeconds();

            Preferences.Default.Set(ExpiryKey, expiry);

            return result.IdToken;
        }

        public async Task LogoutAsync()
        {
            SecureStorage.Default.Remove(IdTokenKey);
            SecureStorage.Default.Remove(RefreshTokenKey);

            Preferences.Default.Remove(UserIdKey);
            Preferences.Default.Remove(EmailKey);
            Preferences.Default.Remove(ExpiryKey);

            LoggedOut?.Invoke(this, EventArgs.Empty);
            await Task.CompletedTask;
        }

        private static string GetFirebaseError(string json)
        {
            try
            {
                using var document = JsonDocument.Parse(json);

                var message = document.RootElement
                    .GetProperty("error")
                    .GetProperty("message")
                    .GetString();

                return message switch
                {
                    "EMAIL_EXISTS" => "Ten adres e-mail jest już zajęty.",
                    "INVALID_EMAIL" => "Nieprawidłowy adres e-mail.",
                    "WEAK_PASSWORD" => "Hasło jest zbyt słabe.",
                    "EMAIL_NOT_FOUND" => "Nie znaleziono użytkownika.",
                    "INVALID_PASSWORD" => "Nieprawidłowe hasło.",
                    "INVALID_LOGIN_CREDENTIALS" =>
                        "Nieprawidłowy e-mail lub hasło.",
                    "USER_DISABLED" => "Konto zostało wyłączone.",
                    "TOO_MANY_ATTEMPTS_TRY_LATER" =>
                        "Zbyt wiele prób. Spróbuj później.",
                    _ => message ?? "Wystąpił błąd Firebase."
                };
            }
            catch
            {
                return "Nie udało się połączyć z Firebase.";
            }
        }

        private class AuthResponse
        {
            [JsonPropertyName("idToken")]
            public string IdToken { get; set; } = "";

            [JsonPropertyName("refreshToken")]
            public string RefreshToken { get; set; } = "";

            [JsonPropertyName("localId")]
            public string LocalId { get; set; } = "";

            [JsonPropertyName("email")]
            public string Email { get; set; } = "";

            [JsonPropertyName("expiresIn")]
            public string ExpiresIn { get; set; } = "3600";
        }

        private class RefreshResponse
        {
            [JsonPropertyName("id_token")]
            public string IdToken { get; set; } = "";

            [JsonPropertyName("refresh_token")]
            public string RefreshToken { get; set; } = "";

            [JsonPropertyName("user_id")]
            public string UserId { get; set; } = "";

            [JsonPropertyName("expires_in")]
            public string ExpiresIn { get; set; } = "3600";
        }
    }
}