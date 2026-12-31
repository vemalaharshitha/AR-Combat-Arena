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
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text body;
        [SerializeField] private TMP_Text surfaceCount;
        [SerializeField] private Button action;
        [SerializeField] private TMP_Text actionLabel;
        [SerializeField] private Button move;

        public Button Action => action;
        public Button Move => move;
        public string Title => title.text;

        private void Awake()
        {
            action.onClick.AddListener(OnAction);
            move.onClick.AddListener(() => session.Rescan());
        }

        private void Update()
        {
            var phase = session.Phase;
            bool active = phase == ArPhase.Active;
            panel.alpha = Mathf.MoveTowards(panel.alpha, active ? 0f : 1f, Time.unscaledDeltaTime * 5f);
            panel.interactable = panel.blocksRaycasts = !active;
            move.gameObject.SetActive(active);
            surfaceCount.gameObject.SetActive(phase == ArPhase.Scanning);
            if (active) return;

            int count = surfaces.Count;
            (title.text, body.text) = ArMessages.For(phase, count, placer.Problem, session.LostReason);
            surfaceCount.text = count == 1 ? "1 SURFACE FOUND" : count + " SURFACES FOUND";

            string label = LabelFor(phase);
            action.gameObject.SetActive(label != null);
            if (label == null) return;
            actionLabel.text = label;
            action.interactable = phase != ArPhase.Scanning || placer.CanPlace;
        }

        private string LabelFor(ArPhase phase)
        {
            switch (phase)
            {
                case ArPhase.Scanning: return "PLACE ARENA";
                case ArPhase.PermissionDenied: return "OPEN SETTINGS";
                case ArPhase.Unsupported: return "BACK TO MODES";
                case ArPhase.TrackingLost: return session.OfferRescan ? "SCAN AGAIN" : null;
                default: return null;
            }
        }

        private void OnAction()
        {
            switch (session.Phase)
            {
                case ArPhase.Scanning: placer.Place(); break;
                case ArPhase.PermissionDenied: CameraPermission.OpenSettings(); break;
                case ArPhase.TrackingLost: session.Rescan(); break;
                case ArPhase.Unsupported: if (GameRoot.Instance != null) GameRoot.Instance.Game.OpenModeSelect(); break;
            }
        }
    }
}
