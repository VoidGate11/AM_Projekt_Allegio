using System.Text.Json;
using Microsoft.Maui.Storage;

namespace Allegio.Services;

public static class FirebaseConfig
{
    private static string? _apiKey;
    private static string? _databaseUrl;

    public static string ApiKey =>
        _apiKey ?? throw new InvalidOperationException(
            "Konfiguracja Firebase nie została załadowana.");

    public static string DatabaseUrl =>
        _databaseUrl ?? throw new InvalidOperationException(
            "Konfiguracja Firebase nie została załadowana.");

    public static async Task LoadAsync()
    {
        await using Stream stream =
            await FileSystem.OpenAppPackageFileAsync("firebase-settings.json");

        var settings = await JsonSerializer.DeserializeAsync<FirebaseSettings>(stream)
            ?? throw new InvalidOperationException(
                "Plik konfiguracji Firebase jest pusty lub nieprawidłowy.");

        if (string.IsNullOrWhiteSpace(settings.ApiKey) ||
            string.IsNullOrWhiteSpace(settings.DatabaseUrl))
        {
            throw new InvalidOperationException(
                "Plik konfiguracji Firebase musi zawierać ApiKey i DatabaseUrl.");
        }

        _apiKey = settings.ApiKey;
        _databaseUrl = settings.DatabaseUrl.TrimEnd('/');
    }

    private sealed class FirebaseSettings
    {
        public string ApiKey { get; set; } = string.Empty;
        public string DatabaseUrl { get; set; } = string.Empty;
    }
}
