using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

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
            var layers = new Dictionary<Transform, int>();
            // The interface is drawn after the picture effects, as it is on the phone: the finished 3D picture is its background.
            var scene = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var glass = new GameObject("SnapshotGlass").AddComponent<Camera>();
            glass.cullingMask = 1 << 5;
            glass.depth = camera.depth + 10;
            glass.clearFlags = CameraClearFlags.SolidColor;
            glass.targetTexture = target;
            glass.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            var back = new GameObject("SnapshotBack", typeof(Canvas), typeof(RawImage)) { layer = 5 }.GetComponent<Canvas>();
            back.renderMode = RenderMode.ScreenSpaceCamera;
            back.worldCamera = glass;
            back.planeDistance = 2f;
            back.sortingOrder = -1000;
            back.GetComponent<RawImage>().texture = scene;
            int mask = camera.cullingMask;
            camera.cullingMask &= ~(1 << 5);
            for (int i = 0; i < canvases.Length; i++)
            {
                previous[i] = canvases[i].renderMode;
                if (!canvases[i].isRootCanvas || previous[i] != RenderMode.ScreenSpaceOverlay) continue;
                canvases[i].renderMode = RenderMode.ScreenSpaceCamera; // Overlays are not drawn into a texture.
                canvases[i].worldCamera = glass;
                canvases[i].planeDistance = 1f;
                foreach (var t in canvases[i].GetComponentsInChildren<Transform>(true)) { layers[t] = t.gameObject.layer; t.gameObject.layer = 5; }
            }
            camera.targetTexture = scene;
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
            foreach (var pair in layers) if (pair.Key != null) pair.Key.gameObject.layer = pair.Value;
            camera.cullingMask = mask;
            Object.Destroy(glass.gameObject);
            Object.Destroy(back.gameObject);
            Object.Destroy(target);
            Object.Destroy(scene);
        }

        // Batch mode never reaches the end of a frame, so one more plain frame is used instead.
        private sealed class WaitForEndOfFrameOrNull : CustomYieldInstruction
        {
            private readonly int frame = Time.frameCount;
            public override bool keepWaiting => Time.frameCount <= frame;
        }
    }
}
