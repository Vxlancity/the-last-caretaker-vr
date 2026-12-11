# Changelog

## 1.1.0 (2026-12-11)

* **SteamVR-Erkennung.** Das Setup liest die aktive OpenXR-Runtime aus der
  Registry und findet SteamVR in jeder Steam-Bibliothek, auch auf anderen
  Laufwerken.
* **Runtime-Auswahl:** Automatisch, SteamVR (OpenVR) oder OpenXR. Auch per
  `--runtime=openvr|openxr|auto`.
* **SteamVR-Start:** Bei Bedarf startet das Setup SteamVR und wartet, bis es
  bereit ist.
* **VR-Modus-Knopf** im Setup-Fenster. Die Desktop-Verknuepfung startet direkt
  den VR-Modus.
* **Keine falschen Sicherungen mehr:** Eigene `config.txt` wird erkannt und
  nicht als Backup abgelegt.
* **Pruefung:** `--check` meldet `UNVOLLSTAENDIG`, wenn keine VR-Runtime da ist.
* **Klare Fehler:** SteamVR gewaehlt, aber nicht installiert, meldet das sofort.

## 1.0.0 (2026-12-11)

* Erste Version: EXE-Installer, UE-5.8-UEVR-Build mit SHA-256-Pruefung,
  Auto-Inject per `--attach`, Profil von ricogs400, `DOTNET_ROLL_FORWARD`.
