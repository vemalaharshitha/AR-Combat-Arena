using UnityEngine;
using UnityEngine.EventSystems;

namespace ARCombatArena.Combat
{
    /// <summary>A thumb stick for walking in a virtual arena on a phone. It stays hidden where the player really walks.</summary>
    public sealed class TouchStick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform knob;

        private int pointer = int.MinValue;

        /// <summary>Direction and strength, at most 1 long.</summary>
        public Vector2 Value { get; private set; }

        public void OnPointerDown(PointerEventData data)
        {
            if (pointer != int.MinValue) return;
            pointer = data.pointerId;
            OnDrag(data);
        }

        public void OnDrag(PointerEventData data)
        {
            if (data.pointerId != pointer) return;
            var area = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, data.position, data.pressEventCamera, out var local)) return;
            Set(Vector2.ClampMagnitude((local - area.rect.center) / (area.rect.width * 0.5f), 1f));
        }

        public void OnPointerUp(PointerEventData data) { if (data.pointerId == pointer) Release(); }

        private void OnDisable() => Release();
        private void OnApplicationFocus(bool focused) { if (!focused) Release(); }

        private void Release()
        {
            pointer = int.MinValue;
            Set(Vector2.zero);
        }

        private void Set(Vector2 value)
        {
            Value = value;
            if (knob != null) knob.anchoredPosition = value * (((RectTransform)transform).rect.width * 0.32f);
        }
    }
}
