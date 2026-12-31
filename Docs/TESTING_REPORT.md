# Testing report: Phase 2, AR survival

Date: 2026-12-31. Code: commit `3668452`. Unity 6000.3.26f1 on Windows 11.

**What this proves:** the game logic, scenes, models, animations and builds work on the development computer.
**What it does not prove:** that camera, tracking, touch, sound, vibration and speed are good on a real phone. Results from a real Android phone, reported by the user, are in [DEVICE_TEST_CHECKLIST.md](DEVICE_TEST_CHECKLIST.md). No iPhone has been used yet.

## Results

| Check | Result |
| --- | --- |
| EditMode tests (rules) | 55 of 55 passed |
| PlayMode tests (real scenes) | 23 of 23 passed |
| Windows build | Succeeded, 0 errors, 0 warnings, 101 MB. Started with graphics; ran for 20 s with a clean log |
| Android APK | Succeeded: `Builds/Android/ARCombatArena.apk`, 36 MB, ARM64, debug-signed, ARCore library, camera and vibration permission included. Unity counts 4 errors, all from sample images inside the ARCore package; any other error fails the build |
| iOS Xcode export | Succeeded: `Builds/iOS`, 0 errors, 2 warnings. ARKit library and framework linked, both own plug-ins included, camera text present, landscape only, signing team empty. Compiled with Xcode 26.6 on a cloud Mac, unsigned |

## Whole matches, played by a simulated player

The player stands still, aims perfectly and never dodges, so real matches will take longer.

| Match | Result |
| --- | --- |
| Professor Demo | Won in 26 s of game time, 8 robots, score 4,350, never more than 3 at once |
| Full Survival | Won in 250 s of game time, 110 robots, never more than 5 at once |
| Player who does nothing | Lost after 22 s, GAME OVER |
| Demo on a stand-in AR phone | Played up to wave 3 around a table and a wall. No robot appeared in furniture or crossed the wall. Losing tracking stopped the fight, and it continued afterwards |

## Milestones

| Milestone | Tested automatically (simulated) | Only on a phone |
| --- | --- | --- |
| 1 Live AR | Session states, refused permission, both surface kinds, unsupported device | Camera picture, permission prompt |
| 2 Placement | Valid and refused spots, anchor, moving, failed anchor, tracking loss and rescan | Drift, detection quality |
| 3 Robots | All 23 animations seen in play; spawn distances, obstacles, arena edge | Size and grounding in a real room |
| 4 Combat | Aim, hits, cover, bolts, ammunition, reload, shield, all 12 sounds triggered | Touch, sound quality, vibration |
| 5 Survival | Both variants from start to results, boss, defeat, score | Difficulty for real players |
| 6 Polish | HUD at 2796x1290, pause, tracking message | Safe areas, frame rate, heat |

## Pictures (rendered by Unity, then inspected)

| | |
| --- | --- |
| ![Robots](Evidence/Robots_Lineup.jpg) Chaser, Shooter, Warden | ![Fight](Evidence/Room_Fight.jpg) Final wave in the simulated room |
| ![Claw](Evidence/Room_WardenClaw.jpg) The Warden's claw attack (test with extra health) | ![Victory](Evidence/Results_Victory.jpg) Results |
| ![Briefing](Evidence/Ar_Briefing.jpg) Choice of fight after placement | ![AR](Evidence/Ar_Fight.jpg) AR scene |

The AR pictures have a black background because the stand-in phone has no camera. The fights in the pictures run faster than real time, so wave titles stay on screen longer than in the game.

Animation sheets: [Chaser](Evidence/Chaser_Animations.jpg), [Shooter](Evidence/Shooter_Animations.jpg), [Warden](Evidence/Boss_Animations.jpg).

## Repeat the tests

```powershell
powershell -ExecutionPolicy Bypass -File Tools\unity.ps1 -Step PlayMode
```
