# Physical-device test checklist

Automated tests use a stand-in AR device written in C#. They prove that the game reacts correctly to what a phone reports.
They cannot prove that a real camera, real tracking, touch, sound, vibration or frame rate is good enough. Only this list can.

First: an Android phone that supports ARCore. Second: iPhone 14 Pro Max.
Record for every run: device, OS version, commit hash, date, room, lighting.

## Before starting

- [ ] Clear floor of at least 3 x 3 m. The player walks while looking at a screen, so move cables and low furniture.
- [ ] Good light. Avoid a plain, shiny floor and large mirrors.
- [ ] Sound on. On iPhone, check the silent switch.

## 1. Camera and permission

- [ ] First launch asks for the camera with the text about enemies in your room.
- [ ] **Allow**: the live picture appears within a few seconds. It is not black, stretched or upside down.
- [ ] **Don't Allow** (delete and reinstall first): the game says CAMERA ACCESS IS OFF, and OPEN SETTINGS opens the right page.
- [ ] After allowing it in Settings and returning, AR starts.
- [ ] Both landscape directions work. The picture does not turn when the phone is flipped.
- [ ] Android without Google Play Services for AR: the install prompt appears, or the simulated room is offered.

## 2. Surfaces and placement

- [ ] The floor is found within about 10 seconds of slow movement, and a grid is drawn on it.
- [ ] Walls and a table are found.
- [ ] The reticle is cyan on the floor and orange on a wall, a slope or a spot that is too close or too far.
- [ ] A table is refused (iPhone). Many Android phones cannot tell a table from the floor; note what happens.
- [ ] PLACE ARENA puts the ring exactly at the reticle.
- [ ] Walk around it for one minute. Drift: ______ cm (goal: under 10 cm).
- [ ] MOVE ARENA works, and the old arena disappears.

## 3. Tracking loss

- [ ] Cover the camera for 3 seconds during a fight: TRACKING LOST appears and robots stop.
- [ ] Uncover it: the fight continues and the arena is in the same place. Shift: ______ cm.
- [ ] Keep it covered for 10 seconds or more: SCAN AGAIN appears and works.
- [ ] Take a phone call, or switch apps and return: the game is paused, not crashed.

## 4. Robots

- [ ] They stand on the floor, neither floating nor sunk, and have a believable size.
- [ ] None appears closer than about 1.5 m, or inside a wall, table or sofa.
- [ ] They walk around furniture that was scanned.
- [ ] iPhone: robots are hidden behind real furniture (depth sensor).
- [ ] Appear, move, warning, attack, hit and destruction animations all look right.
- [ ] The glow and warning sound give enough time to react.

## 5. Shooting and controls

- [ ] Holding FIRE shoots continuously, and moving the finger slightly does not stop it.
- [ ] Shots go where the crosshair points, near and far.
- [ ] RELOAD is easy to reach. No control sits under the Dynamic Island or the home bar.
- [ ] Bolts can be dodged by stepping aside.
- [ ] Vibration for shots, hits and damage is noticeable but not annoying.
- [ ] Robot sounds come from the right direction with headphones.

## 6. Whole matches

- [ ] Rapid Assault: played from placement to VICTORY. Time: ______
- [ ] Rapid Assault: lost on purpose. GAME OVER shows the right score and wave.
- [ ] Full Survival: played to wave 10 and the boss. Time: ______
- [ ] Never more than five robots at once.
- [ ] Hearing, comfort and fatigue: is ten waves too long?

## 7. Modes added on 2027-01-01

- [ ] Boss Battles: the green core opens after an attack and is easy to see; hitting it takes much more health.
- [ ] Data Recovery: walking to a core recovers it, and scanning works from a distance.
- [ ] Sabotage: reactors stand on the floor and can be walked around.
- [ ] Practice Arena: robots never attack, and ending from the pause menu shows the accuracy.
- [ ] Foundry: the left stick walks, dragging on the right looks around, and dragging from FIRE aims while shooting.
- [ ] Foundry: smooth on this phone, without the camera being used.

- [ ] Menu: every tab opens and closes, and no text is cut off or hidden by a camera cutout.
- [ ] Settings: each graphics quality changes the picture; music, effects and ambience change separately.
- [ ] Shop and loadout: buy a weapon, equip it, and switch to it in a fight by tapping the weapon plate.
- [ ] Duel, Team Battle and Free-for-All: each played once. Opponents take cover and come back after being defeated.
- [ ] Sound by ear: music, city and Foundry ambience, and the four weapons.

## 8. Camera View (phones without AR)

- [ ] When AR is not available, CAMERA VIEW is offered and shows the live rear camera, upright and not stretched.
- [ ] Turning the phone turns the view; robots stay roughly in place while turning.
- [ ] Refusing the camera permission shows a way back instead of a black screen.

## 9. Reality Combat 360

Stand still in a clear space of at least 2 x 2 m and turn on the spot.

- [ ] The scan shows real tracking and surface counts. SCANNING COMPLETE appears only after the floor is found.
- [ ] Drones appear on every side, never closer than about 1.5 m, and stay in place in the room while you turn.
- [ ] No drone appears inside a wall or furniture that was scanned. (Unscanned walls cannot be known.)
- [ ] The radar and the edge arrows point to the right side.
- [ ] All four weapon buttons work, and each weapon feels different.
- [ ] Precision, critical and combo points appear when they should, and the score is readable.
- [ ] Each of the six missions played once. Too easy / right / too hard: ______
- [ ] Boss Hunter: the core can be seen and hit when it opens.
- [ ] Turning for several minutes is comfortable. Dizziness or tired arms: ______
- [ ] New sounds by ear: lock, critical, combo, scan, arc weapon, boss phase.

## 10. Performance

- [ ] Frame rate during wave 10 (Xcode or Android Studio profiler): ______ fps (goal: 60 on iPhone, 30 or more on Android).
- [ ] Phone temperature after 15 minutes: normal / warm / hot. Any dimming or slowdown?
- [ ] Battery used in 15 minutes: ______ %

## Result

| Device | OS | Build | Passed | Failed items |
|---|---|---|---|---|
| Android phone, model not given yet | not given yet | APK `bb2554bd` | Round 1, 7 of 7; round 2, 8 of 8 | None reported |
| Android phone, model not given | not given | APK `c0376f05` (final) | Round 3: "It works well" | None reported |

### Round 1, Android, 2026-12-31
Reported by the user after playing on the phone. No measurements, screenshots or logs were collected.
1. The floor is found and a grid appears.
2. The marker is cyan on the floor and orange on a wall.
3. The arena stays in place while walking around it (goal: within about 10 cm).
4. Robots stand on the floor and keep their distance.
5. Shots go where the crosshair points.
6. After covering the camera, tracking recovers and the fight continues.
7. Rapid Assault was played to the end and showed a score.

### Round 2, Android, 2026-12-31
Reported by the user as passed, without further details.
1. Switching to another app and back pauses the game.
2. SCAN AGAIN appears and works after a long tracking loss.
3. Standing still leads to GAME OVER with score and wave.
4. Rapid Assault runs three times in a row.
5. MOVE ARENA works.
6. Aiming at a table: no details given.
7. Robots avoid scanned furniture.
8. Full Survival: result, heat and any slowdown not given.

### Round 3, Android, 2027-01-01
The final version. The user reported "It works well". Which modes were played, the phone model, speed and heat were not given.

Later the same day the user sent a photo of an Android device showing AR IS NOT AVAILABLE after choosing Real-World AR. Model not given; it is not known whether it is the device used in rounds 1 and 2.

The boxes above stay open where an item asks for a measurement or was not part of this round. Nothing has been tested on the iPhone.
