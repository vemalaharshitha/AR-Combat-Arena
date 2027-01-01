using System;
using UnityEngine;

namespace ARCombatArena.Core
{
    /// <summary>
    /// Owns the game state and the current session. Screens ask it to navigate; they never load scenes themselves.
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        private readonly GameStateMachine states = new GameStateMachine();
        private GameModeCatalog modes;
        private SceneFlow scenes;
        private SaveService save;

        public GameState State => states.Current;
        public GameSession Session { get; private set; }

        public event Action<GameState, GameState> StateChanged
        {
            add => states.Changed += value;
            remove => states.Changed -= value;
        }

        internal void Initialise(GameModeCatalog catalog, SceneFlow flow, SaveService saveService)
        {
            modes = catalog;
            scenes = flow;
            save = saveService;
            scenes.SceneEntered += OnSceneEntered;
        }

        private void Start()
        {
            // Pressing Play on a scene other than Boot in the Editor skips the normal route into it.
            var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (State == GameState.Booting && Enum.TryParse(active, out SceneId id) && id != SceneId.Boot) OnSceneEntered(id);
        }

        private void OnDestroy()
        {
            if (scenes != null) scenes.SceneEntered -= OnSceneEntered;
            Time.timeScale = 1f;
        }

        public bool OpenMainMenu() => Go(SceneId.MainMenu);
        public bool OpenModeSelect() => Go(SceneId.ModeSelect);

        public bool StartSession(GameModeId modeId, CombatExperience experience, Difficulty difficulty = Difficulty.Veteran)
        {
            var mode = modes.Find(modeId);
            if (mode == null || !mode.IsSelectable) return false;
            if (!Go(experience == CombatExperience.RealWorldAR ? SceneId.ARCombat : SceneId.Foundry)) return false;

            Session = new GameSession(mode, experience, Time.realtimeSinceStartupAsDouble, difficulty);
            save.Data.lastMode = modeId;
            save.Data.lastExperience = experience;
            save.Data.lastDifficulty = difficulty;
            save.Save();
            return true;
        }

        /// <summary>Continues an AR session in the virtual Foundry, in the same mode, when the camera or AR cannot be used.</summary>
        public bool ContinueInFoundry()
        {
            if (Session == null || Session.Experience != CombatExperience.RealWorldAR || Session.Outcome != SessionOutcome.InProgress) return false;
            if (State != GameState.Playing || !Go(SceneId.Foundry)) return false;
            // The saved choice stays Real-World AR, because the problem may be gone next time.
            Session = new GameSession(Session.Mode, CombatExperience.Foundry, Time.realtimeSinceStartupAsDouble, Session.Difficulty);
            return true;
        }

        public bool EndSession(SessionOutcome outcome)
        {
            if (!Go(SceneId.Results)) return false;
            if (Session != null && Session.End(outcome, Time.realtimeSinceStartupAsDouble))
            {
                save.Data.profile.RecordSession(Session.DurationSeconds);
                save.Data.profile.RecordReport(Session);
                save.Save();
            }
            return true;
        }

        public bool Pause()
        {
            if (!states.TryChange(GameState.Paused)) return false;
            Session?.Pause(Time.realtimeSinceStartupAsDouble);
            Time.timeScale = 0f;
            return true;
        }

        public bool Resume()
        {
            if (State != GameState.Paused || !states.TryChange(GameState.Playing)) return false;
            Session?.Resume(Time.realtimeSinceStartupAsDouble);
            Time.timeScale = 1f;
            return true;
        }

        private bool Go(SceneId target)
        {
            if (!scenes.TryGo(target)) return false;
            Time.timeScale = 1f;
            states.TryChange(GameState.Loading);
            return true;
        }

        private void OnSceneEntered(SceneId id)
        {
            switch (id)
            {
                case SceneId.MainMenu: states.TryChange(GameState.MainMenu); break;
                case SceneId.ModeSelect: states.TryChange(GameState.ModeSelect); break;
                case SceneId.ARCombat:
                case SceneId.Foundry: states.TryChange(GameState.Playing); break;
                case SceneId.Results: states.TryChange(GameState.Results); break;
            }
        }
    }
}
