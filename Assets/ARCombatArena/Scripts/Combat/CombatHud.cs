using System.Collections.Generic;
using ARCombatArena.Core;
using ARCombatArena.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ARCombatArena.Combat
{
    /// <summary>Briefing, fight display and controls for a survival fight.</summary>
    public sealed class CombatHud : MonoBehaviour
    {
        private const float AnnouncementSeconds = 2.4f;

        [SerializeField] private CombatDirector director;
        [SerializeField] private Canvas canvas;

        [Header("Briefing")]
        [SerializeField] private CanvasGroup briefing;
        [SerializeField] private TMP_Text briefingTitle;
        [SerializeField] private Button[] variantButtons;
        [SerializeField] private TMP_Text[] variantNotes;
        [SerializeField] private Button backButton;

        [Header("Fight")]
        [SerializeField] private CanvasGroup fight;
        [SerializeField] private RectTransform healthFill;
        [SerializeField] private RectTransform shieldFill;
        [SerializeField] private TMP_Text healthText;
        [SerializeField] private TMP_Text waveText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text ammoText;
        [SerializeField] private TMP_Text reserveText;
        [SerializeField] private Image reloadRing;
        [SerializeField] private HoldButton fireButton;
        [SerializeField] private Button reloadButton;
        [SerializeField] private Graphic crosshair;
        [SerializeField] private Graphic hitMarker;
        [SerializeField] private Graphic damageFlash;
        [SerializeField] private RectTransform damageArrow;
        [SerializeField] private CanvasGroup announcement;
        [SerializeField] private TMP_Text announcementTitle;
        [SerializeField] private TMP_Text announcementBody;
        [SerializeField] private CanvasGroup bossBar;
        [SerializeField] private RectTransform bossFill;
        [SerializeField] private Image[] arrows;

        private float announcementLeft, markerLeft, flashLeft, reloadProgress;
        private Vector3 hurtFrom;
        private bool survival;

        public IReadOnlyList<Button> VariantButtons => variantButtons;
        public HoldButton FireButton => fireButton;
        public Button ReloadButton => reloadButton;
        public bool BriefingVisible => briefing.alpha > 0f;
        public bool FightVisible => fight.alpha > 0f;
        public string Announcement => announcementTitle.text;

        private void Awake()
        {
            for (int i = 0; i < variantButtons.Length; i++)
            {
                var variant = director.Variants[i];
                variantButtons[i].GetComponentInChildren<TMP_Text>().text = variant.displayName.ToUpperInvariant();
                variantNotes[i].text = variant.description;
                variantButtons[i].onClick.AddListener(() => director.Begin(variant));
            }
            reloadButton.onClick.AddListener(director.Reload);
            backButton.onClick.AddListener(() => { if (GameRoot.Instance != null) GameRoot.Instance.Game.OpenModeSelect(); });
            director.Announced += OnAnnounced;
            director.HitRobot += destroyed => { markerLeft = 0.16f; hitMarker.color = destroyed ? UiPalette.Orange : Color.white; };
            director.PlayerHurt += from => { flashLeft = 0.5f; hurtFrom = from; };
            Show(fight, false);
            Show(briefing, false);
            announcement.alpha = bossBar.alpha = 0f;
            crosshair.enabled = hitMarker.enabled = false;
            damageArrow.gameObject.SetActive(false);
            foreach (var arrow in arrows) arrow.enabled = false;
        }

        private void Start()
        {
            var session = GameRoot.Instance != null ? GameRoot.Instance.Game.Session : null;
            survival = session == null || session.Mode.Id == GameModeId.SoloSurvival;
            backButton.gameObject.SetActive(!survival);
            foreach (var button in variantButtons) button.gameObject.SetActive(survival);
            foreach (var note in variantNotes) note.gameObject.SetActive(survival);
            if (!survival) briefingTitle.text = session.Mode.DisplayName.ToUpperInvariant() + " IS NOT BUILT YET. PLAY SOLO SURVIVAL INSTEAD.";
        }

        private void Update()
        {
            bool waiting = director.State == FightState.Waiting;
            Show(briefing, waiting && director.Space != null && director.Space.Ready);
            Show(fight, !waiting);
            if (waiting) return;

            ReadControls();
            DrawVitals();
            DrawWave();
            DrawWeapon();
            DrawFeedback(Time.deltaTime);
            DrawArrows();
        }

        private void ReadControls()
        {
            bool playing = director.State == FightState.Fighting && Time.timeScale > 0f;
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            bool desktop = (keyboard != null && keyboard.spaceKey.isPressed)
                || (Cursor.lockState == CursorLockMode.Locked && mouse != null && mouse.leftButton.isPressed);
            director.Triggered = playing && (fireButton.Held || desktop);
            if (playing && keyboard != null && keyboard.rKey.wasPressedThisFrame) director.Reload();
        }

        private void DrawVitals()
        {
            var player = director.Player;
            float health = player.Health / player.MaxHealth;
            Fill(healthFill, health);
            Fill(shieldFill, player.MaxShield > 0f ? player.Shield / player.MaxShield : 0f);
            healthText.text = $"{Mathf.CeilToInt(player.Health)}";
            healthFill.GetComponent<Image>().color = health <= 0.3f ? UiPalette.Orange : UiPalette.Text;
        }

        private void DrawWave()
        {
            var waves = director.Waves;
            waveText.text = waves.Number == 0 ? "STAND BY" : $"WAVE {waves.Number} / {director.Config.waveCount}";
            string time = ResultsController.FormatTime(director.Clock);
            statusText.text = waves.Phase == WavePhase.Break ? $"NEXT WAVE IN {Mathf.CeilToInt((float)waves.BreakLeft(director.Clock))}   {time}"
                : waves.Phase == WavePhase.Won ? time : $"{waves.Remaining} LEFT   {time}";
            scoreText.text = director.Score.ToString("N0");

            Enemy boss = null;
            foreach (var enemy in director.Enemies) if (enemy.Kind == EnemyKind.Boss && enemy.Alive) boss = enemy;
            bossBar.alpha = boss != null ? 1f : 0f;
            if (boss != null) Fill(bossFill, boss.Vitals.Health / boss.Vitals.MaxHealth);
        }

        private void DrawWeapon()
        {
            var weapon = director.Weapon;
            ammoText.text = weapon.Reloading ? "--" : weapon.Loaded.ToString();
            ammoText.color = weapon.Loaded <= weapon.Capacity / 4 ? UiPalette.Orange : UiPalette.Text;
            reserveText.text = weapon.Reloading ? "RELOADING" : $"/ {weapon.Reserve}";
            reloadProgress = weapon.Reloading ? reloadProgress + Time.deltaTime / Mathf.Max(0.01f, director.Config.weapon.reloadSeconds) : 0f;
            reloadRing.fillAmount = weapon.Reloading ? Mathf.Clamp01(reloadProgress) : 0f;
        }

        private void DrawFeedback(float deltaTime)
        {
            announcementLeft -= deltaTime;
            announcement.alpha = Mathf.Clamp01(announcementLeft / 0.4f);
            markerLeft -= deltaTime;
            hitMarker.enabled = markerLeft > 0f;
            crosshair.enabled = director.State == FightState.Fighting;
            flashLeft = Mathf.Max(0f, flashLeft - deltaTime);
            var red = damageFlash.color;
            // Low health keeps a faint red edge as a standing warning.
            bool low = director.Player.Health / director.Player.MaxHealth <= 0.3f;
            red.a = Mathf.Max(flashLeft / 0.5f * 0.3f, low ? 0.28f + 0.1f * Mathf.Sin((float)director.Clock * 5f) : 0f);
            damageFlash.color = red;
            damageArrow.gameObject.SetActive(flashLeft > 0f);
            if (flashLeft <= 0f) return;
            var eye = director.Space.Viewer.transform;
            Vector3 local = eye.InverseTransformPoint(hurtFrom);
            damageArrow.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg);
        }

        private void DrawArrows()
        {
            var camera = director.Space.Viewer;
            var size = ((RectTransform)canvas.transform).rect.size;
            int used = 0;
            foreach (var enemy in director.Enemies)
            {
                if (!enemy.Alive || used >= arrows.Length) continue;
                if (!ScreenEdge.TryPlace(camera.WorldToViewportPoint(enemy.Chest), camera.aspect, out var place, out float degrees)) continue;
                var arrow = arrows[used++];
                arrow.enabled = true;
                arrow.rectTransform.anchoredPosition = Vector2.Scale(place - Vector2.one * 0.5f, size);
                arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, degrees);
                bool attacking = enemy.Brain.Act == EnemyAct.WindUp;
                arrow.color = attacking ? UiPalette.Orange : UiPalette.Cyan;
                arrow.rectTransform.localScale = Vector3.one * (attacking ? 1.35f : 1f);
            }
            for (; used < arrows.Length; used++) arrows[used].enabled = false;
        }

        private void OnAnnounced(string title, string body)
        {
            announcementTitle.text = title;
            announcementBody.text = body;
            announcementLeft = AnnouncementSeconds;
        }

        private static void Fill(RectTransform fill, float share) => fill.anchorMax = new Vector2(Mathf.Clamp01(share), 1f);

        private static void Show(CanvasGroup group, bool visible)
        {
            group.alpha = visible ? 1f : 0f;
            group.interactable = group.blocksRaycasts = visible;
        }
    }
}
