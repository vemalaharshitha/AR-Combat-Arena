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

## Phase 2, milestones 3 to 6: robots, combat, survival and polish (2026-12-31)

### Implemented
- **Robots:** Chaser (walks up and claws), Shooter (hovers, keeps its distance, twin cannons) and the Warden, a boss about 1.9 m tall that claws up close, shoots from afar and attacks faster below half health. Models are generated by `Editor/RobotFactory.cs`; the largest has 4,968 triangles.
- **Animations:** arrive, idle, move, wind-up, strike, hit and destruction for each robot, plus the Warden's own cannon wind-up and shot (23 clips). Clip speed follows the attack timing, and a hit reaction never hides an attack warning.
- **Attack warning:** every robot pulses red, faster as the attack comes closer, with a warning sound.
- **Spawning:** on the arena floor, at least 1.5 m from the player, apart from other robots and clear of detected walls and furniture. If no spot is safe, the robot waits. Robots walk around detected obstacles.
- **Combat:** hold to fire where the phone points, ray hits blocked by detected surfaces, magazine and reserve with reload and resupply, health with a recharging shield, tracers, sparks, bursts, 12 sounds, and vibration on iOS and Android.
- **Survival:** Rapid Assault (3 waves) and Full Survival (10 waves), both with the Warden in the last wave. Never more than five robots at once. The fight is won only when every robot of the last wave is destroyed. All numbers are in `Data/Combat/*.asset`.
- **Screens:** choice of variant, combat HUD, arrows towards robots out of view, damage direction, boss health bar, VICTORY and GAME OVER with score, wave, robots destroyed and time. The best score is saved.
- **Without AR:** the same fight in a simulated room, with mouse and keyboard or a dragged finger.
- Lost tracking, pausing and leaving the app stop the fight.

### Defects found by rendering and playing
| Problem | Fix |
| --- | --- |
| Robots did not glow | A material flag made URP switch emission off; corrected and covered by a test |
| Glow turned yellow and pink | Emission was too bright for its colour |
| Destroyed robots floated above the floor | Fall animation lowered |
| Damage flash covered the screen in solid red | Strength almost halved |
| Crosshair and arrows were visible before the fight | Hidden until it starts; covered by a test |
| The results time included scanning and placing | It now shows the length of the fight; covered by a test |
| Enemy bolts looked like flat yellow discs | Thin bright core in an orange halo |

### Known limits
- Robots avoid only surfaces that ARKit or ARCore has detected. The LiDAR scene mesh is not used yet.
- Sounds were checked for level and clipping, and each one plays at its event. Nobody has judged by ear how they sound.
- Frame rate has not been measured on a phone.

### Results
Tests, matches played, builds and pictures: [TESTING_REPORT.md](TESTING_REPORT.md).

### Physical-device results
None yet. Installing on an iPhone needs a Mac or a cloud Mac with Xcode 26, and an Apple signing team; see [IOS_SIGNING_AND_CLOUD.md](IOS_SIGNING_AND_CLOUD.md).

## 2026-12-31: cloud Mac route prepared
- `.github/workflows/ios.yml` compiles the exported Xcode project on GitHub's macOS 26 machine. It produces an unsigned `.ipa`, or signs and uploads to TestFlight with secrets that only the account owner holds.
- `Tools/pack_ios.ps1` packs the export without debug data and refuses to pack signing files. Result: `Builds/ios-export.zip`, 247 MB.
- The iOS export had no 1024-pixel store icon, which TestFlight requires. An app icon was added and is covered by a test.
- Checked: EditMode 55 of 55, PlayMode 23 of 23, iOS export with 0 errors. Its 8 warnings come from Unity's own shaders. The workflow's syntax is valid and the zip is intact.
- **Not done:** the workflow has not run, so the app has not been compiled by Xcode, signed or installed.

## 2026-12-31: first cloud build succeeded
- GitHub's macOS 26 machine compiled and linked the exported project with Xcode 26.6: `ARCHIVE SUCCEEDED`, 3.5 minutes in total.
- Checked in the built app: arm64, ARKit linked, camera text present, bundle ID `com.arcombatarena.game`, 90 MB. The unsigned `.ipa` is 28 MB and GitHub keeps it for 3 days.
- The export was uploaded in parts made by `Tools/split_ios.py`; the cloud Mac confirmed their checksum.
- **Not done:** signing, installing and playing on the iPhone.

## 2026-12-31: first run on a real phone (Android)
- The user installed the APK on an Android phone and reported that the live camera, floor detection, placement, robots, shooting, tracking recovery and a whole Rapid Assault match work. Details: [DEVICE_TEST_CHECKLIST.md](DEVICE_TEST_CHECKLIST.md).
- This is the user's report. Phone model, Android version, drift and frame rate are not recorded yet.
- **Not done:** any test on the iPhone.
- Round 2 on the same Android phone was reported as passed, without details. A demo script was added: [DEMO_SCRIPT.md](DEMO_SCRIPT.md).

## 2027-01-01: every solo mode and the Foundry
- **Platform decision by the user:** Android is the first demonstration target and iOS the second; both stay supported.
- **Boss Battles:** two fights with three phases, half damage through armour, a core that opens after each attack, and reinforcements.
- **Solo Missions:** Hold the Line, Data Recovery, Sabotage. **Practice Arena:** Free Practice, 60-Second Drill; results are not ranked.
- **Foundry:** a virtual hall for every solo mode, with a touch stick on phones. It needs no camera.
- Escape (Android: back) pauses and resumes.
- Each fight is a `SurvivalConfig` asset, so all modes share one set of combat rules.
- Audit against the master brief: [PROJECT_AUDIT.md](PROJECT_AUDIT.md). Results: [TESTING_REPORT.md](TESTING_REPORT.md).
- **Not done:** playing this version on a phone.

## Final verification (2027-01-01)

- Results are now complete however a fight ends. Missions ended early earn nothing and say so; practice shows its real shots and time.
- New tests: every core can be reached and scanned, exact boss damage, the last reactor wins, the hardest fights can be won, XP and credits on victory and defeat, no broken references in prefabs.
- 169 tests passed on seeds 0, 1 and 2. Windows, Android and iOS were built from `5fd6324`, and the Windows build was played. See [FINAL_REPORT.md](FINAL_REPORT.md).

## Camera View and Reality Combat 360 (2027-01-01)

- Camera View for phones without AR, and a new mode with six missions against drones on every side.
- Playing the first build showed that the boss could not beat a player who stood still: the shield recharged between its attacks. Corrected in `f81174a`, with a test for it.
- 235 tests passed on seeds 0, 1 and 2. Windows, Android and iOS were built from `f81174a`. Not yet tested on a phone. See [REALITY_COMBAT_360.md](REALITY_COMBAT_360.md).
