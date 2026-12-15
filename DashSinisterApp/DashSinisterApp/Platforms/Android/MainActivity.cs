using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using Microsoft.Maui;

namespace DashSinisterApp
{
    // 1. AQUI FIXAMOS O TEMA (Corrige o erro), E FORÇAMOS O MODO PAISAGEM (Horizontal)
    [Activity(Theme = "@style/Maui.SplashTheme",
              MainLauncher = true,
              ScreenOrientation = ScreenOrientation.SensorLandscape, // Deita a tela automaticamente!
              ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

            // 2. A MÁGICA DA TELA CHEIA (Esconde barra superior e botões de baixo)
            if (Window != null)
            {
                if (Build.VERSION.SdkInt >= BuildVersionCodes.R)
                {
                    Window.SetDecorFitsSystemWindows(false);
                    if (Window.InsetsController != null)
                    {
                        Window.InsetsController.Hide(WindowInsets.Type.SystemBars());
                        // O C# chama de propriedade, não de método!
                        Window.InsetsController.SystemBarsBehavior = (int)WindowInsetsControllerBehavior.ShowTransientBarsBySwipe;
                    }
                }
                else
                {
                    // Para Androids um pouco mais antigos
#pragma warning disable CS0618
                    Window.DecorView.SystemUiVisibility = (StatusBarVisibility)(
                        SystemUiFlags.ImmersiveSticky |
                        SystemUiFlags.HideNavigation |
                        SystemUiFlags.Fullscreen |
                        SystemUiFlags.LayoutHideNavigation |
                        SystemUiFlags.LayoutFullscreen |
                        SystemUiFlags.LayoutStable);
#pragma warning restore CS0618
                }
            }
        }
    }
}