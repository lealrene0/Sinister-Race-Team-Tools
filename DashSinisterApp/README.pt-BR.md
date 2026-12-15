**🇧🇷 Português** · [🇬🇧 English](README.md)

# DashSinisterApp

Painel de telemetria do iRacing no celular Android. Conecta por WebSocket ao
[MeuDashboardSimRacing](../MeuDashboardSimRacing/) rodando no PC e mostra
velocidade, RPM, marcha, bandeiras e LEDs de troca — com os botões que mexem
no carro.

## O que faz

- **LEDs de troca**: acendem progressivamente até o ponto de troca e piscam
  depois dele (configurável em `Config.cs`: `MaxRpm 7200`, `ShiftPointRpm 6800`)
- **Bandeiras**: piscam em `FlagBlinkIntervalMs` (400 ms)
- **Pit**: segura a indicação por `PitSafetyHoldMs` (3 s) para não sumir rápido
- **Watchdog**: se ficar 5 s sem pacote, tenta reconectar; se ficar 5 minutos
  sem o servidor, avisa
- **Anti burn-in**: desloca a imagem a cada 5 minutos (`PixelShiftIntervalMinutes`)
- **Reconexão automática** a cada 500 ms
- Entrada de IP do PC com prefixo `192.168.` já preenchido

## Como funciona

```
MeuDashboardSimRacing (PC)  ──WebSocket:8080──►  DashSinisterApp (Android)
                                                        │
                        botões (pit, TC, ABS, freio) ───┘
                                        volta como comando
```

Os comandos e o formato dos dados vêm do projeto `DashSinister.Shared` do
servidor — o contrato é um só.

## Requisitos

- Android 8.0 (API 26) ou superior
- .NET SDK 10 com workload MAUI para compilar
- PC e celular na mesma rede Wi-Fi
- Servidor `DashSinister.Server` rodando

## Compilar

```bash
dotnet build DashSinisterApp/DashSinisterApp.csproj -c Release -f net10.0-android
```

O projeto está configurado **só para Android** — sem peso morto de iOS, Mac ou
Windows. Para gerar o APK, use o Visual Studio ou:

```bash
dotnet publish DashSinisterApp/DashSinisterApp.csproj -f net10.0-android -c Release
```

## Configuração

Tudo em `Config.cs`, num só lugar:

| Constante | Padrão | O que é |
|---|---|---|
| `MaxRpm` | 7200 | teto do conta-giros |
| `ShiftPointRpm` | 6800 | ponto de troca |
| `WebSocketPort` | 8080 | porta do servidor |
| `LedBlinkIntervalMs` | 150 | pisca dos LEDs |
| `FlagBlinkIntervalMs` | 400 | pisca das bandeiras |
| `WatchdogIntervalSeconds` | 5 | intervalo do watchdog |
| `WatchdogTimeoutMinutes` | 5 | tempo até avisar |
| `PixelShiftIntervalMinutes` | 5 | anti burn-in |
| `PitSafetyHoldMs` | 3000 | retenção da indicação de pit |
| `ReconnectDelayMs` | 500 | espera antes de reconectar |

## Estrutura

```
DashSinisterApp/
├── DashSinisterApp.csproj
├── Config.cs               todas as constantes num só lugar
├── MainPage.xaml(.cs)      tela principal: telemetria, LEDs, botões
├── App.xaml(.cs)
├── AppShell.xaml(.cs)
├── MauiProgram.cs
└── Platforms/Android/      manifest, MainActivity, MainApplication
```

## Licença

MIT.
