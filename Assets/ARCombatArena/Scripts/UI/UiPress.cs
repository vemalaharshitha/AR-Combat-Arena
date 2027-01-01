using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ARCombatArena.UI
{
    /// <summary>Makes a button give way under the finger.</summary>
    public sealed class UiPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private Selectable button;
        private bool held;

        private void Awake() => button = GetComponent<Selectable>();
        private void OnDisable() { held = false; transform.localScale = Vector3.one; }

        public void OnPointerDown(PointerEventData data) => held = button == null || button.interactable;
        public void OnPointerUp(PointerEventData data) => held = false;
        public void OnPointerExit(PointerEventData data) => held = false;

        private void Update()
        {
            float target = held ? 0.955f : 1f;
            if (!Mathf.Approximately(transform.localScale.x, target))
                transform.localScale = Vector3.one * Mathf.MoveTowards(transform.localScale.x, target, Time.unscaledDeltaTime * 0.6f);
        }
    }
}
