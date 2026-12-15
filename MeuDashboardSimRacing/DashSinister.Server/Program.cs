namespace DashSinister.Server;

public static class Program
{
    [STAThread]
    public static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using var ui = new ServidorUI();
        using var telemetria = new TelemetriaSinister(ui);
        Application.Run(ui);
    }
}
