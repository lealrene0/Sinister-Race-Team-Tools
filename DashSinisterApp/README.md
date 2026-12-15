# DashSinisterApp

[🇧🇷 Português](README.pt-BR.md) · **🇬🇧 English**

iRacing telemetry dashboard on an Android phone. It connects over WebSocket to
[MeuDashboardSimRacing](../MeuDashboardSimRacing/) running on the PC and shows
speed, RPM, gear, flags and shift lights — with the buttons that act on the car.

## What it does

- **Shift lights**: light up progressively towards the shift point and blink
  past it (configurable in `Config.cs`: `MaxRpm 7200`, `ShiftPointRpm 6800`)
- **Flags**: blink at `FlagBlinkIntervalMs` (400 ms)
- **Pit**: holds the indication for `PitSafetyHoldMs` (3 s) so it does not
  vanish too quickly
- **Watchdog**: after 5 s without a packet it tries to reconnect; after 5
  minutes without the server it warns you
- **Anti burn-in**: shifts the image every 5 minutes
  (`PixelShiftIntervalMinutes`)
- **Automatic reconnect** every 500 ms
- PC IP field pre-filled with the `192.168.` prefix

## How it works

```
MeuDashboardSimRacing (PC)  ──WebSocket:8080──►  DashSinisterApp (Android)
                                                        │
                        buttons (pit, TC, ABS, brake) ──┘
                                        back as a command
```

The commands and the data format come from the server's `DashSinister.Shared`
project — there is only one contract.

## Requirements

- Android 8.0 (API 26) or newer
- .NET SDK 10 with the MAUI workload to build
- PC and phone on the same Wi-Fi network
- `DashSinister.Server` running

## Build

```bash
dotnet build DashSinisterApp/DashSinisterApp.csproj -c Release -f net10.0-android
```

The project targets **Android only** — no dead weight from iOS, Mac or Windows.
To produce the APK, use Visual Studio or:

```bash
dotnet publish DashSinisterApp/DashSinisterApp.csproj -f net10.0-android -c Release
```

## Configuration

Everything is in `Config.cs`, in one place:

| Constant | Default | Meaning |
|---|---|---|
| `MaxRpm` | 7200 | tachometer ceiling |
| `ShiftPointRpm` | 6800 | shift point |
| `WebSocketPort` | 8080 | server port |
| `LedBlinkIntervalMs` | 150 | LED blink |
| `FlagBlinkIntervalMs` | 400 | flag blink |
| `WatchdogIntervalSeconds` | 5 | watchdog interval |
| `WatchdogTimeoutMinutes` | 5 | time until it warns |
| `PixelShiftIntervalMinutes` | 5 | anti burn-in |
| `PitSafetyHoldMs` | 3000 | pit indication hold |
| `ReconnectDelayMs` | 500 | wait before reconnecting |

## Structure

```
DashSinisterApp/
├── DashSinisterApp.csproj
├── Config.cs               every constant in one place
├── MainPage.xaml(.cs)      main screen: telemetry, LEDs, buttons
├── App.xaml(.cs)
├── AppShell.xaml(.cs)
├── MauiProgram.cs
└── Platforms/Android/      manifest, MainActivity, MainApplication
```

## License

MIT.
