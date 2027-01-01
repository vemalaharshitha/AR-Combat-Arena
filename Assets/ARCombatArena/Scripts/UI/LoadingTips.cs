using TMPro;
using UnityEngine;

namespace ARCombatArena.UI
{
    /// <summary>Shows one short tip each time the loading screen appears.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LoadingTips : MonoBehaviour
    {
        // Every tip describes something the game really does.
        private static readonly string[] Tips =
        {
            "Robots glow red just before they attack. Move when you see it.",
            "The Warden's core opens after each attack. That is when it takes the most damage.",
            "Your shield recharges when you avoid damage for a few seconds.",
            "Scan slowly in AR. The game keeps robots out of furniture it has seen.",
            "Each robot you destroy gives you ammunition back.",
            "In Data Recovery, walk to a core to take it at once, or hold your aim on it from a distance.",
            "No space for AR? Every solo mode can also be played in the Foundry."
        };

        [SerializeField] private CanvasGroup overlay;
        private TMP_Text label;
        private bool visible;
        private int next;

        private void Awake() { label = GetComponent<TMP_Text>(); next = Random.Range(0, Tips.Length); }

        private void Update()
        {
            bool now = overlay.alpha > 0f;
            if (now && !visible) label.text = Tips[next = (next + 1) % Tips.Length];
            visible = now;
        }
    }
}
