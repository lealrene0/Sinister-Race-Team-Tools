using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using DashSinister.Shared;
using Fleck;
using IRSDKSharper;
using WindowsInput;
using WindowsInput.Native;

namespace DashSinister.Server;

public sealed class TelemetriaSinister : IDisposable
{
    private readonly ServidorUI _ui;
    private readonly InputSimulator _teclado = new();
    private readonly ConcurrentDictionary<Guid, IWebSocketConnection> _clients = new();
    private WebSocketServer? _server;
    private IRacingSdk? _wrapper;
    private bool _autoFuelAtivo;
    private double _margemVoltasFuel = Config.DefaultFuelMarginLaps;
    private double _litrosCalculadosParaFim;
    private int _ultimoFuelEnviado = -1;
    private DateTime _ultimaAtualizacao = DateTime.MinValue;
    private bool _disposed;

    public TelemetriaSinister(ServidorUI ui)
    {
        _ui = ui;
        _ui.OnIniciarClick += (_, _) => Iniciar();
        _ui.OnPararClick += (_, _) => Parar();
    }

    public void Iniciar()
    {
        try
        {
            string serverUrl = $"{Config.WebSocketHost}:{Config.WebSocketPort}";
            _server = new WebSocketServer(serverUrl);
            _server.RestartAfterListenError = true;
            _server.Start(socket =>
            {
                socket.OnOpen = () =>
                {
                    _clients[socket.ConnectionInfo.Id] = socket;
                    _ui.AtualizarStatus($"Celular conectado ({_clients.Count})", Color.LimeGreen);
                    _ui.LogComando($"Cliente: {socket.ConnectionInfo.ClientIpAddress}");
                };
                socket.OnClose = () =>
                {
                    _clients.TryRemove(socket.ConnectionInfo.Id, out _);
                    _ui.AtualizarStatus(_clients.IsEmpty ? "Aguardando celular..." : $"Celular conectado ({_clients.Count})", Color.Yellow);
                    _ui.LogComando("Cliente desconectado");
                };
                socket.OnMessage = ProcessarComandoAndroid;
            });

            _wrapper = new IRacingSdk();
            _wrapper.OnTelemetryData += OnTelemetryUpdated;
            _wrapper.Start();

            _ui.AtualizarStatus("Servidor rodando — ligue o Android na mesma rede", Color.LimeGreen);
            _ui.LogComando($"WebSocket {serverUrl}");
            _ui.LogComando(ServidorUI.ListLocalIpv4());
            _ui.LogComando("Pit commands usam irsdk_BroadcastPitCommand (oficial).");
            _ui.LogComando("Botões de carro (TC/ABS/BIAS/FLASH/etc) enviam teclas — mapeie iguais no iRacing.");
        }
        catch (Exception ex)
        {
            _ui.AtualizarStatus("Erro ao iniciar!", Color.Red);
            _ui.LogComando("ERRO: " + ex.Message);
        }
    }

    public void Parar()
    {
        try
        {
            _wrapper?.Stop();
            _server?.Dispose();
            _clients.Clear();
            _ui.AtualizarStatus("Servidor parado", Color.Yellow);
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
        }
    }

    private async void PressionarTecla(VirtualKeyCode tecla)
    {
        try
        {
            _teclado.Keyboard.KeyDown(tecla);
            await Task.Delay(Config.KeyPressDelayMs);
            _teclado.Keyboard.KeyUp(tecla);
        }
        catch (Exception ex)
        {
            _ui.LogComando("Tecla falhou: " + ex.Message);
        }
    }

    private void Pit(IracingPitCommand mode, int param = 0)
    {
        if (_wrapper == null || !_wrapper.IsConnected)
        {
            _ui.LogComando($"Ignorado {mode}: iRacing desconectado (precisa estar IN CAR para pit).");
            return;
        }

        _wrapper.PitCommand((IRacingSdkEnum.PitCommandMode)(int)mode, param);
        _ui.LogComando($"PitCommand {mode} param={param}");
    }

    private void ProcessarComandoAndroid(string comando)
    {
        comando = comando.Trim();
        _ui.LogComando("RX " + comando);

        try
        {
            switch (comando)
            {
                case Commands.ToggleTires:
                    {
                        uint flags = (uint)ObterInt("PitSvFlags");
                        bool marked = (flags & (uint)PitServiceFlags.LFTireChange) != 0
                            || (flags & (uint)PitServiceFlags.RFTireChange) != 0
                            || (flags & (uint)PitServiceFlags.LRTireChange) != 0
                            || (flags & (uint)PitServiceFlags.RRTireChange) != 0;
                        if (marked)
                            Pit(IracingPitCommand.ClearTires);
                        else
                        {
                            Pit(IracingPitCommand.LF);
                            Pit(IracingPitCommand.RF);
                            Pit(IracingPitCommand.LR);
                            Pit(IracingPitCommand.RR);
                        }
                        break;
                    }
                case Commands.CompoundSlick:
                    Pit(IracingPitCommand.TC, Config.DefaultDryCompoundIndex);
                    break;
                case Commands.CompoundWet:
                    Pit(IracingPitCommand.TC, Config.DefaultWetCompoundIndex);
                    break;
                case Commands.FastRepair:
                    {
                        uint flags = (uint)ObterInt("PitSvFlags");
                        if ((flags & (uint)PitServiceFlags.FastRepair) != 0)
                            Pit(IracingPitCommand.ClearFR);
                        else
                            Pit(IracingPitCommand.FR);
                        break;
                    }
                case Commands.TearOff:
                    {
                        uint flags = (uint)ObterInt("PitSvFlags");
                        if ((flags & (uint)PitServiceFlags.WindshieldTearoff) != 0)
                            Pit(IracingPitCommand.ClearWS);
                        else
                            Pit(IracingPitCommand.WS);
                        break;
                    }
                case Commands.AutoFuelToggle:
                    _autoFuelAtivo = !_autoFuelAtivo;
                    if (_autoFuelAtivo && _litrosCalculadosParaFim > 0)
                    {
                        int target = (int)Math.Ceiling(_litrosCalculadosParaFim);
                        Pit(IracingPitCommand.Fuel, target);
                        _ultimoFuelEnviado = target;
                    }
                    if (!_autoFuelAtivo)
                        Pit(IracingPitCommand.ClearFuel);
                    _ui.LogComando($"AutoFuel -> {(_autoFuelAtivo ? "ON" : "OFF")} (margem={_margemVoltasFuel} volta(s), litros calculados={_litrosCalculadosParaFim:F1})");
                    break;
                case Commands.ClearFuel:
                    _autoFuelAtivo = false;
                    Pit(IracingPitCommand.ClearFuel);
                    _ui.LogComando("AutoFuel -> OFF (Clear Fuel manual)");
                    break;
                case Commands.FuelAddLap:
                    _margemVoltasFuel += 1.0;
                    ForcarAtualizacaoAutoFuel();
                    _ui.LogComando($"Margem de fuel -> +1 volta (agora {_margemVoltasFuel})");
                    break;
                case Commands.FuelSubLap:
                    _margemVoltasFuel = Math.Max(0, _margemVoltasFuel - 1.0);
                    ForcarAtualizacaoAutoFuel();
                    _ui.LogComando($"Margem de fuel -> -1 volta (agora {_margemVoltasFuel})");
                    break;
                // Mapa de teclas fantasmas F13-F24 — nenhuma conflita com bind nenhum,
                // nem do iRacing nem de outro software. Configure cada uma em
                // iRacing > Options > Controls, uma vez só:
                //   F13 Flash | F14 Pit Limiter | F15 TC+ | F16 TC- | F17 ABS+ | F18 ABS-
                //   F19 Bias+ | F20 Bias- | F21 Dash Page | F22 Wipers | F23 Starter | F24 Ignition
                case Commands.StarterDown:
                    _teclado.Keyboard.KeyDown(VirtualKeyCode.F23);
                    break;
                case Commands.StarterUp:
                    _teclado.Keyboard.KeyUp(VirtualKeyCode.F23);
                    break;
                case Commands.IgnitionDown:
                    _teclado.Keyboard.KeyDown(VirtualKeyCode.F24);
                    break;
                case Commands.IgnitionUp:
                    _teclado.Keyboard.KeyUp(VirtualKeyCode.F24);
                    break;
                case Commands.Flash:
                    PressionarTecla(VirtualKeyCode.F13);
                    break;
                case Commands.PitLimiter:
                    PressionarTecla(VirtualKeyCode.F14);
                    break;
                case Commands.TcUp:
                    PressionarTecla(VirtualKeyCode.F15);
                    break;
                case Commands.TcDown:
                    PressionarTecla(VirtualKeyCode.F16);
                    break;
                case Commands.AbsUp:
                    PressionarTecla(VirtualKeyCode.F17);
                    break;
                case Commands.AbsDown:
                    PressionarTecla(VirtualKeyCode.F18);
                    break;
                case Commands.BiasUp:
                    PressionarTecla(VirtualKeyCode.F19);
                    break;
                case Commands.BiasDown:
                    PressionarTecla(VirtualKeyCode.F20);
                    break;
                case Commands.DashPage:
                    PressionarTecla(VirtualKeyCode.F21);
                    break;
                case Commands.Wipers:
                    PressionarTecla(VirtualKeyCode.F22);
                    break;
                default:
                    _ui.LogComando("Comando desconhecido: " + comando);
                    break;
            }
        }
        catch (Exception ex)
        {
            _ui.LogComando("ERRO comando: " + ex.Message);
        }
    }

    private void ForcarAtualizacaoAutoFuel()
    {
        if (_autoFuelAtivo && _litrosCalculadosParaFim > 0)
        {
            int target = (int)Math.Ceiling(_litrosCalculadosParaFim);
            Pit(IracingPitCommand.Fuel, target);
            _ultimoFuelEnviado = target;
        }
    }

    private float ObterFloat(params string[] nomes)
    {
        foreach (var nome in nomes)
        {
            try { return _wrapper!.Data.GetFloat(nome); }
            catch { /* tenta o próximo nome de variável do SDK */ }
        }
        return 0f;
    }

    private int ObterInt(params string[] nomes)
    {
        foreach (var nome in nomes)
        {
            try { return _wrapper!.Data.GetInt(nome); }
            catch { }
        }
        return 0;
    }

    private bool ObterBool(params string[] nomes)
    {
        foreach (var nome in nomes)
        {
            try { return _wrapper!.Data.GetBool(nome); }
            catch { }
        }
        return false;
    }

    private double ObterDouble(params string[] nomes)
    {
        foreach (var nome in nomes)
        {
            try { return _wrapper!.Data.GetDouble(nome); }
            catch
            {
                try { return _wrapper!.Data.GetFloat(nome); }
                catch { }
            }
        }
        return 0.0;
    }

    private void OnTelemetryUpdated()
    {
        if (_clients.IsEmpty || _wrapper == null) return;
        if ((DateTime.Now - _ultimaAtualizacao).TotalMilliseconds < Config.UpdateRateMs) return;
        _ultimaAtualizacao = DateTime.Now;

        var d = new TelemetryData { IracingConnected = _wrapper.IsConnected };
        if (!_wrapper.IsConnected)
        {
            d.ServerStatus = "iRacing desconectado";
            EnviarJson(d);
            return;
        }

        // Cada bloco tem seu próprio try/catch: antes, um erro em QUALQUER campo (ex: ao
        // sair/entrar no carro, alguma variável do SDK se comporta diferente por um instante)
        // derrubava o pacote INTEIRO em silêncio (só Debug.WriteLine, invisível fora do VS) -
        // e o Android simplesmente parava de receber telemetria dali pra frente.
        try
        {
            d.RPM = ObterFloat("RPM");
            d.Marcha = ObterInt("Gear");
            d.Velocidade = ObterFloat("Speed") * Config.SpeedMultiplier;
            d.Combustivel = ObterFloat("FuelLevel");
            d.IsInPitLane = ObterBool("OnPitRoad");
            d.PitSpeedLimit = ObterFloat("PitSvSpeed", "PitRcSpeed") * Config.SpeedMultiplier;
            d.MeuIncidente = ObterInt("PlayerCarMyIncidentCount");
            d.SessionFlags = unchecked((uint)ObterInt("SessionFlags"));
            d.PitSvFlags = unchecked((uint)ObterInt("PitSvFlags"));
            d.EngineWarnings = unchecked((uint)ObterInt("EngineWarnings"));
            d.PitSvTireCompound = ObterInt("PitSvTireCompound");
            d.PitFuelAdd = ObterFloat("PitSvFuel");
            d.TrackWetness = ObterInt("TrackWetness");
            d.PitRepairLeft = ObterFloat("PitRepairLeft");
            d.PitOptRepairLeft = ObterFloat("PitOptRepairLeft");
            d.ShiftIndicatorPct = ObterFloat("ShiftIndicatorPct");
        }
        catch (Exception ex) { _ui.LogComando("ERRO telemetria (básico): " + ex.Message); }

        // SDK_LIMITATION: LFpressure/RFpressure/LRpressure/RRpressure sao Disk=1,Live=0
        // na tabela oficial de telemetria (confirmado) — nao existem no feed ao vivo do
        // SDK, so no .ibt gravado. -1 e o sentinela que o app Android reconhece e mostra
        // como "N/D" em vez de "0.00" (que passaria a falsa impressao de pneu vazio).
        d.LFPressure = -1; d.RFPressure = -1; d.LRPressure = -1; d.RRPressure = -1;

        try
        {
            // Temperatura (zona de carcaça) — CONFIRMADO Live=1 na tabela oficial do SDK.
            d.LFTemp = ObterFloat("LFtempCL", "LFtempCM");
            d.RFTemp = ObterFloat("RFtempCL", "RFtempCM");
            d.LRtemp = ObterFloat("LRtempCL", "LRtempCM");
            d.RRtemp = ObterFloat("RRtempCL", "RRtempCM");

            int incLimit = ObterInt("PlayerCarIncidentLimit");
            d.LimiteIncidenteDQ = incLimit > Config.InfiniteIncidentLimit || incLimit <= 0 ? "∞" : incLimit.ToString();
        }
        catch (Exception ex) { _ui.LogComando("ERRO telemetria (pneus/incidentes): " + ex.Message); }

        try
        {
            double fuelPerHour = ObterFloat("FuelUsePerHour");
            double voltasRestantes = ObterDouble("SessionLapsRemain");
            double tempoRestanteSec = ObterDouble("SessionTimeRemain");
            float bestLap = ObterFloat("LapBestLapTime");

            if (voltasRestantes > Config.LargeLapsRemaining || voltasRestantes <= 0)
            {
                if (bestLap > 0) voltasRestantes = tempoRestanteSec / bestLap;
            }

            d.LapsRemaining = voltasRestantes;
            d.FuelPerLap = fuelPerHour > 0 && bestLap > 0 ? (fuelPerHour / 3600.0) * bestLap : 0;

            if (d.FuelPerLap > 0 && d.LapsRemaining > 0)
            {
                double faltante = (d.FuelPerLap * d.LapsRemaining) - d.Combustivel;
                if (faltante < 0) faltante = 0;
                _litrosCalculadosParaFim = faltante + (d.FuelPerLap * _margemVoltasFuel);
                d.FuelToFinish = _litrosCalculadosParaFim;

                if (_autoFuelAtivo)
                {
                    int fuelTarget = (int)Math.Ceiling(_litrosCalculadosParaFim);
                    if (fuelTarget != _ultimoFuelEnviado)
                    {
                        Pit(IracingPitCommand.Fuel, fuelTarget);
                        _ultimoFuelEnviado = fuelTarget;
                        _ui.LogComando($"AutoFuel recalculado -> {fuelTarget}L");
                    }
                }
            }
        }
        catch (Exception ex) { _ui.LogComando("ERRO telemetria (fuel): " + ex.Message); }

        d.AutoFuelActive = _autoFuelAtivo;
        d.ServerStatus = "ok";
        EnviarJson(d);
    }

    private void EnviarJson(TelemetryData d)
    {
        string json = JsonSerializer.Serialize(d);
        foreach (var client in _clients.Values)
        {
            try { client.Send(json); }
            catch { }
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        Parar();
        _disposed = true;
    }
}