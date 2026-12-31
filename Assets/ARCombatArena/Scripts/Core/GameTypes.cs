namespace ARCombatArena.Core
{
    /// <summary>The two independent gameplay experiences.</summary>
    public enum CombatExperience { RealWorldAR = 0, Foundry = 1 }

    // Values are persisted in save files: append, never renumber.
    public enum GameModeId
    {
        SoloSurvival = 0,
        SoloMissions = 1,
        BossBattles = 2,
        PracticeArena = 3,
        Duel1v1 = 4,
        TeamBattle = 5,
        FreeForAll = 6
    }

    /// <summary>Each value's name is the scene's file name.</summary>
    public enum SceneId { Boot, MainMenu, ModeSelect, ARCombat, Foundry, Results }

    public enum SessionOutcome { InProgress, Completed, Defeated, Abandoned }
}
