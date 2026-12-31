# Phase 2 plan: AR foundation and AR combat

Status: approved by the project owner on 2026-12-31. Implemented on 2026-12-31; see [DEVELOPMENT_LOG.md](DEVELOPMENT_LOG.md) for results. Physical phones have not been tested yet.

Changes made while building it:
- Two variants instead of one: Professor Demo (3 waves) and Full Survival (10 waves). A boss was added to the final wave at the owner's request.
- A simulated room replaces AR on computers and phones without it.
- XR Simulation is blocked by Windows Application Control on the development computer. A stand-in AR device written in C# is used in tests instead.
- Obstacles come from detected surfaces only. The LiDAR scene mesh is not used yet; depth is used to hide robots behind real objects.

## Goal
In the ARCombat scene the player sees the live camera, scans the room, places the arena on a real surface, and can recover if tracking is lost. The player then fights waves of robots in that room: Phase 2 ends with a playable Solo Survival mode in Real-World AR.

Scope extended by the project owner on 2026-12-31. It brings forward the AR parts of Phases 3 to 5; Foundry, missions and bosses keep their own phases.

## Player flow
1. The camera permission prompt appears. If it was refused, explain how to enable it and offer the main menu.
2. "Move your phone slowly to scan the floor" until a usable surface is found.
3. A reticle follows the surface at the screen centre: orange when the spot is unsuitable, cyan when it is valid.
4. Tap **Place arena**. The arena is anchored and the surface visuals fade out.
5. **Move arena** returns to step 3. **End session** works as it does now.

## Components (new `ARCombatArena.AR` assembly)
| Component | Responsibility |
| --- | --- |
| `ArSessionController` | Availability, permission, session start, stop and reset; one state for the UI |
| `ArSurfaceScanner` | Horizontal plane detection, usable-area check, plane visuals |
| `PlacementReticle` | Centre-screen raycast, distance, slope and area checks |
| `ArenaAnchor` | Creates, moves and removes the anchored arena |
| `TrackingMonitor` | Detects lost tracking, pauses the session, guides recovery |
| `ArHud` | Prompts and buttons; replaces the ARCombat navigation shell |

The state logic stays in plain C# so it can be tested without a camera.

## Starting values, to be tuned on a real phone
- Placement distance 0.5 m to 5 m; surface within 10 degrees of level; at least 1 m x 1 m of detected surface.
- Tracking lost for 1 second pauses the session; after 10 seconds offer to rescan.

## AR combat
| Feature | Behaviour | Done when |
| --- | --- | --- |
| Aiming and shooting | A crosshair at the screen centre; hold the fire button to shoot along the phone's direction | A robot in the crosshair loses health; one behind a detected wall or furniture does not |
| Weapon | Magazine, reserve, fire rate, reload | The HUD always matches the weapon state |
| Robots | Animated 3D models, at least two types: a melee chaser and a ranged shooter that strafes | Each type moves, attacks, reacts to hits and is destroyed |
| Spawning | On the arena floor, at least 1.5 m from the player and 0.8 m apart, clear of detected walls and furniture | No spawn breaks these rules; if there is no safe place, the spawn waits |
| Attacks | A visible warning before every attack; robots stop short of the player | Damage reaches the shield first, then health |
| Waves | More and tougher robots each wave, with a short break between waves | A new wave starts only when the last one is cleared |
| Score and results | Points per robot and per wave | Score, wave and time appear on the results screen |
| Pausing | Lost tracking or a phone call pauses the fight | No robot moves or attacks while paused |

Robots are children of the anchored arena, so they keep their place when ARKit corrects its map. Contact shadows and light estimation help them sit in the room.

### Limits to state honestly
- ARKit only knows about surfaces it has detected. Furniture that has not been scanned cannot be avoided, so the player is asked to scan the area and to clear some space first.
- The iPhone 14 Pro Max has LiDAR, so a scene mesh can detect furniture and hide robots behind it. Phones without LiDAR use detected planes only.
- These claims stay "simulated only" until tested on the iPhone.

## Setup changes
- Add `ARBackgroundRendererFeature` to the URP renderer; without it the camera image stays black.
- Start AR only in the ARCombat scene, so Foundry and the menus never use the camera.
- Use XR Simulation in the Editor to test planes and raycasts on Windows.

## Verification
| Automated on Windows | Only on a real phone |
| --- | --- |
| State changes, permission refusal, lost and recovered tracking | Camera image and permission prompt |
| Reticle validity rules | Plane detection quality in real rooms and light |
| Place, move and remove in XR Simulation | Anchor drift while walking around |
| Entering and leaving the scene repeatedly | Frame rate, heat and battery |

## Order of work
1. AR session, camera and permission
2. Horizontal and vertical surfaces, visuals and reticle
3. Placement, anchor, move and reset, tracking recovery
4. Shooting, robots, damage, waves, score and results
5. HUD, haptics, spatial audio and performance

The project is compiled and tested, and the results logged, after each step. The arena is placed on level surfaces only; walls are used as obstacles.

## Starts after
1. The Android/ARCore work is integrated and the final regression passes.
2. The project owner approves this plan (done).
