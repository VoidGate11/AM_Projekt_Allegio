using Allegio.Services;

namespace Allegio;

public partial class LoginPage : ContentPage
{
    private readonly FirebaseAuthService _authService;
    private readonly FirebaseDatabaseService _databaseService;

    public LoginPage(
        FirebaseAuthService authService,
        FirebaseDatabaseService databaseService)
    {
        InitializeComponent();
        _authService = authService;
        _databaseService = databaseService;
    }

    private async void OnLoginClicked(object sender, EventArgs e)
    {
        string email = EmailEntry.Text?.Trim() ?? "";
        string password = PasswordEntry.Text ?? "";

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

        SetLoading(true);

        try
        {
            await _authService.LoginAsync(email, password);
            await _databaseService.CreateUserProfileAsync();

            if (Application.Current is App app)
                app.ShowMainShell();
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

    private void OnGoToRegisterClicked(object sender, EventArgs e)
    {
        if (Application.Current is App app)
            app.ShowRegisterPage();
    }

    private void SetLoading(bool isLoading)
    {
        LoginButton.IsEnabled = !isLoading;
        GoToRegisterButton.IsEnabled = !isLoading;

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