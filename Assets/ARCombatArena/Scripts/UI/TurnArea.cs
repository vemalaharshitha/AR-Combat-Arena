using UnityEngine;
using UnityEngine.EventSystems;

namespace ARCombatArena.UI
{
    /// <summary>Dragging across this area turns the hero around.</summary>
    public sealed class TurnArea : MonoBehaviour, IDragHandler
    {
        [SerializeField] private MenuStage stage;
        public void OnDrag(PointerEventData data) => stage.Turn(-data.delta.x * 360f / Screen.width);
    }
}
