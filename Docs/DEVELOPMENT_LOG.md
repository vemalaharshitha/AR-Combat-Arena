# Development log

Results are recorded only for checks that were actually run. "Automated" means Unity on Windows; nothing here is evidence of behaviour on an iPhone.

## Phase 1: Project foundation (2026-12-31)

### Implemented
- New Unity 6.3 LTS project (`6000.3.26f1`) with URP, Input System, TextMeshPro, AR Foundation and ARKit. No code or assets from earlier prototypes.
- Five scenes: Boot, MainMenu, ARCombat, Foundry, Results, with faded transitions.
- Seven data-driven game modes. Four solo modes can be selected on either battlefield; three multiplayer modes are locked until Phase 9.
- Versioned offline save with backup recovery. It stores the last selection, plus profile and settings fields that later phases will use.
- iOS settings: landscape only, iPhone only, ARM64, IL2CPP, Metal, iOS 16+, camera permission text, ARKit loader.
- Command-line runner for setup, tests and builds: `Tools/unity.ps1`.

### Not implemented
- ARCombat and Foundry are navigation shells. There is no AR camera, plane detection, weapon, enemy or level yet.
- No settings screen, achievements, XP earning, audio, haptics, 3D models, app icon or multiplayer.

### Defects found and fixed
| Problem | Cause | Fix |
| --- | --- | --- |
| Scene generation failed on GameRoot | Opening a new scene unloaded the mode catalog held only by a local variable | Load the catalog after the scene opens |
| Game started on Practice Arena | PlayMode tests restored the save but left its backup behind | Tests now restore both files |
| iOS export "succeeded" without ARKit's native library | In batch mode the ARKit package needs `UNITY_XR_ARKIT_LOADER_ENABLED` saved for iOS beforehand | Define saved by setup, tested, and the export now fails if `libUnityARKit.a` is missing |
| XR would not start with the app | XR manager settings created from script have automatic loading off | Turned on by setup and tested |

### Automated results
| Check | Result |
| --- | --- |
| EditMode tests | 19 of 19 passed |
| PlayMode tests | 6 of 6 passed |
| Windows build | Succeeded, 0 errors, 2 warnings, 98 MB. Launched twice; reached the main menu with a clean log |
| iOS Xcode export | Succeeded, 0 errors, 1 warning. `libUnityARKit.a` and `ARKit.framework` linked, `arkit` required, camera text present, landscape only |
| Sensitive files | None found in the repository or the export; signing team and profiles are empty |
| Screen layout | All five screens rendered at 2796x1290 with the iPhone 14 Pro Max safe area; nothing cut off |

The first iOS export from a deep scratch folder reported 1 error from the Windows path limit. The build tool now treats any error as a failure, and the final export was made from the real project folder.

### Physical-device results
None. The app has not been compiled in Xcode, installed on an iPhone or tested with a real camera.

## Phase 1 additions: mode selection, game states and Android (2026-12-31)

### Implemented
- Separate ModeSelect scene. The main menu is now a title screen with the offline player profile: editable name, XP, sessions and time played. XP stays at 0 until later phases award it.
- `GameManager` owns the session and navigation. `GameStateMachine` covers Booting, Loading, MainMenu, ModeSelect, Playing, Paused and Results, and rejects impossible changes.
- Pause menu in both gameplay scenes. Paused time is not counted, and the game pauses when the app goes to the background.
- Android setup: ARCore 6.3.5 (same version as AR Foundation and ARKit), IL2CPP, ARM64, Android 8 or later, target API 36, OpenGL ES 3, landscape. ARCore is optional, so Foundry can run on phones without it.
- `Android` step in `Tools/unity.ps1`. The build fails if `libUnityARCore.so` is missing from the APK. iOS settings and checks are unchanged.

### Defects found and fixed
| Problem | Fix |
| --- | --- |
| The scene title showed through the pause menu text | Solid panel behind the pause menu |
| Gradle: "Unable to establish loopback connection" | Java cannot open its local socket under AppData when run inside the Claude desktop app; `Tools/unity.ps1` uses a TEMP folder in `Logs/` for Android |

### Known issues
- The APK has not been installed or run on an Android phone.
- The APK manifest still lists the ARCore depth feature although the setting is optional. This does not affect direct installation; check it before any Play Store release.
- A build that is interrupted leaves `Assets/Resources/PerformanceTestRun*`, `Assets/XR/Temp` and `preloadedAssets` changes behind. Do not commit them.

### Automated results
| Check | Result |
| --- | --- |
| EditMode tests | 35 of 35 passed |
| PlayMode tests | 8 of 8 passed |
| Screen layout | Main menu, mode select, AR, pause and results rendered at 2796x1290 with the iPhone 14 Pro Max safe area; nothing cut off |
| Android APK | Succeeded: `Builds/Android/ARCombatArena.apk`, 36 MB, ARM64, debug-signed, `libUnityARCore.so` included. Unity counts 4 errors, all from bad sample images in the ARCore package's own tests; any other error fails the build |
| Windows build | Succeeded, 0 errors, 2 warnings, 98 MB. Launched without a display for 12 seconds; no errors in its log |
| iOS export | Not repeated since these additions |

## Phase 2, milestones 1 and 2: live AR and arena placement (2026-12-31)

### Implemented
- AR session for ARKit and ARCore with the camera picture as the background, camera permission (own iOS plug-in, because Unity's check is compiled out and always says "denied"), horizontal and vertical surfaces, and scanning status.
- Placement: reticle on the surface at the screen centre. It accepts level floor 1 to 4 m away and refuses walls, tables and slopes, with the reason shown.
- The arena is held by an AR anchor, and can be moved or placed again. If anchoring fails, the player can retry.
- Tracking loss: short interruptions are ignored, longer ones are explained by cause, and after a while a new scan is offered.
- The screen stays on during AR.

### Automated results (simulated, not a physical phone)
| Check | Result |
| --- | --- |
| EditMode tests | 41 of 41 passed |
| PlayMode tests | 14 of 14 passed |

The PlayMode tests use a stand-in AR device written in C# (`FakeArDevice`). It feeds a floor, a table, a wall, anchors and tracking loss through the real AR Foundation components. It has no camera picture.

### Defects found and fixed
| Problem | Fix |
| --- | --- |
| Windows Application Control blocks the native library of Unity's XR Simulation | Left blocked. Tests use the C# stand-in instead, which can also lose tracking on demand |

### Physical-device results
None yet. See [DEVICE_TEST_CHECKLIST.md](DEVICE_TEST_CHECKLIST.md).
