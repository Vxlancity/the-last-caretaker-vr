<div align="center">

# 🥽 The Last Caretaker · VR Mod

**Play The Last Caretaker in VR. One click installs the VR profile, the VR injector and a desktop shortcut.**

Made by [Vxlancity](https://github.com/Vxlancity). Fan project, not connected to Channel37.

[![Release](https://img.shields.io/badge/release-1.1.0-2ea44f?logo=github)](https://github.com/Vxlancity/the-last-caretaker-vr/releases/latest)
[![Engine](https://img.shields.io/badge/engine-Unreal%20Engine%205.8-1f6feb)](https://github.com/joeyhodge/UEVR)
[![Runtime](https://img.shields.io/badge/runtime-OpenXR%20%2F%20SteamVR-8957e5)](#-vr-mode)
[![Status](https://img.shields.io/badge/status-beta-orange)](#-limits)

[Download](#-download) · [Install](#-install) · [VR mode](#-vr-mode) · [What the fix does](#-what-the-fix-does) · [Controls](#-controls) · [Limits](#-limits) · [Files](#-files) · [Credits](#-credits) · [Help](#-help)

</div>

> [!IMPORTANT]
> This is not an official VR version. It is a profile and launcher for [UEVR](https://github.com/praydog/UEVR), the free Unreal VR injector. The game has no VR mode from the developers.

> [!NOTE]
> Status: beta. The installer is tested. The VR picture is not tested by this project. Feedback helps.

## 📥 Download

**[⬇️ Download TLCVR-Setup.exe](https://github.com/Vxlancity/the-last-caretaker-vr/releases/latest/download/TLCVR-Setup.exe)** (release 1.1.0)

All releases: [Releases](https://github.com/Vxlancity/the-last-caretaker-vr/releases).

The program needs no install. A double-click starts it.

## ⚙ Requirements

- The Last Caretaker (Steam or Epic, Early Access).
- Windows 10 or 11, a VR headset and an OpenXR runtime (Meta Quest Link, SteamVR or Virtual Desktop).
- .NET Desktop Runtime 6 or newer. Versions 8, 9 and 10 work too. Windows does not ship it: install the [.NET Desktop Runtime 10](https://dotnet.microsoft.com/download/dotnet/10.0) if it is missing.
- Internet on the first start. The setup loads UEVR (about 11 MB).

## 🎮 Install

| Step | Action |
|:--:|---|
| 1 | Start the headset and the OpenXR runtime. Close the game. |
| 2 | Run `TLCVR-Setup.exe`. Windows may say *Unknown publisher*: click **More info**, then **Run anyway**. The EXE is not signed. |
| 3 | Check the game folder. The setup finds Steam installs itself. If not, click **Suchen...** (*Browse*) and pick `...\Voyage\Voyage\Binaries\Win64`. |
| 4 | Click **Installieren** (*Install*). |
| 5 | Click **VR-Modus starten** (*Start VR mode*), or use the new desktop shortcut *The Last Caretaker VR*. |

The launcher does three things: it starts the game, starts UEVR and injects automatically. You do not pick a process in the injector.

In the game: **Insert** opens the UEVR menu. **L3+R3** works too.

<details>
<summary>Virus scanner warns about UEVRBackend.dll</summary>

This is a known false positive with VR injectors. Add `%LOCALAPPDATA%\TLCVR\UEVR` to your scanner exceptions.

</details>

## 🥽 VR mode

The VR mode is the setup window with the **VR-Modus starten** button, and the desktop shortcut. The game itself has no VR menu entry. A button inside the game menu would change game files and break with every update. So the entry is before the game.

The setup finds the VR runtime itself:

| Check | What it reads |
|---|---|
| OpenXR runtime | the Windows registry (SteamVR, Meta Quest Link, Virtual Desktop) |
| SteamVR | every Steam library, also on other drives |

With **Automatisch** (*Automatic*) it uses OpenXR when a runtime is there. If not, it uses SteamVR over OpenVR. It starts SteamVR when needed and waits until it is ready.

The **VR-Runtime** field lets you pick `SteamVR (OpenVR)` or `OpenXR` by hand. Command line: `--runtime=openvr`, `--runtime=openxr`, `--runtime=auto`.

## 🔧 What the fix does

| Part | What it does |
|---|---|
| **UEVR build for UE 5.8** | The official UEVR builds do not cover UE 5.8. The game runs on UE 5.8. This package loads a build with 5.8 code ([joeyhodge/UEVR](https://github.com/joeyhodge/UEVR)). The build is pinned to tag `121126protonwinepatches_pr46` and checked by SHA-256. |
| **SteamVR detection** | The setup reads the active OpenXR runtime and finds SteamVR in every Steam library. It starts SteamVR and waits for it. If SteamVR is missing, it says so at once, not after two minutes. |
| **Automatic inject** | The launcher starts UEVR with `--attach` and waits for the game. No process pick, no timing error. |
| **Profile for this game** | Base is the tested profile from **ricogs400** (Flat2VR Discord, Quest 3, Virtual Desktop, UEVR Nightly 1113). Changes: UObjectHook on at start, Insert as menu key. |
| **Comfort** | Motion blur, depth of field and HDR output off. UI distance set. Near clip is ready and can be switched on in the menu. |
| **Clean removal** | An old `config.txt` is saved as a backup. **Entfernen** (*Remove*) puts it back. |
| **No .NET 6 install** | The UEVR injector is built for .NET 6. The launcher starts it with `DOTNET_ROLL_FORWARD=LatestMajor`. It runs on .NET 8, 9 or 10 without an extra install. |

## 🕹 Controls

The game has no VR hands. UEVR maps the VR controllers to a gamepad. More is possible with **UObjectHook** in the UEVR menu: attach a tool to your hand, attach the camera to your head, attach the HUD to a hand. Guide: [docs/TUNING.md](docs/TUNING.md).

## ⚠ Limits

- **No hand tracking.** Grab and aim with gamepad buttons.
- **Performance.** UE 5.8 with Lumen is heavy in VR. Try medium graphics in the game, DLSS off and TSR 100 percent (the ricogs400 test setup), or DLSS Performance if it stutters.
- **Crashes can happen.** The game is Early Access. After a game update you may need to install the profile again.
- **VR picture not tested by this project.** The base profile ran on Quest 3 with Virtual Desktop. Other headsets may need small changes.

## 🧰 If it does not work

| Symptom | Cause and fix |
|---|---|
| Picture stays flat | Wrong runtime. Start the headset first. Pick `SteamVR (OpenVR)` or `OpenXR` in the setup. Turn HDR off in the game. |
| Game does not start | Start the game once from Steam or Epic. Check the path in the setup. |
| "UEVR closed at once" | Run the setup as administrator. |
| UEVR does not start at all | The .NET Desktop Runtime is missing. Install it (see Requirements). |
| Crash on inject | Turn DLSS Frame Generation off, lower the graphics, `VR` -> `Extreme Compatibility Mode`. |
| No picture in the headset | Start the headset before the game. |
| SmartScreen blocks | *More info* -> *Run anyway*. The EXE is not signed. |

More help: [docs/TUNING.md](docs/TUNING.md).

## 📁 Files

| Path | Content |
|---|---|
| `dist/TLCVR-Setup.exe` | Installer and launcher (Windows) |
| `profile/config.txt` | UEVR settings |
| `profile/user_script.txt` | Console commands that improve comfort |
| `src/Program.cs` | Entry point and command line |
| `src/Core.cs` | Detection, install, launch and removal |
| `src/MainForm.cs` | Setup window with the VR mode button |
| `build.ps1` | Builds the EXE with csc on Windows |
| `install.ps1` | Alternative without the EXE: copies only the profile |
| `docs/TUNING.md` | Fine-tuning, UObjectHook, troubleshooting |
| `CHANGELOG.md` | What changed |

The desktop shortcut is named *The Last Caretaker VR* and starts the VR mode. Your own shortcut with a fixed runtime: `TLCVR-Setup.exe --launch --runtime=openvr`.

## ✅ Tested

- Install, profile, UEVR download and shortcut: checked on Windows 11 with .NET 10 and the UEVR build from 11 Dec 2026.
- VR picture: not tested by this project. The base profile comes from ricogs400's tested Quest 3 + Virtual Desktop setup.

<details>
<summary>Build from source</summary>

```
powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1
```

</details>

## 🧾 Credits

| Part | Who | License |
|---|---|---|
| UEVR | [praydog](https://github.com/praydog) | own license |
| UEVR build for UE 5.8 | [joeyhodge](https://github.com/joeyhodge) | own license |
| Base profile | ricogs400 (Flat2VR Discord) | - |
| The game | [Channel37](https://channel37.com) | - |
| This VR mod | [Vxlancity](https://github.com/Vxlancity) | MIT |

## 💬 Help

Bugs and ideas about the **VR mod** -> open an issue in this repo: [Issues](https://github.com/Vxlancity/the-last-caretaker-vr/issues).

## 📜 License

The code in this repo is under the MIT license, see `LICENSE`.
UEVR is not included. The setup loads the pinned UE 5.8 build from [joeyhodge/UEVR](https://github.com/joeyhodge/UEVR), and UEVR keeps its own license.

This project is not connected to Channel37.

<div align="center">
<sub>Fan project for The Last Caretaker. Not made by Channel37, the developers of the game.</sub>

</div>
