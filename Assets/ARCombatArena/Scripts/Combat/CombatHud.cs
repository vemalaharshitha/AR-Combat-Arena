using System.Collections.Generic;
using System.Linq;
using ARCombatArena.Core;
using ARCombatArena.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ARCombatArena.Combat
{
    /// <summary>Briefing, fight display and controls for every solo mode.</summary>
    public sealed class CombatHud : MonoBehaviour
    {
        private const float AnnouncementSeconds = 2.4f;
        private static readonly Color GoalGreen = new Color(0.42f, 0.85f, 0.6f);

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
        [SerializeField] private Button switchButton;
        [SerializeField] private TMP_Text weaponName;
        [SerializeField] private Graphic crosshair;
        [SerializeField] private Graphic hitMarker;
        [SerializeField] private Graphic damageFlash;
        [SerializeField] private RectTransform damageArrow;
        [SerializeField] private CanvasGroup announcement;
        [SerializeField] private TMP_Text announcementTitle;
        [SerializeField] private TMP_Text announcementBody;
        [SerializeField] private CanvasGroup bossBar;
        [SerializeField] private RectTransform bossFill;
        [SerializeField] private TMP_Text bossName;
        [SerializeField] private Image[] arrows;
        [SerializeField] private Image goalArrow;

        private float announcementLeft, markerLeft, flashLeft, reloadProgress;
        private Vector3 hurtFrom;
        private SurvivalConfig[] choices;
        private float nextScroll;

        public IReadOnlyList<Button> VariantButtons => variantButtons;
        public HoldButton FireButton => fireButton;
        public Button ReloadButton => reloadButton;
        public Button SwitchButton => switchButton;
        public bool BriefingVisible => briefing.alpha > 0f;
        public bool FightVisible => fight.alpha > 0f;
        public string Announcement => announcementTitle.text;

        private void Awake()
        {
            reloadButton.onClick.AddListener(director.Reload);
            // A computer has the mouse and keys, and its ammunition plate says when the weapon reloads.
            fireButton.gameObject.SetActive(Application.isMobilePlatform);
            reloadButton.gameObject.SetActive(Application.isMobilePlatform);
            switchButton.onClick.AddListener(director.SwitchWeapon);
            backButton.onClick.AddListener(() => { if (GameRoot.Instance != null) GameRoot.Instance.Game.OpenModeSelect(); });
            director.Announced += OnAnnounced;
            director.HitRobot += destroyed => { markerLeft = 0.16f; hitMarker.color = destroyed ? UiPalette.Amber : Color.white; };
            director.HitPlaced += quality => { if (quality == HitQuality.Critical) { markerLeft = 0.3f; hitMarker.color = UiPalette.Amber; } };
            director.PlayerHurt += from => { flashLeft = 0.5f; hurtFrom = from; };
            Show(fight, false);
            Show(briefing, false);
            announcement.alpha = bossBar.alpha = 0f;
            crosshair.enabled = hitMarker.enabled = false;
            damageArrow.gameObject.SetActive(false);
            foreach (var arrow in arrows) arrow.enabled = false;
            goalArrow.enabled = false;
            OfferFights();
        }

        /// <summary>One button for each fight of the chosen mode.</summary>
        private void OfferFights()
        {
            var session = GameRoot.Instance != null ? GameRoot.Instance.Game.Session : null;
            var mode = session != null ? session.Mode.Id : GameModeId.SoloSurvival;
            choices = director.Variants.Where(v => v.mode == mode).ToArray();
            backButton.gameObject.SetActive(choices.Length == 0);
            const float gap = 0.02f, side = 0.04f;
            // More than three fights stand in two rows.
            int columns = choices.Length > 3 ? 3 : Mathf.Max(1, choices.Length);
            float width = (1f - 2f * side - gap * (columns - 1)) / columns;
            if (session != null && session.Surrounded) briefingTitle.text = "CHOOSE YOUR MISSION   /   STAND STILL AND TURN";
            for (int i = 0; i < variantButtons.Length; i++)
            {
                bool used = i < choices.Length;
                variantButtons[i].gameObject.SetActive(used);
                variantNotes[i].gameObject.SetActive(used);
                if (!used) continue;
                var choice = choices[i];
                variantButtons[i].GetComponentInChildren<TMP_Text>().text = choice.displayName.ToUpperInvariant();
                variantNotes[i].text = choice.description;
                int best = choice.Drones && GameRoot.Instance != null ? GameRoot.Instance.Save.Data.profile.BestIn(choice.missionId) : 0;
                if (best > 0) variantNotes[i].text += $"  <color=#D99A55>Best {best:N0}</color>";
                variantButtons[i].onClick.AddListener(() => director.Begin(choice));
                float x = side + i % columns * (width + gap);
                foreach (var rect in new[] { (RectTransform)variantButtons[i].transform, variantNotes[i].rectTransform })
                {
                    rect.anchorMin = new Vector2(x, rect.anchorMin.y);
                    rect.anchorMax = new Vector2(x + width, rect.anchorMax.y);
                }
                if (choices.Length <= columns) continue;
                float low = i < columns ? 0.44f : 0.06f;
                var button = (RectTransform)variantButtons[i].transform;
                button.anchorMin = new Vector2(x, low);
                button.anchorMax = new Vector2(x + width, low + 0.18f);
                variantNotes[i].rectTransform.anchorMin = new Vector2(x, low + 0.19f);
                variantNotes[i].rectTransform.anchorMax = new Vector2(x + width, low + 0.33f);
            }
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
            if (!playing) return;
            if (keyboard != null)
            {
                if (keyboard.rKey.wasPressedThisFrame) director.Reload();
                if (keyboard.qKey.wasPressedThisFrame) director.SwitchWeapon();
                if (keyboard.digit1Key.wasPressedThisFrame) director.SwitchWeapon(0);
                if (keyboard.digit2Key.wasPressedThisFrame) director.SwitchWeapon(1);
                if (keyboard.digit3Key.wasPressedThisFrame) director.SwitchWeapon(2);
                if (keyboard.digit4Key.wasPressedThisFrame) director.SwitchWeapon(3);
            }
            if (mouse != null && Cursor.lockState == CursorLockMode.Locked && Mathf.Abs(mouse.scroll.ReadValue().y) > 0.1f && Time.time > nextScroll)
            {
                nextScroll = Time.time + 0.3f; // One turn of the wheel is one change.
                director.SwitchWeapon();
            }
        }

        private void DrawVitals()
        {
            var player = director.Player;
            float health = player.Health / player.MaxHealth;
            Fill(healthFill, health);
            Fill(shieldFill, player.MaxShield > 0f ? player.Shield / player.MaxShield : 0f);
            healthText.text = $"{Mathf.CeilToInt(player.Health)}";
            healthFill.GetComponent<Image>().color = health <= 0.3f ? UiPalette.Amber : UiPalette.Text;
        }

        private void DrawWave()
        {
            var waves = director.Waves;
            Enemy boss = null;
            bool duel = director.Match != null && director.Config.rivals == 1;
            foreach (var enemy in director.Enemies) if (enemy.Alive && (enemy.IsBoss || duel)) boss = enemy;
            if (boss != null) bossName.text = duel ? boss.Name : director.Drones ? "THE OVERSEER" : director.Config.bossPhases > 1 ? director.Config.displayName.ToUpperInvariant() : "THE WARDEN";
            waveText.text = waves.Number == 0 ? "STAND BY" : Headline();
            statusText.text = Status(boss);
            scoreText.text = director.Score.ToString("N0");
            bossBar.alpha = boss != null ? 1f : 0f;
            if (boss != null) Fill(bossFill, boss.Vitals.Health / boss.Vitals.MaxHealth);
        }

        private string Headline()
        {
            var config = director.Config;
            switch (config.goal)
            {
                case FightGoal.Survive: return "HOLD OUT";
                case FightGoal.Match: return config.everyoneAlone ? $"YOU {director.Match.Points(0)}   BEST {director.Match.BestRival()}" : $"{director.Match.Points(0)}  :  {director.Match.Points(1)}";
                case FightGoal.RecoverCores: return $"CORES {director.GoalsDone} / {config.goalCount}";
                case FightGoal.DestroyReactors: return $"REACTORS {director.GoalsDone} / {config.goalCount}";
                case FightGoal.Training: return $"TRAINING {Mathf.Min(director.GoalsDone + 1, CombatDirector.TrainingSteps)} / {CombatDirector.TrainingSteps}";
                case FightGoal.Practice: return $"{director.Kills} DOWN";
                case FightGoal.Precision: return $"EYES {director.GoalsDone} / {config.goalCount}";
                default: return config.bossPhases > 1 ? $"PHASE {director.BossPhase} / {config.bossPhases}" : $"WAVE {director.Waves.Number} / {config.waveCount}";
            }
        }

        private string Status(Enemy boss)
        {
            var waves = director.Waves;
            var config = director.Config;
            string time = ResultsController.FormatTime(director.Clock);
            if (waves.Number == 0 && config.Endless) return $"STARTS IN {Mathf.CeilToInt((float)waves.BreakLeft(director.Clock))}";
            string left = ResultsController.FormatTime(Mathf.Ceil((float)director.GoalSecondsLeft)) + " LEFT";
            if (director.PlayerDown) return $"BACK IN {Mathf.CeilToInt((float)director.PlayerBackIn)}";
            switch (config.goal)
            {
                case FightGoal.Training: return director.Instruction;
                case FightGoal.Match:
                    string rule = director.Match.SuddenDeath ? "NEXT POINT WINS" : config.holdZone ? Zone(director.ZoneHolder) : $"FIRST TO {config.targetScore}";
                    return director.Match.SuddenDeath ? rule : $"{rule}   {left}";
                case FightGoal.Survive:
                case FightGoal.Precision:
                case FightGoal.DestroyReactors: return left;
                case FightGoal.RecoverCores:
                    foreach (var core in director.Objectives) if (core.Scanned > 0f) return $"SCANNING {core.Scanned:P0}   {left}";
                    return left;
                case FightGoal.Practice: return $"ACCURACY {director.Accuracy:P0}   {(config.goalSeconds > 0f ? left : time)}";
            }
            if (boss != null && boss.CoreOpen) return "CORE OPEN: HIT IT NOW";
            return waves.Phase == WavePhase.Break ? $"NEXT WAVE IN {Mathf.CeilToInt((float)waves.BreakLeft(director.Clock))}   {time}"
                : waves.Phase == WavePhase.Won ? time : $"{waves.Remaining} LEFT   {time}";
        }

        private static string Zone(int holder) => holder == 0 ? "ZONE: YOURS" : holder == 1 ? "ZONE: RIVALS" : holder == -2 ? "ZONE: CONTESTED" : "ZONE: EMPTY";

        private void DrawWeapon()
        {
            var weapon = director.Weapon;
            weaponName.text = Arsenal.Find(director.WeaponId).Name;
            ammoText.text = weapon.Reloading ? "--" : weapon.Loaded.ToString();
            ammoText.color = weapon.Loaded <= weapon.Capacity / 4 ? UiPalette.Amber : UiPalette.Text;
            reserveText.text = weapon.Reloading ? "RELOADING" : $"/ {weapon.Reserve}";
            reloadProgress = weapon.Reloading ? reloadProgress + Time.deltaTime / Mathf.Max(0.01f, director.WeaponStats.reloadSeconds) : 0f;
            reloadRing.fillAmount = weapon.Reloading ? Mathf.Clamp01(reloadProgress) : 0f;
        }

        private void DrawFeedback(float deltaTime)
        {
            announcementLeft -= deltaTime;
            announcement.alpha = Mathf.Clamp01(announcementLeft / 0.4f);
            markerLeft -= deltaTime;
            hitMarker.enabled = markerLeft > 0f;
            crosshair.enabled = director.State == FightState.Fighting && !director.PlayerDown;
            flashLeft = Mathf.Max(0f, flashLeft - deltaTime);
            var red = damageFlash.color;
            // Faint on purpose: the room behind it must stay visible. Low health keeps a faint red edge as a standing warning.
            bool low = director.Player.Health / director.Player.MaxHealth <= 0.3f;
            red.a = Mathf.Max(flashLeft / 0.5f * 0.12f, low ? 0.1f + 0.04f * Mathf.Sin((float)director.Clock * 5f) : 0f);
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
                if (!enemy.Alive || enemy.Side == 0 || enemy.Cloaked || used >= arrows.Length) continue;
                if (!ScreenEdge.TryPlace(camera.WorldToViewportPoint(enemy.Chest), camera.aspect, out var place, out float degrees)) continue;
                var arrow = arrows[used++];
                arrow.enabled = true;
                arrow.rectTransform.anchoredPosition = Vector2.Scale(place - Vector2.one * 0.5f, size);
                arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, degrees);
                bool attacking = enemy.Brain.Act == EnemyAct.WindUp;
                arrow.color = attacking ? UiPalette.Amber : UiPalette.Teal;
                arrow.rectTransform.localScale = Vector3.one * (attacking ? 1.35f : 1f);
            }
            for (; used < arrows.Length; used++) arrows[used].enabled = false;

            goalArrow.enabled = false;
            if (director.HoldingZone) { PointAt(director.Space.Arena.position); return; }
            foreach (var objective in director.Objectives) if (PointAt(objective.Centre)) break;
        }

        /// <returns>False when the place is on screen and needs no arrow.</returns>
        private bool PointAt(Vector3 goal)
        {
            var camera = director.Space.Viewer;
            var size = ((RectTransform)canvas.transform).rect.size;
            if (!ScreenEdge.TryPlace(camera.WorldToViewportPoint(goal), camera.aspect, out var place, out float degrees)) return false;
            goalArrow.enabled = true;
            goalArrow.color = GoalGreen;
            goalArrow.rectTransform.anchoredPosition = Vector2.Scale(place - Vector2.one * 0.5f, size);
            goalArrow.rectTransform.localRotation = Quaternion.Euler(0, 0, degrees);
            return true;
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
