using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ARCombatArena.Core
{
    /// <summary>Applies the picture settings. Each preset is a Unity quality level with its own render pipeline asset.</summary>
    public static class GraphicsOptions
    {
        public static readonly string[] Names = { "LOW", "MEDIUM", "HIGH", "ULTRA" };

        public static int Current => QualitySettings.GetQualityLevel();

        /// <summary>A computer has a window and a choice of sizes; a phone always fills its screen.</summary>
        public static bool HasWindow => !Application.isMobilePlatform;

        /// <summary>A sensible preset for a device that has not been set up yet.</summary>
        public static int Suggested()
        {
            int memory = SystemInfo.graphicsMemorySize;
            if (Application.isMobilePlatform) return SystemInfo.systemMemorySize < 3500 ? 0 : SystemInfo.systemMemorySize < 5500 ? 1 : 2;
            return memory < 1500 ? 1 : memory < 6000 ? 2 : 3;
        }

        public static void Apply(GameSettings settings)
        {
            int level = settings.quality < 0 ? Suggested() : settings.quality;
            level = Mathf.Clamp(level, 0, QualitySettings.names.Length - 1);
            if (level != Current) QualitySettings.SetQualityLevel(level, true);
            QualitySettings.vSyncCount = HasWindow ? 1 : 0; // Without it a computer draws frames that are never shown.
        }

        public static Vector2Int[] Sizes()
        {
            var sizes = new List<Vector2Int>();
            if (HasWindow) sizes.AddRange(Screen.resolutions.Select(r => new Vector2Int(r.width, r.height)).Where(v => v.x >= 1024 && v.x > v.y));
            if (sizes.Count == 0) sizes.Add(new Vector2Int(Screen.width, Screen.height));
            return sizes.Distinct().OrderBy(v => v.x * v.y).ToArray();
        }

        public static void ApplyScreen(GameSettings settings)
        {
            if (!HasWindow || Application.isEditor) return;
            var native = Screen.currentResolution;
            int width = settings.resolutionWidth > 0 ? settings.resolutionWidth : native.width, height = settings.resolutionHeight > 0 ? settings.resolutionHeight : native.height;
            // A window as large as the screen would hide its own title bar.
            if (!settings.fullScreen && width >= native.width) { width = native.width * 4 / 5; height = native.height * 4 / 5; }
            Screen.SetResolution(width, height, settings.fullScreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }
    }
}
