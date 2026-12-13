# Changelog

## 1.2.0 (2026-12-13)

* **English installer.** The setup window is now fully in English.
* **Modern design.** Dark theme, rounded cards, a clear status line, a custom
  runtime menu and a larger activity log.
* **Correct first start.** The window shows the saved game folder as soon as it
  opens.

## 1.1.0 (2026-12-11)

* **SteamVR detection.** The setup reads the active OpenXR runtime from the
  registry and finds SteamVR in every Steam library, also on other drives.
* **Runtime choice:** Automatic, SteamVR (OpenVR) or OpenXR. Also with
  `--runtime=openvr|openxr|auto`.
* **SteamVR start:** The setup starts SteamVR when needed and waits until it is
  ready.
* **VR mode button** in the setup window. The desktop shortcut starts the VR
  mode directly.
* **No false backups:** The setup recognizes its own `config.txt` and does not
  save it as a backup.
* **Check:** `--check` reports `INCOMPLETE` when no VR runtime is there.
* **Clear errors:** SteamVR selected but not installed reports at once.

## 1.0.0 (2026-12-11)

* First version: EXE installer, UE-5.8 UEVR build with SHA-256 check,
  auto-inject with `--attach`, profile from ricogs400, `DOTNET_ROLL_FORWARD`.
