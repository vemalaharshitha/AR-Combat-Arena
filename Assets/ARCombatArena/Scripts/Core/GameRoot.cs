using UnityEngine;

namespace ARCombatArena.Core
{
    /// <summary>
    /// Composition root. Created before the first scene loads, so every scene can also be played directly in the Editor.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class GameRoot : MonoBehaviour
    {
        public const string ResourcePath = "GameRoot";

        [SerializeField] private GameModeCatalog modes;
        [SerializeField] private SceneFlow scenes;

        public static GameRoot Instance { get; private set; }

        public GameModeCatalog Modes => modes;
        public SceneFlow Scenes => scenes;
        public SaveService Save { get; private set; }
        public GameSession Session { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create()
        {
            if (Instance != null) return;
            var prefab = Resources.Load<GameRoot>(ResourcePath);
            if (prefab == null) Debug.LogError("[GameRoot] Resources/GameRoot prefab is missing. Run AR Combat Arena > Rebuild Foundation.");
            else Instantiate(prefab).name = ResourcePath;
        }

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
            Save = new SaveService(Application.persistentDataPath);
            Save.Load();
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        // iOS may terminate a suspended app without calling OnApplicationQuit.
        private void OnApplicationPause(bool paused) { if (paused) Save?.Save(); }
        private void OnApplicationQuit() => Save?.Save();

        public bool StartSession(GameModeId modeId, CombatExperience experience)
        {
            var mode = modes.Find(modeId);
            if (mode == null || !mode.IsSelectable) return false;
            if (!scenes.TryGo(experience == CombatExperience.RealWorldAR ? SceneId.ARCombat : SceneId.Foundry)) return false;

            Session = new GameSession(mode, experience, Time.realtimeSinceStartupAsDouble);
            Save.Data.lastMode = modeId;
            Save.Data.lastExperience = experience;
            Save.Save();
            return true;
        }

        public bool EndSession(SessionOutcome outcome)
        {
            if (!scenes.TryGo(SceneId.Results)) return false;
            Session?.End(outcome, Time.realtimeSinceStartupAsDouble);
            return true;
        }
    }
}
