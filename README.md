# AR Combat Arena

Enter Reality. Experience the Battle.

An iPhone game with two independent experiences: **Real-World AR** and **Foundry** (fully virtual 3D).
Unity 6.3 LTS (`6000.3.26f1`), C#, URP, AR Foundation and ARKit. Target device: iPhone 14 Pro Max, landscape.

Current state and test results: [Docs/DEVELOPMENT_LOG.md](Docs/DEVELOPMENT_LOG.md).
Getting it onto an iPhone: [Docs/IOS_DEPLOYMENT.md](Docs/IOS_DEPLOYMENT.md).

## Open and play

1. In Unity Hub choose **Add > Add project from disk** and select this folder.
2. Open `Assets/ARCombatArena/Scenes/Boot.unity`, set the Game view to 2796x1290 and press Play.

## Command line (close the project in Unity first)

```powershell
powershell -ExecutionPolicy Bypass -File Tools\unity.ps1 -Step EditMode
```

Steps: `Foundation`, `EditMode`, `PlayMode`, `Windows`, `iOS`.
`Foundation` regenerates the five scenes and overwrites manual edits to them.

## Architecture

| Assembly | Responsibility |
| --- | --- |
| `ARCombatArena.Core` | GameRoot (composition root), SceneFlow, GameSession, SaveService, game mode data |
| `ARCombatArena.UI` | Screens and interface components; depends on Core |
| `ARCombatArena.Editor` | Project configuration, scene generation, builds |
| `ARCombatArena.Tests.*` | EditMode and PlayMode tests |

- `GameRoot` is created before the first scene, so any scene can be played directly.
- Only `SceneFlow` loads scenes, and it rejects a request while a transition is running.
- Game modes are ScriptableObjects in `Data/GameModes`.
- AR, Combat, Enemies, Missions, Foundry, Progression and Multiplayer folders are reserved for their phases and are empty.
