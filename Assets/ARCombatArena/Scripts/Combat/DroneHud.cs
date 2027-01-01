using System;
using ARCombatArena.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARCombatArena.Combat
{
    /// <summary>What Reality Combat adds to the fight display: target lock, radar, combo, points and weapon choice. Everything it shows comes from the fight.</summary>
    public sealed class DroneHud : MonoBehaviour
    {
        private const float PopupSeconds = 1.1f, RadarMetres = 4f;

        [SerializeField] private CombatDirector director;
        [SerializeField] private Canvas canvas;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private CanvasGroup worldGroup;
        [Header("Target")]
        [SerializeField] private Image frame;
        [SerializeField] private TMP_Text targetName;
        [SerializeField] private TMP_Text targetNote;
        [SerializeField] private RectTransform targetHealth;
        [Header("Radar")]
        [SerializeField] private RectTransform radar;
        [SerializeField] private Image[] blips;
        [Header("Score")]
        [SerializeField] private CanvasGroup combo;
        [SerializeField] private TMP_Text comboTitle;
        [SerializeField] private TMP_Text comboValue;
        [SerializeField] private RectTransform comboFill;
        [SerializeField] private TMP_Text[] popups;
        [SerializeField] private TMP_Text objective;
        [Header("Weapons")]
        [SerializeField] private Button[] weapons;
        [SerializeField] private Image[] weaponEdges;

        private float[] popupAge;
        private int nextPopup, shownCombo;
        private float comboPulse;

        public bool Visible => group.alpha > 0f;
        public bool FrameVisible => frame.gameObject.activeSelf;
        public Vector2 FramePosition => frame.rectTransform.anchoredPosition;
        public string ComboTitle => comboTitle.text;
        public bool ComboVisible => combo.alpha > 0f;
        public string Objective => objective.text;
        public Button[] Weapons => weapons;
        public int BlipsShown { get; private set; }

        private void Awake()
        {
            popupAge = new float[popups.Length];
            for (int i = 0; i < popups.Length; i++) { popupAge[i] = PopupSeconds; popups[i].alpha = 0f; }
            for (int i = 0; i < weapons.Length; i++) { int slot = i; weapons[i].onClick.AddListener(() => director.SwitchWeapon(slot)); }
            director.Scored += OnScored;
            combo.alpha = 0f;
            Show(false);
        }

        private void Show(bool visible)
        {
            group.alpha = worldGroup.alpha = visible ? 1f : 0f;
            group.interactable = group.blocksRaycasts = visible;
        }

        private void Update()
        {
            bool fighting = director.Drones && director.State != FightState.Waiting;
            Show(fighting);
            if (!fighting) return;
            DrawTarget();
            DrawRadar();
            DrawCombo();
            DrawPopups();
            objective.text = Goal();
            for (int i = 0; i < weaponEdges.Length; i++) weaponEdges[i].color = i == director.Slot ? UiPalette.Teal : UiPalette.Fade(UiPalette.Muted, 0.3f);
        }

        private string Goal()
        {
            var config = director.Config;
            if (config.goal == FightGoal.Precision) return $"OBJECTIVE   HIT {config.goalCount} DRONE EYES   {director.GoalsDone} DONE";
            if (config.bossPhases > 1) return "OBJECTIVE   DESTROY THE OVERSEER";
            return $"OBJECTIVE   CLEAR {config.waveCount} WAVES   {director.WavesCleared} DONE";
        }

        private void DrawTarget()
        {
            var target = director.State == FightState.Fighting ? director.Target : null;
            var camera = director.Space.Viewer;
            Vector3 at = target != null ? camera.WorldToViewportPoint(target.Chest) : Vector3.back;
            bool seen = target != null && at.z > 0f;
            if (frame.gameObject.activeSelf != seen) frame.gameObject.SetActive(seen);
            if (!seen) return;
            var size = ((RectTransform)canvas.transform).rect.size;
            var edge = camera.WorldToViewportPoint(target.Chest + camera.transform.up * target.Flight.Radius);
            // The frame closes in while the lock is being made.
            float side = Mathf.Clamp(Mathf.Abs(edge.y - at.y) * size.y * 2.9f, 90f, 460f) * Mathf.Lerp(1.45f, 1f, director.Lock);
            var rect = frame.rectTransform;
            rect.sizeDelta = Vector2.one * side;
            rect.anchoredPosition = Vector2.Scale(new Vector2(at.x - 0.5f, at.y - 0.5f), size);
            bool charging = target.Brain.Act == EnemyAct.WindUp;
            frame.color = charging ? UiPalette.Amber : UiPalette.Fade(director.Locked ? UiPalette.Teal : UiPalette.Text, director.Locked ? 0.95f : 0.5f);
            targetName.text = target.IsBoss ? "" : target.Title; // The boss bar already names it.
            string state = charging ? "CHARGING: HIT THE EYE" : target.CoreOpen ? "CORE OPEN" : director.Locked ? "LOCKED" : "";
            string distance = director.Space.Measured ? $"{Vector3.Distance(camera.transform.position, target.Chest):0.0} m" : "";
            targetNote.text = state.Length > 0 && distance.Length > 0 ? distance + "   " + state : distance + state;
            targetNote.color = charging || target.CoreOpen ? UiPalette.Amber : UiPalette.Muted;
            targetHealth.anchorMax = new Vector2(Mathf.Clamp01(target.Vitals.Health / target.Vitals.MaxHealth), 1f);
        }

        private void DrawRadar()
        {
            var eye = director.Space.Viewer.transform;
            float reach = radar.rect.width * 0.44f;
            BlipsShown = 0;
            foreach (var enemy in director.Enemies)
            {
                if (!enemy.Alive || enemy.Cloaked || BlipsShown >= blips.Length) continue;
                var blip = blips[BlipsShown++];
                blip.enabled = true;
                float turn = (DroneSpawn.Bearing(eye.position, enemy.Chest) - eye.eulerAngles.y) * Mathf.Deg2Rad;
                float away = Mathf.Clamp01(SafeSpawn.FlatDistance(eye.position, enemy.Chest) / RadarMetres) * reach;
                blip.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * away;
                blip.rectTransform.sizeDelta = Vector2.one * (enemy.IsBoss ? 24f : 15f);
                blip.color = enemy.Brain.Act == EnemyAct.WindUp ? UiPalette.Danger : enemy == director.Target ? UiPalette.Text : UiPalette.Amber;
            }
            for (int i = BlipsShown; i < blips.Length; i++) blips[i].enabled = false;
        }

        private void DrawCombo()
        {
            int count = director.Combo.Count;
            if (count > shownCombo) comboPulse = 1f;
            shownCombo = count;
            comboPulse = Mathf.MoveTowards(comboPulse, 0f, Time.deltaTime * 4f);
            combo.alpha = Mathf.MoveTowards(combo.alpha, count >= 2 ? 1f : 0f, Time.deltaTime * 5f);
            if (count < 2) return;
            comboTitle.text = count >= 9 ? "MAXIMUM COMBO" : count >= 5 ? "EXTREME COMBO" : count >= 3 ? "TRIPLE COMBO" : "DOUBLE COMBO";
            comboValue.text = $"x{director.Combo.Multiplier:0.##}";
            comboValue.rectTransform.localScale = Vector3.one * (1f + comboPulse * comboPulse * 0.35f);
            comboFill.anchorMax = new Vector2(director.Combo.Left(director.Clock), 1f);
        }

        private void OnScored(int points, string what)
        {
            var text = popups[nextPopup];
            popupAge[nextPopup] = 0f;
            nextPopup = (nextPopup + 1) % popups.Length;
            text.text = $"+{points:N0}  <size=70%>{what}</size>";
            text.color = what == "CRITICAL" ? UiPalette.Amber : UiPalette.Text;
            // Right below the crosshair: the newest line on top pushes the older ones down.
            for (int i = 0; i < popups.Length; i++)
            {
                int place = (nextPopup - 1 - i + popups.Length * 2) % popups.Length;
                popups[i].rectTransform.anchoredPosition = new Vector2(popups[i].rectTransform.anchoredPosition.x, -44f - place * 34f);
            }
        }

        private void DrawPopups()
        {
            for (int i = 0; i < popups.Length; i++)
            {
                popupAge[i] += Time.deltaTime;
                popups[i].alpha = Mathf.Clamp01((PopupSeconds - popupAge[i]) / 0.4f);
            }
        }
    }
}
