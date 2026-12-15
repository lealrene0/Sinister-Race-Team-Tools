using System.Globalization;

namespace Lastro;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
        var br = new CultureInfo("pt-BR");
        CultureInfo.DefaultThreadCurrentCulture = br;
        CultureInfo.DefaultThreadCurrentUICulture = br;
        CultureInfo.CurrentCulture = br;
        CultureInfo.CurrentUICulture = br;
        UserAppTheme = AppTheme.Dark;
    }

    protected override Window CreateWindow(IActivationState? activationState) => new(new AppShell());
}
