# Demo script: AR Combat Arena

About 5 minutes. You need the Android phone, a charger, 3 x 3 m of clear floor and good light.

**Two versions exist.** `demo-v1` (in `Builds\DemoSafe`) was checked in detail on the phone; it has Solo Survival only. The new version has all eight modes, Camera View, the Foundry, a shop, a loadout and a new design. The new one was reported to work well, but Real-World AR did not start on one Android device. Use a device that supports ARCore to show AR; on other phones use Camera View, and say that it shows the camera but does not track the room. Play through the exact modes you plan to show once before the demo.

## The day before
- [ ] Play Rapid Assault once in the demo room, or one with a similar floor. A plain or shiny floor is harder to detect.
- [ ] Record the screen during one good match. This is your backup video.
- [ ] Check that `Builds\Windows\ARCombatArena.exe` starts on the laptop and that the laptop sound is on.
- [ ] Do not change the app after this test.

## Ten minutes before
- [ ] Charge the phone above 50%, turn the sound up and turn on Do Not Disturb.
- [ ] Clear the floor. Open the game once and check that the camera picture appears.
- [ ] Go back to the main menu.

## The demo

| Time | Do | Say |
| --- | --- | --- |
| 0:00 | Show the main menu | "This is AR Combat Arena, a mobile game built in Unity. It turns the room we are standing in into a battle arena." |
| 0:30 | Start Solo Survival in Real-World AR and scan the floor slowly | "The phone is finding the real floor with its camera and motion sensors. The grid shows what it has detected." |
| 1:00 | Aim at a wall, then at the floor | "Amber means the game refuses this spot. Teal means there is a flat floor and enough space." |
| 1:20 | Tap **PLACE ARENA** and walk a few steps around the ring | "The arena is anchored to the room, so it stays in place when I move." |
| 1:45 | Choose **Rapid Assault** and fight | "I aim by pointing the phone and dodge by actually moving. Chasers attack up close, Shooters fire from a distance." |
| 2:45 | The Warden appears in wave 3 | "The last wave brings the boss, the Warden. It glows and sounds a warning before it attacks." |
| 3:15 | Show the results screen | "The game shows my score, wave, robots destroyed and time." |
| 3:30 | Offer the phone to mam | "Would you like to try? Hold FIRE, and please watch your step." |

**Best moment to show:** place the arena, then walk around it. It proves that this is real AR and not a picture on top of the camera.

**With time left (new version):** start Boss Battles, The Warden, and say: "Its armour halves my damage. After each attack the green core opens, and that is when I shoot."

**Reality Combat 360 (new version, about 2 minutes):** choose Reality Combat 360, then Real-World AR, or Camera View on a phone without AR. Start **Drone Invasion**, stand still and turn. Say: "The drones are all around me. The radar and the arrows show where to turn. Hitting the eye gives extra points, and quick kills build a combo." For a boss, choose **Boss Hunter**. Play it once on the demo phone first: it has not been tested on a phone yet.

## Laptop controls

| Do | Key |
| --- | --- |
| Aim | Mouse |
| Walk | W A S D |
| Shoot | Left mouse button or Space |
| Reload | R |
| Switch weapon | Q, the number keys or the wheel (new version only) |
| Pause | Esc (new version only) |

## If something goes wrong

| Problem | Do this |
| --- | --- |
| Floor not found | Move the phone slowly from side to side. Turn on more light, or put a patterned mat or some newspaper on the floor |
| TRACKING LOST | Point back at the arena and hold still. If needed, tap SCAN AGAIN |
| The app closes or freezes | Open it again. Meanwhile say: "Let me restart it", and play the backup video if it happens twice |
| No space or bad light | Use the laptop version with the virtual training room, and say that it is not AR |
| You lose the match | Fine. Show GAME OVER, the score, and start again |

## Questions mam may ask

**How does it know where the floor is?** ARCore follows points in the camera picture and combines them with the motion sensors. From that it works out the phone's position and finds flat surfaces. Unity's AR Foundation passes them to the game.

**Which technologies did you use?** Unity 6, C#, Universal Render Pipeline and AR Foundation, with ARCore on Android and ARKit prepared for iPhone.

**How do robots avoid furniture?** The game treats detected surfaces as obstacles. Furniture that was not scanned is not avoided, so scanning matters.

**How was it tested?** 235 automated tests (78 in `demo-v1`), each run with three different random seeds, complete matches played by a simulated player, and three rounds on a real Android phone: two with a checklist and a general one, all on earlier versions. Reality Combat 360 has not been tested on a phone yet.

**Does it work on iPhone?** An earlier iPhone version compiled with Apple's Xcode. The current one is exported for Xcode, but it has not been compiled, signed, installed or tested on an iPhone yet.

**What is not finished?** Online multiplayer. Duel, Team Battle and Free-for-All are played against AI operators. In `demo-v1` only Solo Survival is playable.

**Did you use AI or other help?** Answer honestly, and follow your college's rules. For example: "Yes. I used an AI coding assistant for the implementation. I set the goals, made the decisions and tested it on the phone." Say only what is true for you, and mention it yourself if your course requires that.

## Do not claim
- That it works on iPhone.
- That you can play against other people. The opponents are AI.
- An exact frame rate. It has not been measured.
