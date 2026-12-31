using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ARCombatArena.Core
{
    /// <summary>The only place that loads scenes. Fades out, loads, then fades in.</summary>
    public sealed class SceneFlow : MonoBehaviour
    {
        [SerializeField] private CanvasGroup overlay;
        [SerializeField] private RectTransform progressFill;
        [SerializeField, Min(0.01f)] private float fadeSeconds = 0.25f;

        public bool IsTransitioning { get; private set; }
        public event Action<SceneId> SceneEntered;

        private void Awake() => SetOverlay(0f);

        /// <summary>Returns false when a transition is already running, so a double tap cannot load twice.</summary>
        public bool TryGo(SceneId target)
        {
            if (IsTransitioning) return false;
            if (!Application.CanStreamedLevelBeLoaded(target.ToString()))
            {
                Debug.LogError($"[SceneFlow] Scene '{target}' is not in the build settings.");
                return false;
            }
            StartCoroutine(Transition(target));
            return true;
        }

        private IEnumerator Transition(SceneId target)
        {
            IsTransitioning = true;
            SetProgress(0f);
            yield return Fade(0f, 1f);

            var load = SceneManager.LoadSceneAsync(target.ToString());
            while (!load.isDone)
            {
                SetProgress(Mathf.Clamp01(load.progress / 0.9f));
                yield return null;
            }

            SetProgress(1f);
            SceneEntered?.Invoke(target);
            yield return Fade(1f, 0f);
            IsTransitioning = false;
        }

        private IEnumerator Fade(float from, float to)
        {
            for (float t = 0f; t < fadeSeconds; t += Time.unscaledDeltaTime)
            {
                SetOverlay(Mathf.Lerp(from, to, t / fadeSeconds));
                yield return null;
            }
            SetOverlay(to);
        }

        private void SetOverlay(float alpha)
        {
            overlay.alpha = alpha;
            overlay.blocksRaycasts = alpha > 0f;
        }

        private void SetProgress(float value) => progressFill.anchorMax = new Vector2(value, 1f);
    }
}
