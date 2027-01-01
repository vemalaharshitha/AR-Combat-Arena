using UnityEngine;

namespace ARCombatArena.UI
{
    /// <summary>The colours of every screen. Teal marks what can be used or is chosen, amber marks rewards and warnings; nothing else is coloured.</summary>
    public static class UiPalette
    {
        /// <summary>Obsidian graphite: backgrounds.</summary>
        public static readonly Color Void = new Color32(0x10, 0x15, 0x1B, 255);
        /// <summary>Deep midnight: panels.</summary>
        public static readonly Color Panel = new Color32(0x17, 0x24, 0x31, 245);
        public static readonly Color PanelActive = new Color32(0x22, 0x3A, 0x4A, 250);
        /// <summary>Gunmetal slate: edges, tracks and quiet buttons.</summary>
        public static readonly Color Line = new Color32(0x34, 0x42, 0x4E, 255);
        public static readonly Color Teal = new Color32(0x42, 0xBF, 0xC0, 255);
        public static readonly Color Amber = new Color32(0xD9, 0x9A, 0x55, 255);
        public static readonly Color Danger = new Color32(0xC9, 0x55, 0x4A, 255);
        public static readonly Color Text = new Color32(0xE8, 0xED, 0xF0, 255);
        public static readonly Color Muted = new Color32(0xA5, 0xB0, 0xB9, 255);

        public static Color Fade(Color colour, float alpha) { colour.a = alpha; return colour; }
    }
}
