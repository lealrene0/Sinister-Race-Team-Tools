using Microsoft.Extensions.Logging;
using Lastro.Data;
using Lastro.Services;
using Lastro.ViewModels;
using Lastro.Views;

namespace Lastro;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>()
               .ConfigureFonts(f =>
               {
                   f.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                   f.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
               });

        builder.Services.AddSingleton<AppDatabase>();
        builder.Services.AddSingleton<GestaoService>();

        builder.Services.AddTransient<PainelViewModel>();
        builder.Services.AddTransient<OperarViewModel>();
        builder.Services.AddTransient<GastosViewModel>();
        builder.Services.AddTransient<MetasViewModel>();
        builder.Services.AddTransient<ConfigViewModel>();

        builder.Services.AddTransient<PainelPage>();
        builder.Services.AddTransient<OperarPage>();
        builder.Services.AddTransient<GastosPage>();
        builder.Services.AddTransient<MetasPage>();
        builder.Services.AddTransient<ConfigPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif
        return builder.Build();
    }
}
