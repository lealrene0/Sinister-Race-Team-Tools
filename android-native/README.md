# MobileDesk — Android client

[🇧🇷 Português](README.pt-BR.md) · **🇬🇧 English**

Turns the phone into a keyboard, mouse and control panel for the PC. Built for
gaming and working on Windows from a distance, on the same Wi-Fi network, with no
cloud, no account and no paid service.

This repository is only the **Android client**. The server
(`MobileDesk-Windows-11.exe`) runs on the PC and listens on port 8765.

## How it works

```
Phone (this app)  ──HTTP──►  MobileDesk-Windows-11.exe  (PC, port 8765)
   │                                    │
   └── /api/pair      pairing by 6-digit PIN
       /api/input     mouse and keyboard
       /api/clipboard clipboard
       /api/status    PC state
```

Communication is **plain HTTP**, meant for a trusted home LAN. Do not forward
port 8765 to the internet.

## What the phone does

**Mouse**
- drag on the touchpad moves the cursor
- tap = click
- long press = drag
- two fingers = scroll
- two-finger tap = right click
- left / right / middle buttons, double click and manual hold

**Keyboard**
- letters, numbers, punctuation, navigation keys, numpad
- Ctrl / Alt / Shift / Win
- F1 to F12 and Windows shortcuts
- combinations (Ctrl+C, Ctrl+V…)
- press-and-hold and release — required in games
- Unicode characters and a Paste mode

**Clipboard**
- sends text from Android to Windows

**PC**
- open terminal, lock, shut down, restart, cancel

## How to build the APK

This repository contains the **project**, not a ready-made APK.

1. Install Android Studio
2. Open this folder in Android Studio
3. Wait for the Gradle sync and the **Android SDK 35** install (the app uses
   Android Gradle Plugin 8.7.3 and JDK 17)
4. `Build → Build Bundle(s) / APK(s) → Build APK(s)`
5. The debug APK lands in `app/build/outputs/apk/debug/app-debug.apk`
6. Copy it to the phone and install. If Android asks, allow installation for the
   chosen file manager only
7. Open MobileDesk, type the PC's private IPv4 address and the 6-digit PIN

### Build with GitHub Actions

The `.github/workflows/android-apk.yml` workflow builds the APK on every push or
manual run. The artifact appears under **Actions → Artifacts**.

## Requirements

- Android 8.0 (API 26) or newer
- Same private Wi-Fi network as the PC
- `MobileDesk-Windows-11.exe` running on the PC, port 8765

## Structure

```
android-native/
├── build.gradle
├── settings.gradle
├── gradle.properties
├── app/
│   ├── build.gradle
│   └── src/main/
│       ├── AndroidManifest.xml
│       ├── java/com/mobiledesk/remote/MainActivity.java
│       └── res/                    icons in every density
├── .github/workflows/android-apk.yml
├── LEIA-ME-ANDROID.txt             original guide, in Portuguese
└── LICENSE.txt                     MIT
```

## Validation status — read this

The project was prepared in Java/Gradle, but **the APK was neither built nor
tested on an Android phone** in the environment where it was written (no Android
SDK/Gradle was available there). The Windows server was compiled.

In other words: the code is complete and the build path is described, but the
first real build is yours.

## Known limitations

- Plain HTTP — home network only
- Real Ctrl+Alt+Del is protected by Windows and cannot be simulated
- Games with anti-cheat may refuse simulated input

## License

MIT — see [LICENSE.txt](LICENSE.txt).
