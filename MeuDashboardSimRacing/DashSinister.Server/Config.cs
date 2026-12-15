namespace DashSinister.Server;

public static class Config
{
    public const string WebSocketHost = "ws://0.0.0.0";
    public const int WebSocketPort = 8080;
    public const int UpdateRateMs = 66;
    public const double SpeedMultiplier = 3.6;
    public const double PressureMultiplier = 100.0;
    public const double DefaultFuelMarginLaps = 1.0;
    public const int DefaultDryCompoundIndex = 0;
    public const int DefaultWetCompoundIndex = 1;
    public const int KeyPressDelayMs = 60;
    public const bool EnableDebugLogging = true;
    public const int InfiniteIncidentLimit = 100;
    public const double LargeLapsRemaining = 10000;
}
