# Sinister Race Team — tools for sim racing

[🇧🇷 Português](README.pt-BR.md) · **🇬🇧 English**

A collection of desktop and Android applications built for sim racing (iRacing)
and personal financial control. All in C#, Java or JavaScript — no paid services,
no mandatory accounts.

| Project | Platform | What it is |
|---|---|---|
| [ApexFilter](ApexFilter/) | Windows (WinForms, .NET 10) | Steering wheel response filter through vJoy |
| [SinisterHeadTracker](SinisterHeadTracker/) | Windows (.NET 8) | Webcam head tracking for iRacing |
| [MeuDashboardSimRacing](MeuDashboardSimRacing/) | Windows (server) | iRacing telemetry over WebSocket |
| [DashSinisterApp](DashSinisterApp/) | Android (MAUI) | Telemetry dashboard on the phone |
| [SinisterSetupManager](SinisterSetupManager/) | Windows (.NET 8) | iRacing setup organiser |
| [Lastro](Lastro/) | Android (MAUI) | Trading capital and goal tracking |
| [CompoundIntraday](CompoundIntraday/) | Web + Android | Trade journal and financial planning |
| [android-native](android-native/) | Android (Java) | MobileDesk: control the PC from the phone |

## How this repository is organised

Each folder is an **independent project**: it has its own solution, its own
README and builds on its own. There is deliberately no single solution at the
root — that way a project can be copied out without dragging the others along.

Every project ships documentation in two languages:

```
<Project>/
├── README.md         English
└── README.pt-BR.md   Português
```

## How the pieces fit together

Two of the projects are a pair and work best together:

```
iRacing  →  MeuDashboardSimRacing (PC)  ──WebSocket──►  DashSinisterApp (phone)
                        ▲                                        │
                        └────────── commands back ───────────────┘
```

`SinisterHeadTracker` and `ApexFilter` are independent tools that both plug into
iRacing through the input layer.

## General requirements

- **Windows**: .NET SDK 8 (most projects) or .NET SDK 10 (ApexFilter, Lastro,
  DashSinisterApp)
- **Android**: Android Studio with SDK 35, JDK 17
- **Web (CompoundIntraday)**: Node.js 20+
- **Installers**: Inno Setup 6 (the `.iss` files in each project)

## What is not here

Compiled binaries, installers, `bin/`, `obj/`, `publish/`, `dist/`,
`node_modules/` and the opentrack runtime were deliberately left out: they are
build output. To generate them, see each project's README.

## Documentation

- [docs/](docs/) — build notes, package verification, and the original July 2026
  Setup Manager README

## License

MIT — see [LICENSE.txt](LICENSE.txt). The opentrack runtime used by
SinisterHeadTracker has its own license (see `doc/3rdparty-notices` in the
official opentrack distribution).

## Author

Sinister Race Team / Rene Oliveira
