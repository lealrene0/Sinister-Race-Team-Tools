# Sinister Head Tracker

[🇧🇷 Português](README.pt-BR.md) · **🇬🇧 English**

Webcam head tracking for simulators. It tracks the driver's head with a camera
and sends the result to the game as a track IR device — no LED clip, no
reflective marker, nothing extra beyond the webcam.

Built for iRacing, compatible with any game that accepts FreeTrack or TrackIR
through opentrack.

## How it works

```
Webcam
   ↓  capture
Face landmarks
   ↓
Pose estimation (yaw / pitch / roll)
   ↓
Smoothing (One Euro Filter + deadzone)
   ↓
FreePIE / FreeTrack shared memory
   ↓
opentrack  →  game
```

The tracking engine is the **official opentrack**, bundled with the app. The
older engines (PFLD, a C# neural network, a native C++ DLL) were retired: the
files are still in the project for history, but they **no longer take part in
the build**.

## What it does

- Webcam tracking, no dedicated hardware
- Full pose estimation (yaw, pitch, roll) via `HeadPoseEstimator`
- **One Euro Filter** and **Unscented Deadzone Filter** to remove jitter without
  adding lag
- **Only runs while iRacing is open** (`IRacingWatcher`) — no CPU wasted outside
  the sim
- Output through **FreePIE** (`FreePIESender`) and **FreeTrack** shared memory
  (`FreeTrackNativeProvider`)
- Starts with Windows (`WindowsStartup`)
- Tray icon, minimises itself

## Requirements

- Windows 10/11 x64
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download)
- A webcam (any one Windows recognises)
- [opentrack](https://github.com/opentrack/opentrack) to talk to the game
- A game that accepts track IR (iRacing does natively)

## Build

```bash
dotnet build SinisterHeadTracker/SinisterHeadTracker.csproj -c Release
```

Installer: Inno Setup with `Instalador.iss` ("Sinister Head Tracker").
`Publicar.bat` automates publish and packaging.

## Structure

```
SinisterHeadTracker/
├── SinisterHeadTracker.csproj
├── Program.cs              entry point
├── MainForm.cs             main window
├── Core/
│   ├── CameraManager.cs            webcam selection and opening
│   ├── LandmarkDetector.cs         facial landmark detection
│   ├── HeadPoseEstimator.cs        landmarks → yaw/pitch/roll
│   ├── OneEuroFilter.cs            smoothing
│   ├── UnscentedDeadzoneFilter.cs  dead zone
│   ├── FreePIESender.cs            FreePIE output
│   ├── FreeTrackNativeProvider.cs  shared memory output
│   ├── IRacingWatcher.cs           detects whether iRacing is running
│   ├── OpenTrackEmbedder.cs        opentrack integration
│   ├── OpenTrackIni.cs             reads/writes the opentrack .ini
│   ├── WindowsStartup.cs           start with Windows
│   └── AppSettings.cs              preference persistence
└── Assets/                 icon and logo embedded in the .exe
```

## A note on opentrack

The opentrack runtime is **not versioned here** (it is ~295 MB of third-party
binaries). To assemble the distribution, download the official opentrack and
copy its `install/` folder into `opentrack/install/`. Third-party license
notices live in `opentrack/install/doc/3rdparty-notices`.

## License

MIT for this project's code. opentrack has its own license.
