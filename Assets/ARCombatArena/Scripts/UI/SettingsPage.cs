using System.Linq;
using ARCombatArena.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARCombatArena.UI
{
    /// <summary>Every setting acts at once and is saved when the panel closes.</summary>
    public sealed class SettingsPage : MenuPage
    {
        [SerializeField] private UiStepper quality;
        [SerializeField] private UiStepper resolution;
        [SerializeField] private UiStepper display;
        [SerializeField] private CanvasGroup screenRows;
        [SerializeField] private TMP_Text screenNote;
        [SerializeField] private Slider master;
        [SerializeField] private Slider music;
        [SerializeField] private Slider effects;
        [SerializeField] private Slider ambience;
        [SerializeField] private Slider mouse;
        [SerializeField] private Slider touch;
        [SerializeField] private Toggle invert;
        [SerializeField] private Toggle vibration;
        [SerializeField] private TMP_Text controls;
        [SerializeField] private TMP_Text[] numbers;

        private Vector2Int[] sizes;

        public UiStepper Quality => quality;
        public UiStepper Resolution => resolution;
        public UiStepper Display => display;
        public Slider Master => master;
        public Slider Music => music;
        public Slider Effects => effects;
        public Slider Ambience => ambience;
        public Slider Mouse => mouse;
        public Slider Touch => touch;
        public Toggle Invert => invert;
        public Toggle Vibration => vibration;

        protected override void Prepare()
        {
            var s = Save.settings;
            quality.Bind(GraphicsOptions.Names, GraphicsOptions.Current, v => { s.quality = v; GraphicsOptions.Apply(s); });

            bool desktop = GraphicsOptions.HasWindow;
            screenRows.alpha = desktop ? 1f : 0f;
            screenRows.interactable = screenRows.blocksRaycasts = desktop;
            screenNote.gameObject.SetActive(!desktop);
            sizes = GraphicsOptions.Sizes();
            int chosen = System.Array.IndexOf(sizes, new Vector2Int(s.resolutionWidth, s.resolutionHeight));
            resolution.Bind(sizes.Select(v => $"{v.x} x {v.y}").ToArray(), chosen >= 0 ? chosen : sizes.Length - 1, v =>
            {
                s.resolutionWidth = sizes[v].x;
                s.resolutionHeight = sizes[v].y;
                GraphicsOptions.ApplyScreen(s);
            });
            display.Bind(new[] { "FULL SCREEN", "WINDOW" }, s.fullScreen ? 0 : 1, v => { s.fullScreen = v == 0; GraphicsOptions.ApplyScreen(s); });

            Link(master, 0, s.masterVolume, v => s.masterVolume = v);
            Link(music, 1, s.musicVolume, v => s.musicVolume = v);
            Link(effects, 2, s.sfxVolume, v => s.sfxVolume = v);
            Link(ambience, 3, s.ambienceVolume, v => s.ambienceVolume = v);
            Link(mouse, 4, s.mouseSensitivity, v => s.mouseSensitivity = v);
            Link(touch, 5, s.touchSensitivity, v => s.touchSensitivity = v);
            invert.SetIsOnWithoutNotify(s.invertLook);
            invert.onValueChanged.AddListener(v => { s.invertLook = v; SoundStage.Cue(UiCue.Click); });
            vibration.SetIsOnWithoutNotify(s.haptics);
            vibration.onValueChanged.AddListener(v => { s.haptics = v; SoundStage.Cue(UiCue.Click); });
            controls.text = Application.isMobilePlatform
                ? "MOVE<pos=24%>Left stick, or walk in AR\nLOOK<pos=24%>Drag, or turn the phone in AR\nFIRE<pos=24%>Hold the round button\nRELOAD<pos=24%>Reload button\nSWITCH<pos=24%>Tap the weapon plate"
                : "MOVE<pos=24%>W A S D\nLOOK<pos=24%>Mouse (click to lock it)\nFIRE<pos=24%>Left button or Space\nRELOAD<pos=24%>R\nSWITCH<pos=24%>Q, 1, 2 or the wheel\nPAUSE<pos=24%>Esc";
        }

        public override void Opened() { }

        private void Link(Slider slider, int number, float value, System.Action<float> set)
        {
            void Show(float v) => numbers[number].text = Mathf.RoundToInt(v * 100f) + "%";
            slider.SetValueWithoutNotify(value);
            Show(value);
            slider.onValueChanged.AddListener(v => { set(v); Show(v); });
        }
    }
}
