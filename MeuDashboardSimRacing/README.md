# MeuDashboardSimRacing (Sinister Dashboard Server)

[🇧🇷 Português](README.pt-BR.md) · **🇬🇧 English**

iRacing telemetry server. It reads the simulator through the IRSDK API, serves
everything over WebSocket and accepts commands back — so a phone or tablet can
be the car's dashboard, and the dashboard buttons act on the game.

## Why it exists

iRacing shows telemetry on the PC screen. If you want the dashboard on a phone,
a second monitor or a tablet bolted to the wheel, something has to read the
IRSDK and publish the data. That something is this server.

## How it works

```
iRacing  →  IRSDKSharper  →  TelemetriaSinister  →  WebSocket (Fleck)
                                                          ↓
                                                   phone / tablet
                                                          ↓
                                        command back (pit, TC, ABS…)
                                                          ↓
                                              InputSimulator → keyboard
```

## What it does

- Reads iRacing telemetry in real time through the IRSDK
- Publishes over WebSocket to several clients at once
  (`ConcurrentDictionary` of connections)
- Receives commands back and turns them into keystrokes for the game
- **Automatic fuel calculation**: litres to the end, configurable lap margin,
  and automatic fill at the pit stop
- Its own UI with Start/Stop buttons and a tray icon

## Accepted commands

The contract lives in `DashSinister.Shared/Commands.cs` and is shared between
server and client, so the two can never drift apart.

| Group | Commands |
|---|---|
| Lights | `FLASH` |
| Wipers | `WIPERS` |
| Ignition | `STARTER_DOWN`, `STARTER_UP`, `IGNITION_DOWN`, `IGNITION_UP` |
| Aids | `TC_UP`, `TC_DOWN`, `ABS_UP`, `ABS_DOWN` |
| Brake | `BB_UP`, `BB_DOWN` |
| Pit | `PIT_LIMITER`, `PIT_FAST_REPAIR`, `PIT_AUTO_FUEL_TOGGLE`, `PIT_CLEAR_FUEL` |
| Car | `TEAR_OFF`, `DASH_PAGE`, `TOGGLE_TIRES`, `COMPOUND_SLICK`, `COMPOUND_WET` |

## Requirements

- Windows 10/11 x64
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download)
- iRacing installed (the IRSDK ships with the game)
- Local network — the phone must be on the same Wi-Fi

## Build

```bash
dotnet build DashSinister.Server/DashSinister.Server.csproj -c Release
```

Installer: Inno Setup with `DashSinisterServer_Setup.iss`.

## Structure

```
MeuDashboardSimRacing/
├── DashSinister.Server/
│   ├── Program.cs            entry point
│   ├── ServidorUI.cs         window, buttons, tray
│   ├── TelemetriaSinister.cs main loop: IRSDK → WebSocket → commands
│   └── Config.cs             ports, margins, timings
├── DashSinister.Shared/
│   ├── Commands.cs           command contract (single source)
│   └── TelemetryData.cs      shape of the data sent
└── DashSinisterServer_Setup.iss
```

## Dependencies

| Package | Purpose |
|---|---|
| `IRSDKSharper` 1.1.4 | iRacing IRSDK reading |
| `Fleck` 1.2.0 | WebSocket server |
| `InputSimulator` 1.0.4 | send keystrokes to the game |

## The client

The Android app that consumes this server is
[DashSinisterApp](../DashSinisterApp/), in the folder next door.

## License

MIT.
