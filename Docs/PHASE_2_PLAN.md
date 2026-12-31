# Phase 2 plan: AR foundation

Status: approved by the project owner on 2026-12-31. Nothing here is implemented yet.

## Goal
In the ARCombat scene the player sees the live camera, scans the room, places the arena on a real surface, and can recover if tracking is lost. Weapons and enemies follow in Phases 3 and 4.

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
Session and camera, then surfaces, reticle, anchoring, tracking recovery, HUD. Tests run after each step.

## Starts after
1. The Android/ARCore work is integrated and the final regression passes.
2. The project owner approves this plan (done).
