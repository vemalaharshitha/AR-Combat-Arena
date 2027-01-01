using UnityEngine;

namespace ARCombatArena.UI
{
    /// <summary>A panel that slides and fades in over the menu. It starts closed.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class UiPanel : MonoBehaviour
    {
        [SerializeField] private Vector2 closedOffset = new Vector2(-60, 0);
        [SerializeField, Min(0.01f)] private float seconds = 0.22f;

        private CanvasGroup group;
        private RectTransform rect;
        private Vector2 home;
        private float shown;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            rect = (RectTransform)transform;
            home = rect.anchoredPosition;
            Apply();
        }

        public void Open(bool open)
        {
            IsOpen = open;
            group.interactable = group.blocksRaycasts = open;
        }

        private void Update()
        {
            float target = IsOpen ? 1f : 0f;
            if (Mathf.Approximately(shown, target)) return;
            shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime / seconds);
            Apply();
        }

        private void Apply()
        {
            float eased = 1f - (1f - shown) * (1f - shown);
            group.alpha = eased;
            group.interactable = group.blocksRaycasts = IsOpen;
            rect.anchoredPosition = home + closedOffset * (1f - eased);
        }
    }
}
