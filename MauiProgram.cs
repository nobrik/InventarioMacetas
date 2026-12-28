using Macetas.Data;
using Macetas.Services;
using Microsoft.Extensions.Logging;

namespace Macetas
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

            builder.Services.AddTransient<MacetaImportService>();
            builder.Services.AddTransient<BaseImportService>();
            builder.Services.AddTransient<FiguritaImportService>();
            builder.Services.AddTransient<SubirDatos>();
            builder.Services.AddTransient<DataBaseService>();
#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
