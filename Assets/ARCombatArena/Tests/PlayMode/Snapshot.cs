using System.Collections;
using System.IO;
using UnityEngine;

namespace ARCombatArena.Tests
{
    /// <summary>Saves what the player would see, at the iPhone 14 Pro Max resolution, to TestResults/Shots.</summary>
    internal static class Snapshot
    {
        private const int Width = 2796, Height = 1290;

        public static IEnumerator Take(string name)
        {
            var camera = Camera.main;
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = new RenderMode[canvases.Length];
            for (int i = 0; i < canvases.Length; i++)
            {
                previous[i] = canvases[i].renderMode;
                if (!canvases[i].isRootCanvas) continue;
                canvases[i].renderMode = RenderMode.ScreenSpaceCamera; // Overlays are not drawn into a texture.
                canvases[i].worldCamera = camera;
                canvases[i].planeDistance = camera.nearClipPlane + 0.02f;
            }
            camera.targetTexture = target;
            yield return null;
            yield return new WaitForEndOfFrameOrNull();
            RenderTexture.active = target;
            var picture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            RenderTexture.active = null;
            Directory.CreateDirectory("TestResults/Shots");
            File.WriteAllBytes($"TestResults/Shots/{name}.png", picture.EncodeToPNG());
            Object.Destroy(picture);
            camera.targetTexture = null;
            for (int i = 0; i < canvases.Length; i++) if (canvases[i] != null) canvases[i].renderMode = previous[i];
            Object.Destroy(target);
        }

        // Batch mode never reaches the end of a frame, so one more plain frame is used instead.
        private sealed class WaitForEndOfFrameOrNull : CustomYieldInstruction
        {
            private readonly int frame = Time.frameCount;
            public override bool keepWaiting => Time.frameCount <= frame;
        }
    }
}
