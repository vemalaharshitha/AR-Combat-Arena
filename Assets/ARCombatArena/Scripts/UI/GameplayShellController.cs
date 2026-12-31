using ARCombatArena.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARCombatArena.UI
{
    /// <summary>Phase 1 shell for both gameplay scenes: proves the navigation path. It contains no gameplay.</summary>
    public sealed class GameplayShellController : MonoBehaviour
    {
        [SerializeField] private TMP_Text modeLabel;
        [SerializeField] private Button endButton;

        public Button EndButton => endButton;

        private void Start()
        {
            var root = GameRoot.Instance;
            if (root == null) return;
            modeLabel.text = root.Session != null ? root.Session.Mode.DisplayName.ToUpperInvariant() : "NO ACTIVE SESSION";
            // Nothing can be won yet, so leaving is recorded as abandoned rather than as a victory.
            endButton.onClick.AddListener(() => root.EndSession(SessionOutcome.Abandoned));
        }
    }
}
