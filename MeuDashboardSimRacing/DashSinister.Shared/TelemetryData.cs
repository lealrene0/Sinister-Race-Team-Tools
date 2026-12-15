namespace DashSinister.Shared;

public class TelemetryData
{
    public double RPM { get; set; }
    public int Marcha { get; set; }
    public double Velocidade { get; set; }
    public double Combustivel { get; set; }
    public double LapsRemaining { get; set; }
    public double FuelPerLap { get; set; }
    public double ExactFuelToFinish { get; set; }
    public double FuelToFinish { get; set; }
    public double FuelToAdd { get; set; }
    public double PitFuelAdd { get; set; }
    public double PitRepairLeft { get; set; }
    public double PitOptRepairLeft { get; set; }
    public double LFPressure { get; set; }
    public double RFPressure { get; set; }
    public double LRPressure { get; set; }
    public double RRPressure { get; set; }
    public double LFTemp { get; set; }
    public double RFTemp { get; set; }
    public double LRtemp { get; set; }
    public double RRtemp { get; set; }
    public bool IsInPitLane { get; set; }
    public string Penalty { get; set; } = string.Empty;
    public uint SessionFlags { get; set; }
    public uint PitSvFlags { get; set; }
    public uint EngineWarnings { get; set; }
    public int PitSvTireCompound { get; set; }
    public int TrackWetness { get; set; }
    public bool AutoFuelActive { get; set; }
    public double PitSpeedLimit { get; set; }
    public int MeuIncidente { get; set; }
    public string LimiteIncidenteDQ { get; set; } = string.Empty;
    public string LimiteIncidentePenalty { get; set; } = "--";
    public bool IracingConnected { get; set; }
    public string ServerStatus { get; set; } = string.Empty;
    public float ShiftIndicatorPct { get; set; }
}