using Allegio.Services;

namespace Allegio;

public partial class RegisterPage : ContentPage
{
    private readonly FirebaseAuthService _authService;
    private readonly FirebaseDatabaseService _databaseService;

    public RegisterPage(
        FirebaseAuthService authService,
        FirebaseDatabaseService databaseService)
    {
        InitializeComponent();
        _authService = authService;
        _databaseService = databaseService;
    }

    private async void OnRegisterClicked(object sender, EventArgs e)
    {
        string name = NameEntry.Text?.Trim() ?? "";
        string email = EmailEntry.Text?.Trim() ?? "";
        string password = PasswordEntry.Text ?? "";
        string confirmPassword = ConfirmPasswordEntry.Text ?? "";

        if (string.IsNullOrWhiteSpace(name))
        {
            ShowMessage("Wpisz nazwę użytkownika.");
            return;
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            ShowMessage("Wpisz adres e-mail.");
            return;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            ShowMessage("Wpisz hasło.");
            return;
        }

        if (password != confirmPassword)
        {
            ShowMessage("Hasła nie zgadzają się.");
            return;
        }

        SetLoading(true);

        try
        {
            // 1. Rejestracja w Firebase Auth
            await _authService.RegisterAsync(email, password);

            // 2. Utworzenie profilu w Realtime Database z podaną nazwą
            await _databaseService.CreateUserProfileAsync(name);

            ShowMessage("Konto zostało utworzone pomyślnie!", success: true);

            await Task.Delay(1500);
            await _authService.LogoutAsync();

            if (Application.Current is App app)
                app.ShowLoginPage();
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message);
        }
        finally
        {
            SetLoading(false);
        }
    }

    private void OnBackToLoginClicked(object sender, EventArgs e)
    {
        if (Application.Current is App app)
            app.ShowLoginPage();
    }

    private void SetLoading(bool isLoading)
    {
        RegisterButton.IsEnabled = !isLoading;
        BackToLoginButton.IsEnabled = !isLoading;
        LoadingIndicator.IsVisible = isLoading;
        LoadingIndicator.IsRunning = isLoading;
    }

    private void ShowMessage(string message, bool success = false)
    {
        StatusLabel.Text = message;
        StatusLabel.TextColor = success
            ? Color.FromArgb("#16803C")
            : Color.FromArgb("#D32F2F");
    }
}