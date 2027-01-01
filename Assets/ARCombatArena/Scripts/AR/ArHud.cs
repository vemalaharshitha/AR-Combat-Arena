using ARCombatArena.Combat;
using ARCombatArena.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARCombatArena.AR
{
    /// <summary>Guides the player from opening the camera to a placed arena, and through lost tracking.</summary>
    public sealed class ArHud : MonoBehaviour
    {
        [SerializeField] private ArSessionController session;
        [SerializeField] private ArSurfaces surfaces;
        [SerializeField] private ArenaPlacer placer;
        [SerializeField] private CombatSpace space;
        [SerializeField] private CombatDirector director;
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text body;
        [SerializeField] private TMP_Text surfaceCount;
        [SerializeField] private Button action;
        [SerializeField] private TMP_Text actionLabel;
        [SerializeField] private Button move;
        [SerializeField] private Button foundry;
        [SerializeField] private Button cameraView;
        [SerializeField] private TMP_Text cameraViewLabel;

        private ArPhase shownPhase;
        private float phaseStart;

        public Button Action => action;
        public Button Move => move;
        public Button Foundry => foundry;
        public Button CameraViewButton => cameraView;
        public string Title => title.text;

        private void Awake()
        {
            action.onClick.AddListener(OnAction);
            move.onClick.AddListener(() => session.Rescan());
            foundry.onClick.AddListener(() => GameRoot.Instance.Game.ContinueInFoundry());
            cameraView.onClick.AddListener(OnCameraView);
            phaseStart = Time.unscaledTime;
        }

        private void Update()
        {
            var phase = session.Phase;
            if (phase != shownPhase) { shownPhase = phase; phaseStart = Time.unscaledTime; }
            bool active = phase == ArPhase.Active || space.Simulated;
            panel.alpha = Mathf.MoveTowards(panel.alpha, active ? 0f : 1f, Time.unscaledDeltaTime * 5f);
            panel.interactable = panel.blocksRaycasts = !active;
            move.gameObject.SetActive(phase == ArPhase.Active && director.State == FightState.Waiting);
            surfaceCount.gameObject.SetActive(phase == ArPhase.Scanning);
            if (active) return;

            int count = surfaces.Count;
            (title.text, body.text) = ArMessages.For(phase, count, placer.Problem, session.LostReason);
            if (placer.Automatic && placer.CanPlace) (title.text, body.text) = ("HOLD STEADY", "Setting up the combat zone on your floor.");
            bool picture = phase == ArPhase.Unsupported && CameraView.Possible;
            cameraView.gameObject.SetActive(picture);
            if (picture)
            {
                (title.text, body.text) = ArMessages.ForCameraView(space.CameraView.State);
                cameraViewLabel.text = space.CameraView.State == CameraViewState.Refused ? "OPEN SETTINGS" : "CAMERA VIEW";
                cameraView.interactable = space.CameraView.State != CameraViewState.Asking && space.CameraView.State != CameraViewState.Starting;
            }
            surfaceCount.text = count == 1 ? "1 SURFACE FOUND" : count + " SURFACES FOUND";

            string label = LabelFor(phase);
            action.gameObject.SetActive(label != null);
            bool offer = ArFlow.OfferFoundry(phase, Time.unscaledTime - phaseStart, count, session.OfferRescan)
                && GameRoot.Instance != null && GameRoot.Instance.Game.Session != null;
            foundry.gameObject.SetActive(offer);
            if (picture)
            {
                Spread((RectTransform)action.transform, true, 0.355f, 0.645f);
                Spread((RectTransform)foundry.transform, true, 0.67f, 0.96f);
            }
            else
            {
                Spread((RectTransform)action.transform, offer, 0.04f, 0.48f);
                Spread((RectTransform)foundry.transform, label != null, 0.52f, 0.96f);
            }
            if (label == null) return;
            actionLabel.text = label;
            action.interactable = phase != ArPhase.Scanning || placer.CanPlace;
        }

        private static void Spread(RectTransform button, bool shared, float left, float right)
        {
            button.anchorMin = new Vector2(shared ? left : 0.27f, button.anchorMin.y);
            button.anchorMax = new Vector2(shared ? right : 0.73f, button.anchorMax.y);
        }

        private string LabelFor(ArPhase phase)
        {
            switch (phase)
            {
                case ArPhase.Scanning: return "PLACE ARENA";
                case ArPhase.PermissionDenied: return "OPEN SETTINGS";
                case ArPhase.Unsupported: return CameraView.Possible ? "TRAINING ROOM" : "USE TRAINING ROOM";
                case ArPhase.TrackingLost: return session.OfferRescan ? "SCAN AGAIN" : null;
                default: return null;
            }
        }

        private void OnCameraView()
        {
            if (space.CameraView.State == CameraViewState.Refused) CameraPermission.OpenSettings();
            else space.EnterCameraView();
        }

        private void OnAction()
        {
            switch (session.Phase)
            {
                case ArPhase.Scanning: placer.Place(); break;
                case ArPhase.PermissionDenied: CameraPermission.OpenSettings(); break;
                case ArPhase.TrackingLost: session.Rescan(); break;
                case ArPhase.Unsupported: space.EnterSimulatedRoom(); break;
            }
        }
    }
}
