# Reality Combat 360 and Camera View, 2027-01-01

Code: commit `f81174a`. Unity 6000.3.26f1 on Windows 11. This adds to the game; nothing was replaced. The release before it is described in [FINAL_REPORT.md](FINAL_REPORT.md).

## Status

| Item | Status |
| --- | --- |
| Reality Combat 360: six missions, five drones, four field weapons, score, rewards | Implemented, automated tests passed |
| The seven earlier modes | Kept; their tests were run again and passed |
| Windows | Build verified, played with mouse and keyboard |
| Android | Build verified (file checks). **Not yet verified on a phone** |
| iPhone | **Xcode export only.** Not compiled, signed or installed |
| Real camera, tracking, touch, sound and comfort on a phone | **Not yet verified.** A computer test cannot prove it |

## What is new

The player stands still and turns. Drones arrive on every side, at least 1.6 m away, and keep at least 1.4 m.

| Mission | Goal |
| --- | --- |
| Drone Invasion | Three waves of scouts |
| 360 Defence | Four waves from every side |
| Precision Challenge | Hit 20 drone eyes in two minutes |
| Heavy Assault | Three waves with gunships |
| Survival Protocol | Eight waves, each harder |
| Boss Hunter | The Overseer: three phases, a core that opens after each attack |

| Drone | Points | Character |
| --- | --- | --- |
| Scout | 100 | Small and fast |
| Assault | 150 | Two guns, fires bursts |
| Heavy | 300 | Slow gunship with armour |
| Stealth | 250 | Hides, and becomes visible to attack |
| Overseer | 1,000 | Boss |

- **Weapons:** Pulse Rifle (rapid), Longshot (precision), Breacher (heavy), Arc Caster (energy, jumps to a second drone). All four are lent for this mode; outside it they are bought as before.
- **Extra points:** hit on the eye +50, hit on a charging eye +100, quick kill up to +100, wave cleared +200, wave without damage +300. Kills within 6 seconds of each other build a combo, up to x3.
- **Display:** lock frame, distance, drone health, radar, arrows for drones out of view, combo and points.
- **Rewards:** XP and credits as in every mode. The first completion of each mission pays 500 credits once. Four new achievements.
- **Where:** Real-World AR, Camera View, the virtual training room and the Foundry.

## The scan is honest

It shows the tracking state and the surfaces that AR has reported. SCANNING COMPLETE appears only after the arena is placed and anchored. Drones avoid scanned walls and furniture. Camera View has no floor detection: it says so, and it shows no distances.

## Automated tests

235 tests per seed: 97 for rules and 138 in the real scenes. The seed changes where enemies appear and what they do.

| Seed | Passed | Failed | Skipped | Report |
| --- | --- | --- | --- | --- |
| 0 | 235 | 0 | 0 | [Seed 0](TestReports/Seed_0.md) |
| 1 | 235 | 0 | 0 | [Seed 1](TestReports/Seed_1.md) |
| 2 | 235 | 0 | 0 | [Seed 2](TestReports/Seed_2.md) |

The new tests play every mission to the end in both battlefields with an accurate player, and again with a slow, shaky one (the three harder missions on Recruit). Waiting without shooting always loses. Others check the scan, lost tracking, pause, lock, weapons, scoring, one-time rewards and old save files. A stand-in AR device written in C# takes the place of the phone.

**Failures on the way, all fixed:**

| Failure | Cause | Fix |
| --- | --- | --- |
| No mission started | The new missions were missing from the fight scenes | Added |
| Every mission was lost | The virtual room turned the simulated player's view back every frame | The simulated player keeps its own view |
| Survival Protocol was still lost | **Balance:** attacks were too strong for a player who cannot step aside | Weaker attacks, longer pauses, more healing between waves |
| A hit on the charging eye did not count | The test aimed at the position from one moment earlier | The test reads the current position |
| The reward test expected too little | The test counted rewards twice | The test states the exact amount |
| "ArcCaster never hit" on seed 1 | The test played 30 seconds within one picture frame, so the drone stayed frozen halfway through its appearing animation, 0.3 m from where it was aimed at | The test lets frames pass. Measured before and after |
| "It is saved" on seed 0 | Two test copies ran side by side and shared one save folder | Each copy has its own folder |
| **Found by playing the first build (`89e3874`):** the boss could not beat a player who stood still, even on Elite. 2 minutes, no health lost | **Balance:** the shield recharged between two attacks | Longer wait before it recharges, stronger boss. New test: waiting loses on all three levels (Elite 58 s, Veteran 78 s, Recruit 129 s) |
| Seen in pictures: damage tint hid the room, a menu heading was covered, a scan message could cover the wave title | **Game faults** | Corrected |

## Builds

All three come from commit `f81174a`.

- **Android:** `Builds/Android/ARCombatArena.apk`, 78,950,071 bytes. Version 0.1.0, Android 7.1 (API 25) or newer, target API 36, 64-bit and 32-bit ARM, ARCore library, camera permission. Same signer as before, so it installs over the old app. SHA-256 `963021847dc3d1f9a3dabc9bc4d7cd1a2804f99547c6b1c83b4b482462468246`. Unity counts 4 errors from sample images inside the ARCore package; they do not affect the game.
- **Windows:** `Builds/Windows/ARCombatArena.exe` with its folder, 177 MB, 0 errors.
- **iPhone:** `Builds/iOS`, an Xcode project, 0 errors. ARKit library and camera text are included, and no signing team or key. It needs Xcode and signing before it can be installed.

Older builds are kept in `Builds/CameraView_cdd99fd`, `Builds/Previous_5fd6324`, `Builds/Reality360_89e3874` (APK with the weak boss), `Builds/iOS_5fd` and `Builds/iOS_89e`. `Builds/DemoSafe` has its original checksum.

## Played in the Windows build

First build, `89e3874`, in the Foundry with mouse and keyboard, paused between bursts to aim:

| Mission | What happened |
| --- | --- |
| Drone Invasion, Recruit | 2 drones destroyed, 7 of 31 shots hit, combo x1.25, score 264. Ended early: 0 XP, 0 credits |
| Boss Hunter, Elite | The Overseer arrived behind the player, as the radar showed. 14 of 14 shots hit, its core opened after attacks. Ended early, as it did no lasting damage; see the fault above |

The player's level and credits loaded correctly. The log had no errors. The save file was put back afterwards.

Final build, `f81174a`, Foundry:

| Mission | What happened |
| --- | --- |
| Boss Hunter, Elite | Stood still; all 14 shots missed. Defeat after 1:00, 0 XP, 0 credits |

Level and credits loaded correctly, the log had no errors, and the save file was put back. Only this mission was played by hand in the final build. No mission was won by hand; the wins come from the automated tests.

## Pictures

| | |
| --- | --- |
| ![](Evidence/Reality/Modes.jpg) Mode list | ![](Evidence/Reality/Missions.jpg) Missions |
| ![](Evidence/Reality/Foundry_Fight.jpg) Foundry | ![](Evidence/Reality/Room_Fight.jpg) Training room |
| ![](Evidence/Reality/Boss.jpg) The Overseer, core open | ![](Evidence/Reality/Results.jpg) Results |
| ![](Evidence/Reality/Scan.jpg) Scan complete (stand-in AR device, so there is no camera picture) | ![](Evidence/Reality/Drones.jpg) The five drones |

The pictures come from automated tests in Unity. They are not phone pictures. The tests run faster than real time, so titles stay longer than in the game.

## Save data

The player's save file was not changed; its checksum equals the one taken before the work (`3db8e14c...`). Tests used a separate save folder. A test also opens a save from before this mode: everything in it is kept and the new counters start at zero.

## Known issues

- Nothing in this version has been confirmed on a phone: AR, Camera View and Reality Combat 360 included. Use [DEVICE_TEST_CHECKLIST.md](DEVICE_TEST_CHECKLIST.md).
- A wall that was never scanned, such as one behind the player, is unknown to the game. A drone can appear to be behind or inside it.
- Camera View works without AR, so drones can drift while the phone turns.
- "Any Android phone" means Android 7.1 or newer with OpenGL ES 3 and a camera. Real-World AR also needs ARCore.
- Difficulty has not been tried with real players, and nobody has judged the new sounds by ear.
- Frame rate, heat and battery use have not been measured on a phone.
- The APK is debug-signed: fine for installing directly, not for Google Play.
