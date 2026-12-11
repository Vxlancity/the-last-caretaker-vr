# The Last Caretaker VR

Spielt **The Last Caretaker** in VR. Ein Klick installiert alles: Profil,
VR-Injektor und Start-Verknuepfung.

**Wichtig:** Das ist keine offizielle VR-Version. Es ist ein Profil fuer
[UEVR](https://github.com/praydog/UEVR), den freien Unreal-VR-Injektor.
Das Spiel hat keinen VR-Modus von den Entwicklern.

**Status: Beta.** Die Installation ist getestet. Das VR-Bild selbst wurde noch
nicht auf jeder Brille geprueft. Rueckmeldungen helfen.

## Download

* **[TLCVR-Setup.exe herunterladen](https://github.com/Vxlancity/the-last-caretaker-vr/raw/main/dist/TLCVR-Setup.exe)**
* Alle Dateien: `dist/TLCVR-Setup.exe` in diesem Repo

Das Programm braucht keine Installation. Doppelklick genuegt.

## Voraussetzungen

* The Last Caretaker (Steam oder Epic, Early Access)
* Windows 10/11, VR-Brille, OpenXR-Runtime (Meta Quest Link, SteamVR oder
  Virtual Desktop)
* .NET Desktop Runtime ab Version 6 (Windows 10/11 hat 6 oder neuer meist dabei)
* Internet fuer den ersten Start (laedt UEVR, ca. 11 MB)

## Installation

1. Brille und OpenXR-Runtime starten. Spiel schliessen.
2. `TLCVR-Setup.exe` starten. Windows zeigt vielleicht "Unbekannter
   Herausgeber": *Weitere Informationen* -> *Trotzdem ausfuehren*. Die EXE ist
   nicht signiert.
3. Spielordner pruefen. Das Programm findet Steam-Installationen selbst.
   Sonst `Suchen...` druecken und `...\Voyage\Voyage\Binaries\Win64` waehlen.
4. **Installieren** druecken.
5. **Spielen** druecken, oder die neue Desktop-Verknuepfung
   *The Last Caretaker VR* benutzen.

Manche Virenscanner melden `UEVRBackend.dll`. Das ist ein bekannter Fehlalarm
bei VR-Injektoren. Trage `%LOCALAPPDATA%\TLCVR\UEVR` als Ausnahme ein.

Der Start macht drei Dinge: Spiel starten, UEVR starten, automatisch
injizieren. Du musst im Injektor nichts auswaehlen.

Im Spiel: **Insert** oeffnet das UEVR-Menue. **L3+R3** geht auch.

## Was der Fix macht

* **UE-5.8-Build von UEVR.** Die offizielle UEVR-Version deckt nur UE 4.8 bis
  5.6 ab. Das Spiel laeuft auf UE 5.8. Dieses Paket laedt einen Build mit
  5.8-Code ([joeyhodge/UEVR](https://github.com/joeyhodge/UEVR)). Der Build ist
  auf einen festen Tag gesetzt und wird per SHA-256 geprueft.
* **Automatisches Injizieren.** Der Launcher startet UEVR mit `--attach` und
  wartet auf das Spiel. Keine Prozess-Auswahl, kein Timing-Fehler.
* **Profil fuer dieses Spiel.** Basis ist das getestete Profil von
  **ricogs400** aus dem Flat2VR-Discord (Quest 3, Virtual Desktop, UEVR
  Nightly 1113). Angepasst: UObjectHook ab Start an, Insert als Menue-Taste.
* **Komfort.** Motion Blur, Tiefenschaerfe und HDR-Ausgabe aus, UI-Abstand
  gesetzt. Near Clip ist vorbereitet und laesst sich im Menue einschalten.
* **Aufraeumen ohne Reste.** Alte `config.txt` wird gesichert, `Entfernen`
  stellt sie wieder her.
* **Kein .NET-6-Zwang.** Der UEVR-Injektor ist auf .NET 6 gebaut. Der Launcher
  startet ihn mit `DOTNET_ROLL_FORWARD=LatestMajor`. Damit laeuft er auch auf
  .NET 8, 9 oder 10, ohne Extra-Installation.

## Steuerung

Das Spiel hat keine VR-Haende. UEVR bildet die VR-Controller auf einen Gamepad
ab. Mehr geht ueber **UObjectHook** im UEVR-Menue: Werkzeug an die Hand haengen,
Kamera an den Kopf haengen, HUD an die Hand haengen. Anleitung:
[docs/TUNING.md](docs/TUNING.md).

## Grenzen

* **Kein Handtracking.** Greifen und Zielen laufen ueber Gamepad-Tasten.
* **Leistung.** UE 5.8 mit Lumen ist in VR teuer. Probiere im Spiel mittlere
  Grafik, DLSS aus und TSR 100 Prozent (so hat es ricogs400 getestet), oder
  DLSS Performance, wenn es ruckelt.
* **Abstuerze sind moeglich.** Das Spiel ist Early Access. Nach einem Update
  kann das Profil neu installiert werden muessen.
* **Nicht getestet auf jeder Brille.** Das Basis-Profil lief auf Quest 3 mit
  Virtual Desktop. Andere Brillen brauchen vielleicht kleine Anpassungen.

## Wenn es nicht klappt

Siehe [docs/TUNING.md](docs/TUNING.md). Kurz:

* Flaches Bild: OpenXR-Runtime pruefen, HDR im Spiel aus.
* "UEVR wurde sofort beendet": Setup als Administrator starten.
* Absturz beim Inject: im Spiel DLSS Frame Generation aus, Grafikeinstellungen
  runter, `VR` -> `Extreme Compatibility Mode`.
* Kein Bild in der Brille: Brille VOR dem Spiel starten.

## Dateien

| Pfad | Inhalt |
| --- | --- |
| `dist/TLCVR-Setup.exe` | Installer und Launcher (Windows) |
| `profile/config.txt` | UEVR-Einstellungen |
| `profile/user_script.txt` | Konsolen-Befehle fuer Komfort |
| `src/TLCVR.cs` | Quellcode des Installers |
| `build.ps1` | Baut die EXE mit csc aus Windows |
| `install.ps1` | Alternative ohne EXE: kopiert nur das Profil |
| `docs/TUNING.md` | Feintuning, UObjectHook, Fehlersuche |

## Getestet

* Installation, Profil, UEVR-Download und Start-Verknuepfung: geprueft auf
  Windows 11 mit .NET 10 und UEVR-Build vom 11.12.2026.
* VR-Bild: noch nicht auf jeder Brille geprueft. Das Profil kommt aus einem
  getesteten Quest-3-Setup (Virtual Desktop).

## Selbst bauen

```
powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1
```

## Danke

* **praydog** fuer UEVR
* **joeyhodge** fuer den UE-5.8-Build
* **ricogs400** fuer das Profil (Flat2VR Discord)
* **Channel37** fuer das Spiel

## Lizenz

Der Code in diesem Repo steht unter der MIT-Lizenz, siehe `LICENSE`.
UEVR ist nicht enthalten. Es wird bei der Installation von den offiziellen
GitHub-Releases geladen und behaelt seine eigene Lizenz.

Dieses Projekt ist nicht mit Channel37 verbunden.
