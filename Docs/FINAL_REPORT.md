# Final report, 2027-01-01

**A newer version exists: [REALITY_COMBAT_360.md](REALITY_COMBAT_360.md).** This page describes the release before it.

Code: commit `5fd6324`. Unity 6000.3.26f1 on Windows 11. All three builds come from this commit.

| Item | Status |
| --- | --- |
| 7 game modes, 15 fights, 2 battlefields | Implemented, automated tests passed |
| Windows | Build verified, played with mouse and keyboard |
| Android | Build verified (file checks). The user installed it on an Android phone and reported "It works well". **Later the same day they sent a photo of an Android device showing AR IS NOT AVAILABLE: Real-World AR did not start there.** Model not given yet |
| iPhone | **Xcode export only.** Not compiled, signed or installed; no iPhone has been used |
| Online multiplayer | Does not exist. Opponents and teammates are AI operators |

## Automated tests

169 tests per seed (79 rules, 90 in the real scenes). The seed changes where robots appear and what they do.

| Seed | Passed | Failed | Skipped | Report |
| --- | --- | --- | --- | --- |
| 0 | 169 | 0 | 0 | Seed 0, in the Git history |
| 1 | 169 | 0 | 0 | Seed 1, in the Git history |
| 2 | 169 | 0 | 0 | Seed 2, in the Git history |

The simulated player has perfect aim, and extra health in the hardest fights. The tests prove that fights can be completed, not that their difficulty is right.

## Builds

| | Windows | Android | iOS |
| --- | --- | --- | --- |
| Result | Succeeded, 0 errors, 0 warnings | Succeeded | Succeeded, 0 errors, 8 shader warnings from Unity's packages |
| Where | `Builds/Windows/ARCombatArena.exe` | `Builds/Android/ARCombatArena.apk` | `Builds/iOS` |
| Size | 174 MB | 52,022,173 bytes (about 50 MB) | 1,146 MB |
| What it is | App, ready to start | Debug-signed APK, ready to install | Xcode project, not an app or IPA |

- **Android:** ARM64, ARCore library, camera permission, Android 8.0 (API 26) or newer, target API 36, signature valid. SHA-256 `c0376f05b676e58e33bf11916f257962fd1b3e42fa8ed0ce6fa59b3b809bd264`. Unity counts 4 errors here, all from sample images inside the ARCore package.
- **iOS:** ARKit, iOS 16 or newer, no signing team. An earlier version (`demo-v1`) compiled in Xcode; this one has not been tried.

## Real play in the final Windows build

Played with mouse and keyboard. The game was paused between bursts of fire to aim.

| Result | Score | Robots | Shots, hits | Time | XP | Credits |
| --- | --- | --- | --- | --- | --- | --- |
| Victory: Rapid Assault, Foundry, Recruit | 3,261 | 8 | 80, 45 (56 %) | 00:38 | +326 | +1,526 |
| Defeat: Rapid Assault, training room, Elite | 150 | 1 | 8, 6 (75 %) | 00:35 | +15 | +15 |
| Defeat without a hit, same fight | 0 | 0 | 8, 0 (0 %) | 00:21 | 0 | 0 |
| Sabotage, ended early | 0 | 0 | 0 % | 00:06 | 0 | 0 |
| Free Practice | 0 | 0 | 11, 0 | 00:02 | 0 | 0 |

XP is the score divided by ten. Credits are the same amount plus achievement rewards: the victory paid 326 + 200 + 400 + 600. The save file matched these totals: 96 shots, 51 hits, 9 robots. Missions ended early and practice are not counted. The player log had no errors.

Warden Prime, First to Five, the first Team Battle match and Free-for-All were started, looked at and ended early. They were played to the end only by the automated player.

| | |
| --- | --- |
| ![](Evidence/Final/1_Main_Menu.jpg) Main menu | ![](Evidence/Final/2_Mission_Select.jpg) Mission select |
| ![](Evidence/Final/3_Gameplay_Warden.jpg) Gameplay | ![](Evidence/Final/4_Pause.jpg) Pause |
| ![](Evidence/Final/5_Results_Victory.jpg) Results, victory | ![](Evidence/Final/6_Results_Defeat.jpg) Results, defeat |
| ![](Evidence/Final/7_Ended_Early.jpg) Ended early | ![](Evidence/Final/8_Practice_Results.jpg) Practice |
| ![](Evidence/Final/Play_Solo_Missions.jpg) Solo Missions | ![](Evidence/Final/Play_Boss_Battle.jpg) Boss Battles |
| ![](Evidence/Final/Play_1v1_Duel.jpg) 1v1 Duel | ![](Evidence/Final/Play_Team_Battle.jpg) Team Battle |
| ![](Evidence/Final/Play_Free_For_All.jpg) Free-for-All | ![](Evidence/Final/Play_Real_World_AR_Training_Room.jpg) Training room, used when a computer has no AR |

## Failed tasks: failure, fix and final result

Every test named here passes on seeds 0, 1 and 2.

| Failure | Cause | Fix |
| --- | --- | --- |
| Five scenes had an empty reference | An optional button effect was treated as required | Effect removed; the check covers all scenes and prefabs |
| "Chaser walked through the wall" | **Game bug:** a robot could appear behind a detected wall | Spawning rejects places behind a wall |
| "An objective cannot be seen from anywhere near it" | The simulated player stood still | It now walks; another test reaches and scans 30 cores on each battlefield |
| Boss "calls for help: expected more than 0, was 0", Sabotage lost | The simulated player stood still and the test depended on computer speed | Walking player, fixed clock, exact damage and reactor tests |
| Drill accuracy 49.8 %, test wanted more than 50 % | The simulated player shoots at robots behind pillars | The test now checks the exact count of shots and hits **in place of this limit** |
| "The Warden never clawed" on seeds 1 and 2 | **Game bug:** the Warden stood still | It closes in on the player |
| The boss core was never seen on seed 6 | **Game bug:** a robot got stuck behind cover | Robots walk around cover |
| Rifle kick not seen | The test looked at the wrong moment | The test reads the peak |
| Two test runs did not compile | Naming mistakes in new tests | Corrected |
| AR simulation runs failed | Windows blocked Unity's simulation file; timing | The project uses its own stand-in AR device |
| Practice showed 0 shots and 00:00; quit missions said the fight had not begun (found by playing) | **Game bug:** the report was not final when a fight ended early | The report is completed however a fight ends; tested and confirmed by playing |
| Switching weapons also played the reload sound; "Accuracy" was listed twice | **Game bugs** | Corrected |

## Save data and protected files

The player's save was backed up before play and put back afterwards; its checksum equals the original. Tests put it back too. `Builds/DemoSafe` has its original checksum.

## Known issues

- Real-World AR needs a device that supports ARCore. On the device in the user's photo it did not start; the Foundry and the training room are offered instead. AR in this version is therefore not yet confirmed on any phone.
- The phone result is a general one: the user reported that the game works well. Tracking, touch controls, speed, heat and vibration were not reported one by one or measured.
- Sounds play at the right events, but nobody has judged them by ear.
- Difficulty has not been tried with real players.
- The APK is debug-signed: fine for installing directly, not for Google Play.
- Installing on an iPhone needs Xcode and signing.
