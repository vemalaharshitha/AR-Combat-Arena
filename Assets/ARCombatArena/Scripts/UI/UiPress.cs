using ARCombatArena.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ARCombatArena.UI
{
    /// <summary>A button's answer to the pointer: it gives way when pressed, a bar named Accent grows along its edge while the pointer is over it, and it sounds.</summary>
    public sealed class UiPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private UiCue cue = UiCue.Click;

        private Selectable button;
        private RectTransform accent;
        private bool held, over;
        private float reach;

        public void Configure(UiCue sound) => cue = sound;

        private void Awake()
        {
            button = GetComponent<Selectable>();
            accent = transform.Find("Accent") as RectTransform;
            if (button is Button pressed) pressed.onClick.AddListener(() => SoundStage.Cue(cue));
            Apply();
        }

        private void OnDisable() { held = over = false; reach = 0f; transform.localScale = Vector3.one; Apply(); }

        private bool Usable => button == null || button.IsInteractable();
        public void OnPointerDown(PointerEventData data) => held = Usable;
        public void OnPointerUp(PointerEventData data) => held = false;
        public void OnPointerExit(PointerEventData data) => held = over = false;
        public void OnPointerEnter(PointerEventData data)
        {
            over = Usable;
            if (over && !data.pointerPress) SoundStage.Cue(UiCue.Hover);
        }

        private void Update()
        {
            float size = held ? 0.97f : 1f;
            if (!Mathf.Approximately(transform.localScale.x, size))
                transform.localScale = Vector3.one * Mathf.MoveTowards(transform.localScale.x, size, Time.unscaledDeltaTime * 0.5f);
            float target = over && Usable ? 1f : 0f;
            if (Mathf.Approximately(reach, target)) return;
            reach = Mathf.MoveTowards(reach, target, Time.unscaledDeltaTime * 7f);
            Apply();
        }

        private void Apply()
        {
            if (accent == null) return;
            float eased = reach * reach * (3f - 2f * reach);
            accent.anchorMin = new Vector2(accent.anchorMin.x, 0.5f - eased * 0.5f);
            accent.anchorMax = new Vector2(accent.anchorMax.x, 0.5f + eased * 0.5f);
        }
    }
}
