using ARCombatArena.Combat;
using ARCombatArena.UI;
using TMPro;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace ARCombatArena.AR
{
    /// <summary>
    /// The scan of the player's surroundings: a slow sweep and what AR has really found so far. It claims nothing the phone
    /// has not reported; Camera View finds no surfaces, and says so.
    /// </summary>
    public sealed class ScanDisplay : MonoBehaviour
    {
        private const float SweepSeconds = 2.6f, BannerSeconds = 2.2f;

        [SerializeField] private ArSessionController session;
        [SerializeField] private ArSurfaces surfaces;
        [SerializeField] private CombatSpace space;
        [SerializeField] private CombatDirector director;
        [SerializeField] private CanvasGroup scan;
        [SerializeField] private RectTransform sweep;
        [SerializeField] private TMP_Text tracking;
        [SerializeField] private TMP_Text found;
        [SerializeField] private TMP_Text area;
        [SerializeField] private CanvasGroup banner;
        [SerializeField] private TMP_Text bannerTitle;
        [SerializeField] private TMP_Text bannerBody;

        private int known;
        private float bannerLeft;
        private bool cameraSeen;

        public bool Scanning => scan.alpha > 0f;
        public string Banner => bannerLeft > 0f ? bannerTitle.text : "";
        public string BannerBody => bannerBody.text;
        public string Found => found.text;

        private void Awake()
        {
            scan.alpha = banner.alpha = 0f;
            session.PhaseChanged += OnPhaseChanged;
        }

        private void OnDestroy() => session.PhaseChanged -= OnPhaseChanged;

        private void Update()
        {
            bool scanning = session.Phase == ArPhase.Scanning;
            scan.alpha = Mathf.MoveTowards(scan.alpha, scanning ? 1f : 0f, Time.unscaledDeltaTime * 3f);
            if (scanning) Draw();
            if (!cameraSeen && space.CameraView.State == CameraViewState.On && space.Simulated)
            {
                cameraSeen = true;
                Say("CAMERA READY", space.TurnsWithPhone ? "No floor tracking on this phone. Turn it to aim; drag to adjust." : "No motion sensor found. Drag on the right side to aim.");
            }
            bannerLeft = director.State == FightState.Waiting ? bannerLeft - Time.unscaledDeltaTime : 0f; // A fight has its own titles.
            banner.alpha = Mathf.Clamp01(bannerLeft / 0.4f);
        }

        private void Draw()
        {
            float at = Mathf.PingPong(Time.unscaledTime / SweepSeconds, 1f);
            at = Mathf.SmoothStep(0.08f, 0.92f, at);
            sweep.anchorMin = new Vector2(0f, at);
            sweep.anchorMax = new Vector2(1f, at);
            bool steady = ARSession.state == ARSessionState.SessionTracking;
            tracking.text = steady ? "TRACKING   STEADY" : "TRACKING   LIMITED";
            tracking.color = steady ? UiPalette.Teal : UiPalette.Amber;
            surfaces.Measure(out int floors, out int walls, out int raised, out float square);
            found.text = floors + walls + raised == 0 ? "SURFACES   SEARCHING" : $"LEVEL {floors + raised}   WALLS {walls}";
            area.text = floors == 0 ? "FLOOR   NOT FOUND YET" : $"FLOOR   {square:0.0} m\u00b2";
            int count = floors + walls + raised;
            if (count > known) director.Audio.Play(CombatSound.ScanPulse);
            known = count;
        }

        private void OnPhaseChanged(ArPhase previous, ArPhase next)
        {
            if (next == ArPhase.Scanning) known = 0;
            // Only a placed and anchored arena completes the scan. Coming back from lost tracking is no new scan.
            if (previous != ArPhase.Placing || next != ArPhase.Active) return;
            surfaces.Measure(out int floors, out int walls, out int raised, out float square);
            Say("SCANNING COMPLETE", $"{square:0.0} square metres of floor" + (walls > 0 ? $", {walls} {(walls == 1 ? "wall" : "walls")} found." : " found."));
        }

        private void Say(string title, string body)
        {
            bannerTitle.text = title;
            bannerBody.text = body;
            bannerLeft = BannerSeconds;
            director.Audio.Play(CombatSound.ScanComplete);
        }
    }
}
