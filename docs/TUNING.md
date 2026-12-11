# Feintuning und Fehlersuche

Alles hier stellst du im **UEVR-Menue** ein. Oeffnen: **Insert** (oder
**L3+R3**). Werte werden beim Beenden in
`%APPDATA%\UnrealVRMod\VoyageSteam-Win64-Shipping\config.txt` gespeichert.

Das mitgelieferte Profil kommt von **ricogs400** (Flat2VR) und wurde auf Quest 3
mit Virtual Desktop und UEVR Nightly 1113 getestet. Es ist der beste Startpunkt,
den es fuer dieses Spiel gibt.

## SteamVR oder OpenXR

Das Setup liest die aktive OpenXR-Runtime aus der Registry und findet SteamVR
ueber die Steam-Bibliotheken. Bei **Automatisch** gilt:

* OpenXR-Runtime vorhanden -> OpenXR. Ist es SteamVR, startet das Setup SteamVR.
* Keine OpenXR-Runtime, aber SteamVR da -> SteamVR per OpenVR.
* Nichts gefunden -> Fehlermeldung mit Link.

Feste Wahl im Setup-Fenster oder mit `--runtime=openvr`, `--runtime=openxr`,
`--runtime=auto`. Wenn SteamVR nicht startet: SteamVR einmal von Hand oeffnen,
dann erneut versuchen.

## Erster Start: die drei wichtigsten Hebel

1. **Grafik im Spiel auf Mittel.** Ricogs400 spielte mit mittleren
   Einstellungen, Sichtfeld 90, DLSS aus und TSR auf 100 Prozent. Das ist
   scharf, aber teuer. Wenn es ruckelt: DLSS auf Performance.
2. **Frame Generation aus.** DLSS/FSR Frame Generation bricht in VR.
3. **Render-Methode.** Standard ist `Native Stereo`. Bei Grafikfehlern im Menue
   unter `VR` auf `Synchronized Sequential` stellen.

## Bild und Komfort

| Problem | Einstellung |
| --- | --- |
| Welt zu klein oder zu gross | `VR` -> `World Scale` (0.8 bis 1.2) |
| Nahbereich abgeschnitten | `VR` -> `Custom ZNear` an, Wert 0.03 bis 0.10 |
| Drehen mit Stick zu schnell | `VR` -> `Snap Turn` an, Winkel 30 bis 45 |
| HUD zu weit weg | `UI` -> `Distance` (10 ist Standard im Profil) und `Size` |
| HUD folgt dem Kopf | `UI` -> `Follow View` aus |
| Bild doppelt oder unscharf | `VR` -> `Rendering Method` wechseln |

## Objekte an die Hand haengen (UObjectHook)

Das Profil hat UObjectHook ab Start an. So haengst du Werkzeug oder HUD an
einen Controller:

1. Werkzeug in die Hand nehmen, dann **Insert** -> **UObjectHook**.
2. In der Objektliste die `SkeletalMeshComponent` des Werkzeugs suchen.
3. `Attach` auf den Controller legen und mit den Reglern ausrichten.
4. Das HUD haengt ricogs400 an die rechte Hand. Dann kannst du mit der Hand
   zielen und Gegenstaende bewegen.

Die Objektnamen koennen sich mit Spiel-Updates aendern. Dann neu suchen.

## Kamera wackelt im Boot

Wenn die Kamera Spiel-Animationen mitmacht: `UObjectHook` -> Kamera-Komponente
des Spielers -> `Attach Camera`. Danach folgt die Kamera nur dem Kopf.

## Mehr Leistung (optional)

Im UEVR-Menue unter `Console/CVars` eintragen und testen:

```
r.AmbientOcclusionLevels 1
r.SubsurfaceScattering 0
r.LightCulling.Quality 0
r.MotionBlurQuality 0
```

Das senkt die Last, aendert aber das Aussehen. Das Profil setzt diese Werte
absichtlich nicht, damit das Bild gut aussieht.

## Fehler tabelle

| Symptom | Ursache und Loesung |
| --- | --- |
| Bild bleibt flach | Falscher Runtime. Brille zuerst starten. Im Setup `SteamVR (OpenVR)` oder `OpenXR` fest waehlen. HDR im Spiel aus. |
| SteamVR startet nicht | SteamVR einmal von Hand starten. Pruefe den Pfad im Setup-Status. |
| Absturz beim Inject | UEVR-Build passt nicht. Das Setup laedt den 5.8-Build. Dann `VR` -> `Extreme Compatibility Mode` an. |
| Schwarzes Bild, Ton laeuft | `VR` -> `Rendering Method` auf `Synchronized Sequential`. |
| Nur 60 FPS | Motion Smoothing/ASW im Runtime-Treiber aus. |
| Menue geht nicht auf | Fokus liegt beim Spiel. `Alt+Tab` zum Spiel, dann `Insert`. |
| Nach Update kaputt | `TLCVR-Setup.exe` erneut starten und `Installieren` druecken. |
| Spiel startet nicht | Spiel einmal ueber Steam starten. Pruefe den Pfad im Setup. |
| SmartScreen blockt | *Weitere Informationen* -> *Trotzdem ausfuehren*. Die EXE ist nicht signiert. |
| Antivirus loescht DLL | UEVR-Ordner in den Ausnahmen eintragen. `%LOCALAPPDATA%\TLCVR\UEVR`. |

## Zuruecksetzen

`Entfernen` in der Setup-EXE loescht Profil und Verknuepfung und stellt die
letzte `config.txt.bak-*` wieder her. UEVR bleibt liegen. Hart zuruecksetzen:
Ordner `%APPDATA%\UnrealVRMod\VoyageSteam-Win64-Shipping` loeschen und neu
installieren.

## Logs

* Setup: `%LOCALAPPDATA%\TLCVR\install.log`
* UEVR: `%APPDATA%\UnrealVRMod\VoyageSteam-Win64-Shipping\log.txt`
