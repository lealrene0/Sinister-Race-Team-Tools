# Sinister Setup Manager

[🇧🇷 Português](README.pt-BR.md) · **🇬🇧 English**

iRacing setup organiser. It takes the folder where you dump your downloads —
zips, `.sto` files, messy names — works out the car and track of each one, and
files everything into clean folders, with backup and a history of what was moved.

## The problem it solves

A setup downloaded from Garage61, Discord or a forum arrives as
`bmw_m4_gt3_spa_v3_HOTLAP_final(2).zip`. After 200 files you no longer know what
is what. Setup Manager reads the name, the zip contents and the source folder,
identifies car and track, and builds the right tree.

## How it works

```
Source folder (messy)
        ↓  name → zip → folder (in that priority)
   DetectionEngine (normalised tokens)
        ↓
   versioned catalogue of cars and tracks
        ↓
   FuzzyMatcher  →  AmbiguityResolver  →  AprendizadoAutomatico
        ↓
Organised folder + _NAO_IDENTIFICADOS quarantine
```

## What it does

- **Normalised-token detection engine** (`DetectionEngine.cs`) that resolves
  abbreviations, accents and name variations
- **Versioned catalogue** of cars and tracks, importable from the iRacing
  install with one button ("📥 Catálogo iRacing")
- **Automatic learning**: when you correct an identification, it remembers
- **Ambiguity resolution**: when two cars match, it asks instead of guessing
- **`_NAO_IDENTIFICADOS` quarantine** for whatever could not be identified
- **Automatic backup** before touching any folder (`BackupManager`)
- **Operation history**: what was moved, from where, to where
- **Discord export** and **unidentified export** for review
- **`.sto` reader**: opens the setup and reads the metadata inside
- Its own Inno Setup installer

## Requirements

- Windows 10/11 x64
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download)
- iRacing installed (to import the catalogue)

## Build

```bash
dotnet build SinisterSetupManager/SinisterSetupManager.csproj -c Release
```

`build.cmd` handles publish; `SinisterSetupManager.iss` builds the installer.

## Structure

```
SinisterSetupManager/
├── SinisterSetupManager.csproj   version 1.17.0
├── Form1.cs / Designer.cs        main window
├── DetectionEngine.cs            token detection engine
├── DetectionCatalog.cs           versioned catalogue
├── DetectionLogger.cs            log of what was detected
├── SetupScanner.cs               folder scanning
├── SetupOrganizador.cs           moves the files
├── SetupItem.cs                  a setup model
├── ArchiveProcessor.cs           reads zip and extracts information
├── LeitorSetupSto.cs             reads the .sto format
├── FuzzyMatcher.cs               approximate matching
├── NomeVariations.cs             name variations
├── NormalizadorPastas.cs         consistent folder names
├── AmbiguityResolver.cs          when two candidates tie
├── AprendizadoAutomatico.cs      memory of corrections
├── BackupDetector.cs / BackupManager.cs
├── OperacaoHistorico.cs          movement history
├── OrganizacaoPreset.cs          organisation presets
├── ConfiguracaoUsuario.cs        preferences
├── IRacingCalendar.cs            season calendar
├── ExportadorDiscord.cs          Discord export
├── ExportadorNaoIdentificados.cs
└── FormCadastroManual.cs         manual entry when detection fails
```

## Change history

See [MUDANCAS.md](MUDANCAS.md) (in Portuguese) — it documents the detection
engine rewrite and the five causes of the wrong-folder problem (the infamous
`bmw/circuit/`).

## License

MIT.
