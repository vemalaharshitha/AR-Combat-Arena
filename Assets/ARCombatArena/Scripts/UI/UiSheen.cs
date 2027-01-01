using UnityEngine;

namespace ARCombatArena.UI
{
    /// <summary>Lets a highlight sweep across the main button now and then.</summary>
    public sealed class UiSheen : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float every = 4.5f;

        private void Update()
        {
            var rect = (RectTransform)transform;
            float x = Mathf.Lerp(-0.4f, 1.1f, Mathf.Repeat(Time.unscaledTime, every) / 0.9f);
            rect.anchorMin = new Vector2(x, 0);
            rect.anchorMax = new Vector2(x + 0.3f, 1);
        }
    }
}
