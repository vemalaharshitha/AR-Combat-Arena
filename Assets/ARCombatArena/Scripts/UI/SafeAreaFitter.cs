using UnityEngine;

namespace ARCombatArena.UI
{
    /// <summary>Keeps content clear of the Dynamic Island, rounded corners and home indicator.</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private Rect appliedArea;
        private Vector2Int appliedScreen;

        private void OnEnable() => Apply();

        private void Update()
        {
            if (Screen.safeArea != appliedArea || Screen.width != appliedScreen.x || Screen.height != appliedScreen.y) Apply();
        }

        private void Apply()
        {
            appliedArea = Screen.safeArea;
            appliedScreen = new Vector2Int(Screen.width, Screen.height);
            if (appliedScreen.x <= 0 || appliedScreen.y <= 0) return;
            Anchors(appliedArea, appliedScreen, out var min, out var max);
            var rect = (RectTransform)transform;
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        public static void Anchors(Rect area, Vector2Int screen, out Vector2 min, out Vector2 max)
        {
            min = new Vector2(Mathf.Clamp01(area.xMin / screen.x), Mathf.Clamp01(area.yMin / screen.y));
            max = new Vector2(Mathf.Clamp01(area.xMax / screen.x), Mathf.Clamp01(area.yMax / screen.y));
        }
    }
}
