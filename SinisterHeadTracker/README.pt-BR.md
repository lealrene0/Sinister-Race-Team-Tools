**🇧🇷 Português** · [🇬🇧 English](README.md)

# Sinister Head Tracker

Head tracking por webcam para simuladores. Rastreia a cabeça do piloto pela
câmera e envia o resultado para o jogo como um dispositivo de track IR — sem
usar LED, sem usar clipe refletivo, sem hardware extra além da webcam.

Feito para o iRacing, compatível com qualquer jogo que aceite FreeTrack ou
TrackIR via opentrack.

## Como funciona

```
Webcam
   ↓  captura
Rastreamento facial (landmarks)
   ↓
Estimativa de pose (yaw / pitch / roll)
   ↓
Suavização (One Euro Filter + deadzone)
   ↓
FreePIE / FreeTrack shared memory
   ↓
opentrack  →  jogo
```

O motor de rastreamento é o **opentrack oficial**, embarcado no app. Os motores
antigos (PFLD, rede neural em C#, DLL nativa em C++) foram aposentados: os
arquivos continuam no projeto por histórico, mas **não entram mais na
compilação**.

## O que faz

- Rastreamento pela webcam, sem hardware dedicado
- Estimativa de pose completa (yaw, pitch, roll) com `HeadPoseEstimator`
- **One Euro Filter** e **Unscented Deadzone Filter** para tirar o tremor
  sem adicionar lag
- **Só ativa quando o iRacing está aberto** (`IRacingWatcher`) — não gasta CPU
  fora da pista
- Envio por **FreePIE** (`FreePIESender`) e por memória compartilhada
  **FreeTrack** (`FreeTrackNativeProvider`)
- Inicializa com o Windows (`WindowsStartup`)
- Ícone na bandeja, minimiza sozinho

## Requisitos

- Windows 10/11 x64
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download)
- Webcam (qualquer uma que o Windows reconheça)
- [opentrack](https://github.com/opentrack/opentrack) para falar com o jogo
- O jogo precisa aceitar track IR (iRacing aceita nativamente)

## Compilar

```bash
dotnet build SinisterHeadTracker/SinisterHeadTracker.csproj -c Release
```

Instalador: Inno Setup com `Instalador.iss` ("Sinister Head Tracker").
O `Publicar.bat` automatiza o publish e o empacotamento.

## Estrutura

```
SinisterHeadTracker/
├── SinisterHeadTracker.csproj
├── Program.cs              entrada
├── MainForm.cs             janela principal
├── Core/
│   ├── CameraManager.cs            escolha e abertura da webcam
│   ├── LandmarkDetector.cs         detecção de landmarks faciais
│   ├── HeadPoseEstimator.cs        landmarks → yaw/pitch/roll
│   ├── OneEuroFilter.cs            suavização
│   ├── UnscentedDeadzoneFilter.cs  zona morta
│   ├── FreePIESender.cs            envio por FreePIE
│   ├── FreeTrackNativeProvider.cs  envio por memória compartilhada
│   ├── IRacingWatcher.cs           detecta se o iRacing está aberto
│   ├── OpenTrackEmbedder.cs        integração com o opentrack
│   ├── OpenTrackIni.cs             leitura/escrita do .ini do opentrack
│   ├── WindowsStartup.cs           iniciar com o Windows
│   └── AppSettings.cs              persistência das preferências
└── Assets/                 ícone e logo embutidos no .exe
```

## Nota sobre o opentrack

O runtime do opentrack **não está versionado aqui** (são ~295 MB de binários de
terceiros). Para montar a distribuição, baixe o opentrack oficial e copie a
pasta `install/` para `opentrack/install/`. Os avisos de licença de terceiros
ficam em `opentrack/install/doc/3rdparty-notices`.

## Licença

MIT para o código deste projeto. O opentrack tem licença própria.
