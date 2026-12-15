namespace DashSinister.Shared;

public static class Commands
{
    public const string Flash = "FLASH";
    public const string Wipers = "WIPERS";
    public const string StarterDown = "STARTER_DOWN";
    public const string StarterUp = "STARTER_UP";
    public const string IgnitionDown = "IGNITION_DOWN";
    public const string IgnitionUp = "IGNITION_UP";
    public const string TcUp = "TC_UP";
    public const string TcDown = "TC_DOWN";
    public const string AbsUp = "ABS_UP";
    public const string AbsDown = "ABS_DOWN";
    public const string TearOff = "TEAR_OFF";
    public const string DashPage = "DASH_PAGE";
    public const string BiasUp = "BB_UP";
    public const string BiasDown = "BB_DOWN";
    public const string PitLimiter = "PIT_LIMITER";
    public const string ToggleTires = "TOGGLE_TIRES";
    public const string CompoundSlick = "COMPOUND_SLICK";
    public const string CompoundWet = "COMPOUND_WET";
    public const string FastRepair = "PIT_FAST_REPAIR";
    public const string AutoFuelToggle = "PIT_AUTO_FUEL_TOGGLE";
    public const string ClearFuel = "PIT_CLEAR_FUEL";
    public const string FuelAddLap = "PIT_FUEL_ADD_LAP";
    public const string FuelSubLap = "PIT_FUEL_SUB_LAP";
}

/// <summary>
/// Valores oficiais de irsdk_PitCommandMode (irsdk_defines.h).
/// O enum antigo do servidor estava invertido e por isso os pit commands não faziam o que a tela mostrava.
/// </summary>
public enum IracingPitCommand
{
    Clear = 0,
    WS = 1,
    Fuel = 2,
    LF = 3,
    RF = 4,
    LR = 5,
    RR = 6,
    ClearTires = 7,
    FR = 8,
    ClearWS = 9,
    ClearFR = 10,
    ClearFuel = 11,
    TC = 12
}

[Flags]
public enum PitServiceFlags : uint
{
    LFTireChange = 0x0001,
    RFTireChange = 0x0002,
    LRTireChange = 0x0004,
    RRTireChange = 0x0008,
    FuelFill = 0x0010,
    WindshieldTearoff = 0x0020,
    FastRepair = 0x0040
}

// ATENÇÃO: a doc oficial do irsdk_EngineWarnings (irsdk_defines.h) só documenta até
// irsdk_revLimiterActive = 0x0020. O bit OilTemp = 0x0040 abaixo não está confirmado
// na fonte oficial que tenho — mantive porque não está sendo usado em nenhuma lógica
// de bit-check ainda (só é lido como uint bruto e reenviado), mas não confie nesse bit
// específico até confirmar contra uma versão mais nova do header do SDK.
[Flags]
public enum EngineWarnings : uint
{
    WaterTemp = 0x0001,
    FuelPressure = 0x0002,
    OilPressure = 0x0004,
    EngineStalled = 0x0008,
    PitSpeedLimiter = 0x0010,
    RevLimiter = 0x0020,
    OilTemp = 0x0040
}
