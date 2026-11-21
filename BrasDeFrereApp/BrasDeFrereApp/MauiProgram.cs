using BrasDeFrereApp.Pages;
using BrasDeFrereApp.Services;
using Microsoft.Extensions.Logging;

namespace BrasDeFrereApp;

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

        builder.Services.AddSingleton<JobStorageService>();
        builder.Services.AddSingleton<InvoiceGeneratorService>();
        builder.Services.AddSingleton<MainPage>();
        builder.Services.AddSingleton<ClientsPage>();
        builder.Services.AddSingleton<CatalogPage>();
        builder.Services.AddTransient<JobDetailPage>();
        builder.Services.AddTransient<InvoicePage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
