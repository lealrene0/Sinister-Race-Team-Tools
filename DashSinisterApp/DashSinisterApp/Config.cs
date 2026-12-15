namespace DashSinisterApp
{
    /// <summary>
    /// Configurações centralizadas do aplicativo
    /// </summary>
    public static class Config
    {
        // Configurações de RPM
        public const double MaxRpm = 7200.0;
        public const double ShiftPointRpm = 6800.0;

        // Configurações de WebSocket
        public const int WebSocketPort = 8080;
        public const string DefaultIpPrefix = "192.168.";

        // Configurações de Timers
        public const int LedBlinkIntervalMs = 150;
        public const int FlagBlinkIntervalMs = 400;
        public const int WatchdogIntervalSeconds = 5;
        public const int WatchdogTimeoutMinutes = 5;
        public const int PixelShiftIntervalMinutes = 5;

        // Configurações de Pit
        public const int PitSafetyHoldMs = 3000;

        // Configurações de UI
        public const int ReconnectDelayMs = 500;
    }
}