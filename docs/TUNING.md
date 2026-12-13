# Fine-tuning and troubleshooting

Set everything here in the **UEVR menu**. Open it with **Insert** (or
**L3+R3**). The menu saves the values in
`%APPDATA%\UnrealVRMod\VoyageSteam-Win64-Shipping\config.txt`.

The included profile comes from **ricogs400** (Flat2VR). It was tested on Quest 3
with Virtual Desktop and UEVR Nightly 1113. It is the best starting point for
this game.

## SteamVR or OpenXR

The setup reads the active OpenXR runtime from the registry and finds SteamVR
through the Steam libraries. With **Automatic**:

* OpenXR runtime found -> OpenXR. If it is SteamVR, the setup starts SteamVR.
* No OpenXR runtime, but SteamVR is there -> SteamVR over OpenVR.
* Nothing found -> an error message with a link.

Pick a fixed runtime in the setup window or with `--runtime=openvr`,
`--runtime=openxr`, `--runtime=auto`. If SteamVR does not start: open SteamVR
by hand once, then try again.

## First start: the three most important settings

1. **Game graphics on medium.** ricogs400 played with medium settings, field of
   view 90, DLSS off and TSR at 100 percent. That is sharp but expensive. If it
   stutters: DLSS on Performance.
2. **Frame Generation off.** DLSS/FSR Frame Generation breaks in VR.
3. **Render method.** Default is `Native Stereo`. On graphics errors in the
   menu, set `VR` -> `Synchronized Sequential`.

## Picture and comfort

| Problem | Setting |
| --- | --- |
| World too small or too big | `VR` -> `World Scale` (0.8 to 1.2) |
| Close range cut off | `VR` -> `Custom ZNear` on, value 0.03 to 0.10 |
| Stick turning too fast | `VR` -> `Snap Turn` on, angle 30 to 45 |
| HUD too far away | `UI` -> `Distance` (10 is the profile default) and `Size` |
| HUD follows the head | `UI` -> `Follow View` off |
| Picture double or blurry | Switch `VR` -> `Rendering Method` |

## Attach objects to your hand (UObjectHook)

The profile has UObjectHook on at start. Attach a tool or the HUD to a
controller:

1. Pick up the tool, then press **Insert** -> **UObjectHook**.
2. Find the tool's `SkeletalMeshComponent` in the object list.
3. Put `Attach` on the controller and align it with the sliders.
4. ricogs400 attaches the HUD to the right hand. Then you can aim with the hand
   and move objects.

Object names can change with game updates. Search again then.

## Camera shakes in the boat

If the camera follows game animations: `UObjectHook` -> player camera component
-> `Attach Camera`. After that the camera follows only your head.

## More performance (optional)

Enter these in the UEVR menu under `Console/CVars` and test:

```
r.AmbientOcclusionLevels 1
r.SubsurfaceScattering 0
r.LightCulling.Quality 0
r.MotionBlurQuality 0
```

This lowers the load but changes the look. The profile leaves these values
alone on purpose, so the picture looks good.

## Error table

| Symptom | Cause and fix |
| --- | --- |
| Picture stays flat | Wrong runtime. Start the headset first. Pick `SteamVR (OpenVR)` or `OpenXR` in the setup. Turn HDR off in the game. |
| SteamVR does not start | Start SteamVR by hand once. Check the path in the setup status. |
| Crash on inject | UEVR build does not match. The setup loads the 5.8 build. Then turn on `VR` -> `Extreme Compatibility Mode`. |
| Black picture, sound runs | `VR` -> `Rendering Method` to `Synchronized Sequential`. |
| Only 60 FPS | Turn off Motion Smoothing/ASW in the runtime driver. |
| Menu does not open | Focus is on the game. `Alt+Tab` to the game, then `Insert`. |
| Broken after update | Run `TLCVR-Setup.exe` again and click `Install`. |
| Game does not start | Start the game once from Steam or Epic. Check the path in the setup. |
| SmartScreen blocks | *More info* -> *Run anyway*. The EXE is not signed. |
| Antivirus deletes DLL | Add the UEVR folder to the exceptions. `%LOCALAPPDATA%\TLCVR\UEVR`. |

## Reset

`Remove` in the setup EXE deletes the profile and the shortcut, and restores the
last `config.txt.bak-*`. UEVR stays. Hard reset: delete the folder
`%APPDATA%\UnrealVRMod\VoyageSteam-Win64-Shipping` and install again.

## Logs

* Setup: `%LOCALAPPDATA%\TLCVR\install.log`
* UEVR: `%APPDATA%\UnrealVRMod\VoyageSteam-Win64-Shipping\log.txt`
