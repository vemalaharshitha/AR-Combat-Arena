# AR Combat Arena

Enter Reality. Experience the Battle.

![Home page of AR Combat Arena: the PLAY button, the armoured operator and the menu](Docs/Evidence/Reality/Home.jpg)

**[Download the Android APK](../../raw/main/Download/ARCombatArena.apk)** (79 MB, Android 7.1 or newer). Copy it to the phone, open it and allow the installation. Real-World AR needs a phone with ARCore; on other phones use Camera View. This version has not been tested on a phone yet.

A mobile game with three experiences: **Real-World AR**, **Camera View** (the live camera without AR tracking) and **Foundry** (fully virtual 3D).
Unity 6.3 LTS (`6000.3.26f1`), C#, URP, AR Foundation with ARCore and ARKit, landscape.

| Platform | Role | Output |
| --- | --- | --- |
| Android 7.1+ (ARMv7 and ARM64; Real-World AR needs ARCore) | First demonstration target | APK, installed directly |
| iOS (iPhone 14 Pro Max, ARKit) | Second target, supported throughout | Xcode project |
| Windows | Development and testing | Executable |

Gameplay code is shared. Only camera permission and vibration differ by platform, in `CameraPermission.cs` and `Haptics.cs`; each platform's settings are in `ProjectConfigurator.cs`.

Current state and test results: [Docs/REALITY_COMBAT_360.md](Docs/REALITY_COMBAT_360.md). History: [Docs/DEVELOPMENT_LOG.md](Docs/DEVELOPMENT_LOG.md).
Getting it onto an iPhone: [Docs/IOS_DEPLOYMENT.md](Docs/IOS_DEPLOYMENT.md).
Testing on a phone: [Docs/DEVICE_TEST_CHECKLIST.md](Docs/DEVICE_TEST_CHECKLIST.md).
Showing it to someone: [Docs/DEMO_SCRIPT.md](Docs/DEMO_SCRIPT.md).

**Playable now**, in Real-World AR, in Camera View and in the virtual Foundry:

| Mode | Fights |
| --- | --- |
| Solo Survival | Full Survival (10 waves), Rapid Assault (3 waves) |
| Solo Missions | Hold the Line (90 s), Data Recovery (5 cores), Sabotage (3 reactors) |
| Boss Battles | The Warden, Warden Prime: three phases, armour and a core that opens after each attack |
| Practice Arena | Basic Training, Free Practice, 60-Second Drill |
| 1v1 Duel | First to Five, Champion |
| Team Battle | Elimination, Hold the Zone: three against three |
| Free-for-All | Four operators, first to seven |
| Reality Combat 360 | Drone Invasion, 360 Defence, Precision Challenge, Heavy Assault, Survival Protocol, Boss Hunter. Drones fly around the player, who stands still and turns |

Every mode has three difficulty levels. The duel, team and free-for-all opponents are AI operators. **There is no online play.**

Fights earn XP and credits. The menu has a shop (weapons and armour finishes), a loadout, sixteen achievements, a profile and settings for graphics, sound and controls.

## Open and play

1. In Unity Hub choose **Add > Add project from disk** and select this folder.
2. Open `Assets/ARCombatArena/Scenes/Boot.unity`, set the Game view to 2796x1290 and press Play.

On a computer, or a phone without AR, the fight takes place in a virtual training room.

| | Phone with AR | Computer | Phone without AR |
| --- | --- | --- | --- |
| Aim | Point the phone | Mouse | Camera View: turn the phone. Otherwise drag a finger |
| Move | Walk (touch stick in the Foundry; not needed in Reality Combat 360) | W A S D | Touch stick |
| Shoot | Hold FIRE | Hold left mouse button | Hold FIRE |
| Reload | RELOAD | R | RELOAD |
| Switch weapon | Tap the weapon plate | Q, 1, 2 or the wheel | Tap the weapon plate |
| Pause | PAUSE | Esc | PAUSE |

## Command line (close the project in Unity first)

```powershell
powershell -ExecutionPolicy Bypass -File Tools\unity.ps1 -Step EditMode
```

Steps: `Foundation`, `EditMode`, `PlayMode`, `Windows`, `iOS`, `Android`.
Builds go to `Builds/`. `Android` makes a debug-signed APK for installing directly on a phone, not for the Play Store.
`Foundation` regenerates the six scenes and overwrites manual edits to them.

## Architecture

| Assembly | Responsibility |
| --- | --- |
| `ARCombatArena.Core` | GameRoot (composition root), GameManager and GameStateMachine, SceneFlow, SoundStage (music, ambience, interface sounds), GraphicsOptions, GameSession, PlayerProfile, arsenal, progression, achievements, SaveService, game mode data |
| `ARCombatArena.UI` | Screens and interface components; depends on Core |
| `ARCombatArena.AR` | AR session, permission, surfaces, placement and anchor, tracking loss, simulated room |
| `ARCombatArena.Combat` | Fight rules for every mode, matches against AI operators, waves, robots, weapon, player, effects, sound, haptics and combat HUD. Knows nothing about AR; it sees the room through `ICombatSpace` |
| `ARCombatArena.Editor` | Project configuration, scene generation, builds |
| `ARCombatArena.Tests.*` | EditMode and PlayMode tests |

- `GameRoot` is created before the first scene, so any scene can be played directly.
- Screens ask `GameManager` to navigate, start, pause or end a session. `GameStateMachine` rejects impossible changes, such as pausing a menu.
- Only `SceneFlow` loads scenes, and it rejects a request while a transition is running.
- Game modes are ScriptableObjects in `Data/GameModes`.
- Wave count, enemy health and damage, spawn intervals, weapon and player values are in `Data/Combat/*.asset`. Edit them in the Inspector; no code change is needed.
- Robot models, animations and scenes are generated by the scripts in `Editor`.
- Each boss, mission and drill is a `SurvivalConfig` asset with a goal, so a new one needs no new scene.
- Fonts and sounds are the project's own: `Tools/make_font.py` and `Tools/make_audio.py` generate them.
