using ARCombatArena.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARCombatArena.UI
{
    /// <summary>The start page: play, the operator's card, and the panels behind the bar at the bottom.</summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private CanvasGroup front;
        [SerializeField] private Button playButton;
        [SerializeField] private TMP_Text nextMission;
        [Header("Operator card")]
        [SerializeField] private Button operatorCard;
        [SerializeField] private TMP_Text operatorName;
        [SerializeField] private TMP_Text operatorRank;
        [SerializeField] private TMP_Text operatorLevel;
        [SerializeField] private TMP_Text operatorXp;
        [SerializeField] private RectTransform operatorFill;
        [SerializeField] private TMP_Text operatorCredits;
        [Header("Bar")]
        [SerializeField] private Button multiplayerButton;
        [SerializeField] private Button loadoutButton;
        [SerializeField] private Button shopButton;
        [SerializeField] private Button achievementsButton;
        [SerializeField] private Button profileButton;
        [SerializeField] private Button settingsButton;
        [Header("Panels")]
        [SerializeField] private LoadoutPage loadout;
        [SerializeField] private ShopPage shop;
        [SerializeField] private AchievementsPage achievements;
        [SerializeField] private ProfilePage profile;
        [SerializeField] private SettingsPage settings;
        [Tooltip("The close button of each panel, in the order above.")]
        [SerializeField] private Button[] closeButtons;
        [SerializeField] private GameObject turnArea;
        [SerializeField] private MenuStage stage;

        private GameRoot root;
        private MenuPage[] pages;
        private UiPanel[] panels;

        public Button PlayButton => playButton;
        public Button MultiplayerButton => multiplayerButton;
        public Button LoadoutButton => loadoutButton;
        public Button ShopButton => shopButton;
        public Button AchievementsButton => achievementsButton;
        public Button ProfileButton => profileButton;
        public Button SettingsButton => settingsButton;
        public LoadoutPage Loadout => loadout;
        public ShopPage Shop => shop;
        public AchievementsPage AchievementList => achievements;
        public ProfilePage ProfileDetails => profile;
        public SettingsPage Settings => settings;
        public Button[] CloseButtons => closeButtons;
        public MenuStage Stage => stage;
        /// <summary>The open panel, or null.</summary>
        public MenuPage Page { get; private set; }

        private void Start()
        {
            root = GameRoot.Instance;
            if (root == null) { enabled = false; return; }
            pages = new MenuPage[] { loadout, shop, achievements, profile, settings };
            panels = new UiPanel[pages.Length];
            var buttons = new[] { loadoutButton, shopButton, achievementsButton, profileButton, settingsButton };
            for (int i = 0; i < pages.Length; i++)
            {
                var page = pages[i];
                panels[i] = page.GetComponent<UiPanel>();
                page.Setup(this);
                buttons[i].onClick.AddListener(() => Show(page));
                closeButtons[i].onClick.AddListener(() => Show(null));
            }
            operatorCard.onClick.AddListener(() => Show(profile));
            playButton.onClick.AddListener(() => root.Game.OpenModeSelect());
            multiplayerButton.onClick.AddListener(() =>
            {
                // Goes straight to the matches.
                var last = root.Modes.Find(root.Save.Data.lastMode);
                if (last == null || !last.IsMultiplayer) root.Save.Data.lastMode = GameModeId.Duel1v1;
                root.Game.OpenModeSelect();
            });
            turnArea.SetActive(false);
            stage.Dress(root.Save.Data.profile.finish);
            ShowOperator();
            var save = root.Save.Data;
            var mode = root.Modes.Find(save.lastMode);
            nextMission.text = mode == null ? "" : $"{mode.DisplayName.ToUpperInvariant()}  /  {(save.lastExperience == CombatExperience.Foundry ? "FOUNDRY" : "REAL-WORLD AR")}  /  {save.lastDifficulty.ToString().ToUpperInvariant()}";
        }

        public void ShowOperator()
        {
            var p = root.Save.Data.profile;
            operatorName.text = p.displayName.ToUpperInvariant();
            operatorRank.text = Progression.Rank(p.Level);
            operatorLevel.text = p.Level.ToString();
            operatorXp.text = $"{p.totalXp:N0} / {Progression.XpFor(p.Level + 1):N0} XP";
            operatorFill.anchorMax = new Vector2(Progression.Share(p.totalXp), 1f);
            operatorCredits.text = p.credits.ToString("N0") + " CR";
        }

        public void OpenLoadout() => Show(loadout);

        public void OpenShop(int item) { Show(shop); shop.Show(item); }

        private void Show(MenuPage page)
        {
            if (page == null) { root.Save.Save(); SoundStage.Cue(UiCue.Back); }
            Page = page;
            for (int i = 0; i < pages.Length; i++) panels[i].Open(pages[i] == page);
            bool close = page == loadout || page == shop;
            if (!close) { stage.Front(); stage.Dress(root.Save.Data.profile.finish); }
            turnArea.SetActive(close);
            front.interactable = front.blocksRaycasts = page == null;
            if (page != null) page.Opened();
        }

        private void Update()
        {
            front.alpha = Mathf.MoveTowards(front.alpha, Page != null ? 0f : 1f, Time.unscaledDeltaTime * 5f);
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (Page != null && keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Show(null);
        }
    }
}
