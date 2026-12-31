using ARCombatArena.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARCombatArena.UI
{
    /// <summary>Title screen with the player's offline profile.</summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private Button playButton;
        [SerializeField] private TMP_InputField nameInput;
        [SerializeField] private TMP_Text xpValue;
        [SerializeField] private TMP_Text sessionsValue;
        [SerializeField] private TMP_Text timeValue;

        private GameRoot root;

        public Button PlayButton => playButton;

        private void Start()
        {
            root = GameRoot.Instance;
            if (root == null) { enabled = false; return; }
            var profile = root.Save.Data.profile;
            nameInput.characterLimit = PlayerProfile.MaxNameLength;
            nameInput.SetTextWithoutNotify(profile.displayName);
            xpValue.text = profile.totalXp.ToString("N0");
            sessionsValue.text = profile.sessionsPlayed.ToString("N0");
            timeValue.text = ResultsController.FormatTime(profile.secondsPlayed);
            nameInput.onEndEdit.AddListener(Rename);
            playButton.onClick.AddListener(() => root.Game.OpenModeSelect());
        }

        public void Rename(string value)
        {
            root.Save.Data.profile.Rename(value);
            nameInput.SetTextWithoutNotify(root.Save.Data.profile.displayName);
            root.Save.Save();
        }
    }
}
