using ARCombatArena.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARCombatArena.UI
{
    public sealed class ModeSelectController : MonoBehaviour
    {
        [SerializeField] private SelectableCard arCard;
        [SerializeField] private SelectableCard foundryCard;
        [Tooltip("One card per mode, in catalog order.")]
        [SerializeField] private SelectableCard[] modeCards;
        [SerializeField] private TMP_Text modeTitle;
        [SerializeField] private TMP_Text modeDescription;
        [SerializeField] private Button deployButton;
        [SerializeField] private Button backButton;

        private GameRoot root;

        public CombatExperience Experience { get; private set; }
        public GameModeId Mode { get; private set; }

        private void Start()
        {
            root = GameRoot.Instance;
            if (root == null) { enabled = false; return; }

            var save = root.Save.Data;

            arCard.Bind("REAL-WORLD AR", "Fight inside your own room", true, () => Select(CombatExperience.RealWorldAR));
            foundryCard.Bind("FOUNDRY", "Fully virtual 3D combat", true, () => Select(CombatExperience.Foundry));

            var modes = root.Modes.Modes;
            for (int i = 0; i < modeCards.Length; i++)
            {
                var mode = modes[i];
                string caption = !mode.IsSelectable ? "COMING LATER" : mode.IsMultiplayer ? "MULTIPLAYER" : "SOLO";
                modeCards[i].Bind(mode.DisplayName.ToUpperInvariant(), caption, mode.IsSelectable, () => Select(mode.Id));
            }

            deployButton.onClick.AddListener(Deploy);
            backButton.onClick.AddListener(() => root.Game.OpenMainMenu());
            Select(save.lastExperience);
            var last = root.Modes.Find(save.lastMode);
            Select(last != null && last.IsSelectable ? last.Id : GameModeId.SoloSurvival);
        }

        public void Select(CombatExperience experience)
        {
            Experience = experience;
            arCard.SetSelected(experience == CombatExperience.RealWorldAR);
            foundryCard.SetSelected(experience == CombatExperience.Foundry);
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

        public void Deploy() => root.Game.StartSession(Mode, Experience);
    }
}
