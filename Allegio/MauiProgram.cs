using Allegio.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

#if ANDROID
using Allegio.Platforms.Android;
#endif

namespace Allegio;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        builder.Services.AddSingleton(new HttpClient());
        builder.Services.AddSingleton<FirebaseAuthService>();
        builder.Services.AddSingleton<FirebaseDatabaseService>();

        builder.Services.AddTransient<StartupPage>();
        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<RegisterPage>();
        builder.Services.AddSingleton<AppShell>();
        builder.Services.AddTransient<MainPage>();
        builder.Services.AddTransient<AddProductPage>();
        builder.Services.AddTransient<Koszyk>();
        builder.Services.AddTransient<Profil>();
        builder.Services.AddTransient<Wiecej>();
        builder.Services.AddTransient<Ulubione>();
        builder.Services.AddTransient<ProductDetailsPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif
#if ANDROID
        builder.Services.AddSingleton<ILightSensorService, LightSensorService>();
#else
        builder.Services.AddSingleton<ILightSensorService, UnavailableLightSensorService>();
#endif
        builder.Services.AddSingleton<LightThemeService>();

        return builder.Build();
    }
}

