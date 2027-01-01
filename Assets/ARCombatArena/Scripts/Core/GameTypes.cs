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
        FreeForAll = 6,
        RealityCombat = 7
    }

    /// <summary>Each value's name is the scene's file name.</summary>
    public enum SceneId { Boot, MainMenu, ModeSelect, ARCombat, Foundry, Results }

    public enum Difficulty { Recruit = 0, Veteran = 1, Elite = 2 }

    /// <summary>What each difficulty changes. Veteran is how every fight was tuned.</summary>
    public static class DifficultyRules
    {
        private static readonly float[] HealthShare = { 0.8f, 1f, 1.35f }, DamageShare = { 0.6f, 1f, 1.45f }, Reward = { 0.75f, 1f, 1.5f };
        public static float Health(Difficulty difficulty) => HealthShare[(int)difficulty];
        public static float Damage(Difficulty difficulty) => DamageShare[(int)difficulty];
        public static float Score(Difficulty difficulty) => Reward[(int)difficulty];
    }

    public enum SessionOutcome { InProgress, Completed, Defeated, Abandoned }
}
