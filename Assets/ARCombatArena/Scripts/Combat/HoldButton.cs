using UnityEngine;
using UnityEngine.EventSystems;

namespace ARCombatArena.Combat
{
    /// <summary>A button that stays active for as long as a finger rests on it.</summary>
    public sealed class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform visual;

        private int pointer = int.MinValue;

        public bool Held { get; private set; }

        public void OnPointerDown(PointerEventData data)
        {
            if (Held) return;
            pointer = data.pointerId;
            Set(true);
        }

        public void OnPointerUp(PointerEventData data) { if (data.pointerId == pointer) Set(false); }

        private void OnDisable() => Set(false);
        private void OnApplicationFocus(bool focused) { if (!focused) Set(false); }

        private void Set(bool held)
        {
            Held = held;
            if (visual != null) visual.localScale = Vector3.one * (held ? 0.92f : 1f);
        }
    }
}
