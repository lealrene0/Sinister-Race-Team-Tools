namespace Lastro.ViewModels;

public static class Paleta
{
    public static readonly Color Ganho = Color.FromArgb("#2FBF71");
    public static readonly Color Perda = Color.FromArgb("#E5484D");
    public static readonly Color Latao = Color.FromArgb("#D4A24C");
    public static readonly Color Texto = Color.FromArgb("#E6E9EF");
    public static readonly Color Apagado = Color.FromArgb("#8A93A3");

    public static Color DoResultado(double v) => v > 0 ? Ganho : v < 0 ? Perda : Texto;
}
