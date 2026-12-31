using System.Collections;
using UnityEngine;

namespace ARCombatArena.UI
{
    /// <summary>Fades a panel in while sliding it to its resting position.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class UiEntrance : MonoBehaviour
    {
        [SerializeField] private Vector2 slideFrom = new Vector2(0f, -30f);
        [SerializeField, Min(0f)] private float delay;
        [SerializeField, Min(0.01f)] private float duration = 0.45f;

        public void Configure(Vector2 from, float startDelay) { slideFrom = from; delay = startDelay; }

        private IEnumerator Start()
        {
            var group = GetComponent<CanvasGroup>();
            var rect = (RectTransform)transform;
            Vector2 rest = rect.anchoredPosition;
            for (float t = -delay; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / duration), 3f);
                group.alpha = k;
                rect.anchoredPosition = rest + slideFrom * (1f - k);
                yield return null;
            }
            group.alpha = 1f;
            rect.anchoredPosition = rest;
        }
    }
}
