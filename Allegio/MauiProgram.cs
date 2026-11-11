using Microsoft.Extensions.Logging;

#if ANDROID
using Allegio.Platforms.Android;

#endif

namespace Allegio

{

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



            #if DEBUG
    		    builder.Logging.AddDebug();
            #endif
            #if ANDROID
            builder.Services.AddSingleton<
                ILightSensorService,
                LightSensorService>();
            #endif

            return builder.Build();
        }
    }
}

