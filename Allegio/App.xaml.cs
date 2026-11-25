using Allegio.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Allegio;

public partial class App : Application
{
    private readonly IServiceProvider _services;
    private readonly FirebaseAuthService _authService;
    private Window? _window;

    public App(IServiceProvider services, FirebaseAuthService authService)
    {
        InitializeComponent();
        _services = services;
        _authService = authService;
        _authService.LoggedOut += OnLoggedOut;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        _window = new Window(_services.GetRequiredService<StartupPage>());
        return _window;
    }

    public void ShowLoginPage()
    {
        if (_window is not null)
            _window.Page = _services.GetRequiredService<LoginPage>();
    }

    public void ShowRegisterPage()
    {
        if (_window is not null)
            _window.Page = _services.GetRequiredService<RegisterPage>();
    }

    public void ShowMainShell()
    {
        if (_window is not null)
            _window.Page = _services.GetRequiredService<AppShell>();
    }

    private void OnLoggedOut(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(ShowLoginPage);
    }
}