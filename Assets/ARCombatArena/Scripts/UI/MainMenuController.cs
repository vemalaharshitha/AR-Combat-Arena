using ARCombatArena.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARCombatArena.UI
{
    /// <summary>Main menu: play, and the player's offline profile and settings.</summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private Button playButton;
        [SerializeField] private CanvasGroup front;
        [Header("Profile")]
        [SerializeField] private Button profileButton;
        [SerializeField] private Button profileChip;
        [SerializeField] private TMP_Text chipName;
        [SerializeField] private TMP_Text chipXp;
        [SerializeField] private UiPanel profilePanel;
        [SerializeField] private Button profileClose;
        [SerializeField] private TMP_InputField nameInput;
        [SerializeField] private TMP_Text xpValue;
        [SerializeField] private TMP_Text bestValue;
        [SerializeField] private TMP_Text sessionsValue;
        [SerializeField] private TMP_Text timeValue;
        [Header("Settings")]
        [SerializeField] private Button settingsButton;
        [SerializeField] private UiPanel settingsPanel;
        [SerializeField] private Button settingsClose;
        [SerializeField] private Slider masterVolume;
        [SerializeField] private Slider effectsVolume;
        [SerializeField] private Toggle vibration;

        [SerializeField] private TMP_Text vibrationState;
        [Header("Loadout")]
        [SerializeField] private Button loadoutButton;
        [SerializeField] private UiPanel loadoutPanel;
        [SerializeField] private Button loadoutClose;
        [SerializeField] private GameObject turnArea;
        [SerializeField] private MenuStage stage;

        private GameRoot root;

        public Button PlayButton => playButton;
        public Button ProfileButton => profileButton;
        public Button SettingsButton => settingsButton;
        public UiPanel ProfilePanel => profilePanel;
        public UiPanel SettingsPanel => settingsPanel;
        public Button LoadoutButton => loadoutButton;
        public UiPanel LoadoutPanel => loadoutPanel;
        public Slider EffectsVolume => effectsVolume;
        public Toggle Vibration => vibration;

        private void Start()
        {
            root = GameRoot.Instance;
            if (root == null) { enabled = false; return; }
            var profile = root.Save.Data.profile;
            var settings = root.Save.Data.settings;
            nameInput.characterLimit = PlayerProfile.MaxNameLength;
            nameInput.SetTextWithoutNotify(profile.displayName);
            chipName.text = profile.displayName.ToUpperInvariant();
            chipXp.text = profile.totalXp.ToString("N0") + " XP";
            xpValue.text = profile.totalXp.ToString("N0");
            bestValue.text = profile.bestScore.ToString("N0");
            sessionsValue.text = profile.sessionsPlayed.ToString("N0");
            timeValue.text = ResultsController.FormatTime(profile.secondsPlayed);
            nameInput.onEndEdit.AddListener(Rename);

            masterVolume.SetValueWithoutNotify(settings.masterVolume);
            effectsVolume.SetValueWithoutNotify(settings.sfxVolume);
            vibration.SetIsOnWithoutNotify(settings.haptics);
            masterVolume.onValueChanged.AddListener(v => settings.masterVolume = v);
            effectsVolume.onValueChanged.AddListener(v => settings.sfxVolume = v);
            vibration.onValueChanged.AddListener(v => { settings.haptics = v; ShowVibration(v); });
            ShowVibration(settings.haptics);

            playButton.onClick.AddListener(() => root.Game.OpenModeSelect());
            profileButton.onClick.AddListener(() => Show(profilePanel));
            profileChip.onClick.AddListener(() => Show(profilePanel));
            settingsButton.onClick.AddListener(() => Show(settingsPanel));
            loadoutButton.onClick.AddListener(() => Show(loadoutPanel));
            loadoutClose.onClick.AddListener(() => Show(null));
            turnArea.SetActive(false);
            profileClose.onClick.AddListener(() => Show(null));
            settingsClose.onClick.AddListener(() => Show(null));
        }

        private void Show(UiPanel panel)
        {
            if (panel == null) root.Save.Save();
            profilePanel.Open(panel == profilePanel);
            settingsPanel.Open(panel == settingsPanel);
            loadoutPanel.Open(panel == loadoutPanel);
            stage.Showcase(panel == loadoutPanel);
            turnArea.SetActive(panel == loadoutPanel);
            front.interactable = front.blocksRaycasts = panel == null;
        }

        private void Update()
        {
            bool open = profilePanel.IsOpen || settingsPanel.IsOpen || loadoutPanel.IsOpen;
            front.alpha = Mathf.MoveTowards(front.alpha, open ? 0f : 1f, Time.unscaledDeltaTime * 5f);
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (open && keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Show(null);
        }

        private void ShowVibration(bool on) => vibrationState.text = on ? "ON" : "OFF";

        public void Rename(string value)
        {
            root.Save.Data.profile.Rename(value);
            nameInput.SetTextWithoutNotify(root.Save.Data.profile.displayName);
            chipName.text = root.Save.Data.profile.displayName.ToUpperInvariant();
            root.Save.Save();
        }
    }
}
