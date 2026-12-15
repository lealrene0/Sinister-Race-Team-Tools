# ApexFilter (Sinister Filter)

[🇧🇷 Português](README.pt-BR.md) · **🇬🇧 English**

Steering response filter for racing wheels on Windows. It reads the wheel
through XInput, applies adjustable response curves and deadzone, and sends the
result to a virtual vJoy joystick — which is what the game actually sees.

Built for iRacing, but works with any game that accepts DirectInput/XInput.

## Why it exists

Wheels with a short travel (G29, G920, T150) feel twitchy near the centre and
slow at the edges. ApexFilter lets you draw the curve for each axis separately —
steering, brake and throttle — and see the result on a live graph before you
feel it in the car.

## What it does

- **Per-axis curve**: steering, brake and throttle, each with its own exponent
- **Optional saturation**: trims the top of the travel without losing
  resolution in the middle
- **Deadzone and smoothing (EMA)**: kills the jitter of a small stick
- **Rotation speed limiter**: minimum milliseconds from centre to full lock
- **Live preview**: the graph draws the same function that runs in real time,
  with a marker showing where the wheel is right now
- **Active/paused mode**: toggles the filter without closing the app
- **Debounced auto-save**: move a slider, it is saved — no save button
- **vJoy reconnection**: releases and reacquires the device without a restart
- **Single instance**: a mutex stops two copies fighting over the same vJoy id
- **System tray**: the app minimises and keeps running

## How it works inside

```
Physical wheel (XInput)
        ↓  scans all 4 slots, never sticks to slot 0
    ApplyCurve(exponent, deadzone, saturation)
        ↓
    EMA smoothing + speed limiter
        ↓
    vJoy (virtual joystick)
        ↓
      iRacing
```

The triggers (LT/RT) are handled independently: throttle and brake can be
pressed at the same time and neither cancels the other.

## Requirements

- Windows 10/11 x64
- [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download)
- [vJoy](https://sourceforge.net/projects/vjoystick/) installed — the app uses
  `vJoyInterfaceWrap.dll` from `C:\Program Files\vJoy\x64\`
- A wheel recognised by XInput

## Build

```bash
dotnet build ApexFilter/ApexFilter.csproj -c Release
```

The installer is generated with Inno Setup from `ApexFilter/ApexFilter.iss`
(product: "Sinister Filter", publisher: Sinister Race Team).

## Configuration

The app writes a JSON file with the value of each axis. An older config without
the newer fields (deadzone, smoothing, max speed) falls back to the defaults —
it will not break.

| Field | Default | Meaning |
|---|---|---|
| `CurvaDirecao` | 3.0 | steering exponent |
| `SatDirecao` | 0.85 | steering saturation |
| `CurvaFreio` | 2.0 | brake exponent |
| `CurvaAcel` | 2.0 | throttle exponent |
| `Deadzone` | 0.0 | dead zone |
| `Suavizacao` | 0.2 | EMA factor |
| `VelocidadeMaxMs` | 120 | ms for full travel; 0 = unlimited |

## Structure

```
ApexFilter/
├── ApexFilter.csproj      WinForms project, net10.0-windows
├── Program.cs             entry point + single-instance mutex
├── ApexForm.cs            UI, curves, input loop, vJoy
├── ApexFilter.iss         Inno Setup installer
├── vJoyInterface.dll      vJoy SDK
└── Resources/AppIcon/     icon
```

## License

MIT.
