using ARCombatArena.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARCombatArena.UI
{
    /// <summary>Plans a mission: mode, battlefield and difficulty.</summary>
    public sealed class ModeSelectController : MonoBehaviour
    {
        [SerializeField] private SelectableCard arCard;
        [SerializeField] private SelectableCard foundryCard;
        [Tooltip("One card per mode, in catalog order.")]
        [SerializeField] private SelectableCard[] modeCards;
        [Tooltip("In the order of Difficulty.")]
        [SerializeField] private SelectableCard[] difficultyCards;
        [SerializeField] private TMP_Text modeTitle;
        [SerializeField] private TMP_Text modeDescription;
        [SerializeField] private TMP_Text difficultyNote;
        [SerializeField] private Button deployButton;
        [SerializeField] private Button backButton;

        private GameRoot root;

        public CombatExperience Experience { get; private set; }
        public GameModeId Mode { get; private set; }
        public Difficulty Difficulty { get; private set; }
        public Button DeployButton => deployButton;
        public Button BackButton => backButton;
        public SelectableCard[] ModeCards => modeCards;
        public SelectableCard[] DifficultyCards => difficultyCards;
        public SelectableCard ArCard => arCard;
        public SelectableCard FoundryCard => foundryCard;

        private void Start()
        {
            root = GameRoot.Instance;
            if (root == null) { enabled = false; return; }
            var save = root.Save.Data;

            arCard.Bind("REAL-WORLD AR", "Your own room. The robots stand on your floor.", true, () => Select(CombatExperience.RealWorldAR));
            foundryCard.Bind("FOUNDRY", "An abandoned steelworks, fully virtual.", true, () => Select(CombatExperience.Foundry));
            var modes = root.Modes.Modes;
            for (int i = 0; i < modeCards.Length; i++)
            {
                var mode = modes[i];
                modeCards[i].Bind(mode.DisplayName.ToUpperInvariant(), mode.Tag, mode.IsSelectable, () => Select(mode.Id));
            }
            for (int i = 0; i < difficultyCards.Length; i++)
            {
                var level = (Difficulty)i;
                difficultyCards[i].Bind(level.ToString().ToUpperInvariant(), "", true, () => Select(level));
            }

            deployButton.onClick.AddListener(Deploy);
            backButton.onClick.AddListener(() => root.Game.OpenMainMenu());
            Select(save.lastExperience);
            Select(save.lastDifficulty);
            var last = root.Modes.Find(save.lastMode);
            Select(last != null && last.IsSelectable ? last.Id : GameModeId.SoloSurvival);
        }

        private void Update()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) root.Game.OpenMainMenu();
        }

        public void Select(CombatExperience experience)
        {
            Experience = experience;
            arCard.SetSelected(experience == CombatExperience.RealWorldAR);
            foundryCard.SetSelected(experience == CombatExperience.Foundry);
            arCard.Detail(arCard.Selected ? "SELECTED" : "", UiPalette.Teal);
            foundryCard.Detail(foundryCard.Selected ? "SELECTED" : "", UiPalette.Teal);
        }

        public void Select(Difficulty level)
        {
            Difficulty = level;
            for (int i = 0; i < difficultyCards.Length; i++) difficultyCards[i].SetSelected(i == (int)level);
            difficultyNote.text = $"Enemy health {DifficultyRules.Health(level):P0}, damage {DifficultyRules.Damage(level):P0}.  Score x{DifficultyRules.Score(level):0.##}";
        }

        public void Select(GameModeId id)
        {
            var mode = root.Modes.Find(id);
            if (mode == null || !mode.IsSelectable) return;
            Mode = id;
            for (int i = 0; i < modeCards.Length; i++) modeCards[i].SetSelected(root.Modes.Modes[i].Id == id);
            modeTitle.text = mode.DisplayName.ToUpperInvariant();
            modeDescription.text = mode.Description;
        }

        public void Deploy() => root.Game.StartSession(Mode, Experience, Difficulty);
    }
}
