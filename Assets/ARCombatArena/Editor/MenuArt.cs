using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ARCombatArena.EditorTools
{
    /// <summary>Draws the game's logo, icons and button shapes from formulas, so the project owns all of its identity.</summary>
    internal static class MenuArt
    {
        private const string Dir = "Assets/ARCombatArena/Art/Textures/Identity/";

        public static Sprite Logo, Fade, Solo, Squad, Weapon, Shop, Person, Trophy, Gear, Close, Flag, Boss, Rise;

        public static void Generate()
        {
            Directory.CreateDirectory(Dir);
            if (!File.Exists(Dir + "Logo.png")) PaintLogo(); // Delete the picture to have it drawn again.
            Alpha("Fade", 256, 8, (x, y) => Mathf.Pow(1f - x / 256f, 1.35f));
            Alpha("Rise", 8, 256, (x, y) => Mathf.SmoothStep(0f, 1f, 1f - y / 256f));

            Icon("Solo", p => Mathf.Min(Mathf.Abs(p.magnitude - 0.55f) - 0.07f, Mathf.Min(Ticks(p), p.magnitude - 0.11f)));
            Icon("Squad", p => Mathf.Min(Figure(p - new Vector2(0, 0.02f), 1f), Mathf.Min(Mathf.Max(Figure(p - new Vector2(-0.52f, -0.02f), 0.78f), 0.1f - Figure(p - new Vector2(0, 0.02f), 1f)),
                Mathf.Max(Figure(p - new Vector2(0.52f, -0.02f), 0.78f), 0.1f - Figure(p - new Vector2(0, 0.02f), 1f)))));
            Icon("Weapon", p =>
            {
                float gun = Mathf.Min(Box(p, -0.5f, -0.02f, 0.45f, 0.24f), Box(p, 0.45f, 0.07f, 0.85f, 0.17f));
                gun = Mathf.Min(gun, Box(p, -0.88f, -0.14f, -0.56f, 0.2f));
                gun = Mathf.Min(gun, Box(p, -0.3f, 0.3f, 0.1f, 0.4f));
                gun = Mathf.Min(gun, Mathf.Max(Mathf.Abs(p.x + 0.34f - p.y * 0.3f) - 0.085f, Mathf.Max(p.y, -p.y - 0.4f)));
                return Mathf.Min(gun, Mathf.Max(Mathf.Abs(p.x - 0.1f + p.y * 0.25f) - 0.1f, Mathf.Max(p.y, -p.y - 0.46f)));
            });
            Icon("Shop", p =>
            {
                float bag = Cut(p, -0.6f, -0.72f, 0.6f, 0.3f, 0.16f);
                float handle = Mathf.Max(Mathf.Abs((p - new Vector2(0, 0.3f)).magnitude - 0.33f) - 0.06f, 0.3f - p.y);
                return Mathf.Min(Mathf.Max(bag, -Box(p, -0.3f, -0.02f, 0.3f, 0.1f)), handle);
            });
            Icon("Person", p => Figure(p, 1.15f));
            Icon("Trophy", p =>
            {
                float cup = Mathf.Max(Mathf.Abs(p.x) - 0.42f + Mathf.Max(0, 0.15f - p.y) * 0.7f, Mathf.Max(p.y - 0.68f, -p.y - 0.18f));
                float ears = Mathf.Max(Mathf.Abs((new Vector2(Mathf.Abs(p.x), p.y) - new Vector2(0.45f, 0.38f)).magnitude - 0.22f) - 0.055f, 0.42f - Mathf.Abs(p.x));
                return Mathf.Min(Mathf.Min(cup, ears), Mathf.Min(Box(p, -0.08f, -0.5f, 0.08f, -0.1f), Box(p, -0.36f, -0.68f, 0.36f, -0.5f)));
            });
            Icon("Gear", p =>
            {
                float a = Mathf.Atan2(p.y, p.x) / (Mathf.PI * 2f) * 8f, tooth = Mathf.Abs(Mathf.Repeat(a, 1f) - 0.5f);
                return Mathf.Max(p.magnitude - Mathf.Lerp(0.72f, 0.54f, Mathf.Clamp01((tooth - 0.2f) * 14f)), 0.24f - p.magnitude);
            });
            Icon("Close", p => Mathf.Max(Mathf.Min(Mathf.Abs(p.x - p.y), Mathf.Abs(p.x + p.y)) / 1.414f - 0.07f, Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) - 0.5f));
            Icon("Flag", p => Mathf.Min(Box(p, -0.56f, -0.8f, -0.44f, 0.8f), Mathf.Max(Box(p, -0.4f, -0.02f, 0.62f, 0.72f), (p.x - 0.3f) - Mathf.Abs(p.y - 0.35f) * 0.9f)));
            Icon("Boss", p =>
            {
                float hex = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.x) * 0.5f + Mathf.Abs(p.y) * 0.866f);
                var q = new Vector2(Mathf.Abs(p.x), p.y);
                float eye = Mathf.Max(Box(q, 0.1f, -0.02f, 0.46f, 0.24f), q.y - 0.06f - q.x * 0.4f);
                return Mathf.Max(hex - 0.74f, -Mathf.Min(eye, Box(p, -0.22f, -0.44f, 0.22f, -0.34f)));
            });
            AssetDatabase.Refresh();

            Flag = Import("Flag", Vector4.zero, true); Boss = Import("Boss", Vector4.zero, true);
            Logo = Import("Logo", Vector4.zero, true);
            Rise = Import("Rise", Vector4.zero);
            Fade = Import("Fade", Vector4.zero);
            Solo = Import("Solo", Vector4.zero, true); Squad = Import("Squad", Vector4.zero, true); Weapon = Import("Weapon", Vector4.zero, true); Shop = Import("Shop", Vector4.zero, true);
            Person = Import("Person", Vector4.zero, true); Trophy = Import("Trophy", Vector4.zero, true); Gear = Import("Gear", Vector4.zero, true); Close = Import("Close", Vector4.zero, true);
        }

        // ---- Shapes: negative inside ----

        private static float Box(Vector2 p, float x0, float y0, float x1, float y1) => Mathf.Max(Mathf.Max(x0 - p.x, p.x - x1), Mathf.Max(y0 - p.y, p.y - y1));

        // A box with all corners cut off at 45 degrees.
        private static float Cut(Vector2 p, float x0, float y0, float x1, float y1, float cut) => Cut(p, x0, y0, x1, y1, cut, cut, cut, cut);

        private static float Cut(Vector2 p, float x0, float y0, float x1, float y1, float topLeft, float topRight, float bottomLeft, float bottomRight)
        {
            const float k = 0.7071f;
            float d = Box(p, x0, y0, x1, y1);
            d = Mathf.Max(d, (topLeft - (p.x - x0) - (y1 - p.y)) * k);
            d = Mathf.Max(d, (topRight - (x1 - p.x) - (y1 - p.y)) * k);
            d = Mathf.Max(d, (bottomLeft - (p.x - x0) - (p.y - y0)) * k);
            return Mathf.Max(d, (bottomRight - (x1 - p.x) - (p.y - y0)) * k);
        }

        private static float Stroke(Vector2 p, Vector2 a, Vector2 b, float width)
        {
            var d = (b - a).normalized;
            return Mathf.Abs((p.x - a.x) * d.y - (p.y - a.y) * d.x) - width / 2f;
        }

        private static float Ticks(Vector2 p)
        {
            float a = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)), b = Mathf.Min(Mathf.Abs(p.x), Mathf.Abs(p.y));
            return Mathf.Max(b - 0.065f, Mathf.Max(0.42f - a, a - 0.86f));
        }

        private static float Figure(Vector2 p, float size)
        {
            p /= size;
            float head = (p - new Vector2(0, 0.36f)).magnitude - 0.25f;
            return Mathf.Min(head, Cut(p, -0.46f, -0.66f, 0.46f, 0.04f, 0.26f, 0.26f, 0.04f, 0.04f)) * size;
        }

        // ---- Logo ----

        private const float T = 0.2f; // Stroke width, with letters one unit high.

        private static float Letter(char c, Vector2 p)
        {
            switch (c)
            {
                case 'A': return Mathf.Max(Cut(p, 0, 0, 0.86f, 1, 0.26f, 0.26f, 0, 0), Mathf.Max(-Box(p, T, -1, 0.86f - T, 0.24f), -Cut(p, T, 0.42f, 0.86f - T, 1 - T, 0.14f, 0.14f, 0, 0)));
                case 'R': return Mathf.Min(Mathf.Min(Mathf.Max(Cut(p, 0, 0.34f, 0.82f, 1, 0, 0.2f, 0, 0.2f), -Cut(p, T, 0.52f, 0.82f - T, 1 - T, 0, 0.08f, 0, 0.08f)), Box(p, 0, 0, T, 1)),
                    Mathf.Max(Stroke(p, new Vector2(0.4f, 0.4f), new Vector2(0.72f, 0), 0.22f), Box(p, 0.2f, 0, 1, 0.4f)));
                case 'C': return Mathf.Max(Cut(p, 0, 0, 0.8f, 1, 0.24f, 0, 0.24f, 0), -Cut(p, T, T, 2, 1 - T, 0.1f, 0, 0.1f, 0));
                case 'O': return Mathf.Max(Cut(p, 0, 0, 0.88f, 1, 0.24f), -Cut(p, T, T, 0.88f - T, 1 - T, 0.1f));
                case 'M': return Mathf.Min(Mathf.Min(Box(p, 0, 0, T, 1), Box(p, 1.06f - T, 0, 1.06f, 1)),
                    Mathf.Max(Mathf.Min(Stroke(p, new Vector2(0.1f, 1), new Vector2(0.53f, 0.36f), 0.21f), Stroke(p, new Vector2(0.96f, 1), new Vector2(0.53f, 0.36f), 0.21f)), Box(p, 0, 0.3f, 1.06f, 1)));
                case 'B': return Mathf.Max(Mathf.Min(Cut(p, 0, 0, 0.84f, 0.56f, 0, 0.16f, 0, 0.2f), Cut(p, 0, 0.46f, 0.8f, 1, 0, 0.2f, 0, 0.14f)),
                    -Mathf.Min(Cut(p, T, T - 0.01f, 0.84f - T, 0.42f, 0, 0.06f, 0, 0.08f), Cut(p, T, 0.6f, 0.8f - T, 1.01f - T, 0, 0.08f, 0, 0.06f)));
                case 'T': return Mathf.Min(Box(p, 0, 1 - T, 0.8f, 1), Box(p, 0.4f - T / 2, 0, 0.4f + T / 2, 1));
                case 'E': return Mathf.Min(Box(p, 0, 0, T, 1), Mathf.Min(Box(p, 0, 0, 0.74f, T), Mathf.Min(Box(p, 0, 1 - T, 0.74f, 1), Box(p, 0, 0.41f, 0.64f, 0.59f))));
                case 'N': return Mathf.Min(Mathf.Min(Box(p, 0, 0, T, 1), Box(p, 0.9f - T, 0, 0.9f, 1)), Mathf.Max(Stroke(p, new Vector2(0.1f, 1), new Vector2(0.8f, 0), 0.24f), Box(p, 0, 0, 0.9f, 1)));
                default: return 1f;
            }
        }

        private static float Width(char c) => c == 'M' ? 1.06f : c == 'O' ? 0.88f : c == 'N' ? 0.9f : c == 'A' ? 0.86f : c == 'B' ? 0.84f : c == 'R' ? 0.84f : c == 'E' ? 0.74f : c == ' ' ? 0.2f : 0.8f;

        private static float Word(string word, Vector2 p, float gap)
        {
            p.x -= p.y * 0.14f; // Leans forward.
            float best = 1f, x = 0f;
            foreach (char c in word)
            {
                float wide = Width(c);
                if (p.x > x - 0.2f && p.x < x + wide + 0.2f) best = Mathf.Min(best, Letter(c, new Vector2(p.x - x, p.y)));
                x += wide + gap;
            }
            return best;
        }

        // The gate emblem, then AR COMBAT over ARENA.
        private static void PaintLogo()
        {
            const int w = 2048, h = 768;
            const float unit = 234f;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color[w * h];
            System.Threading.Tasks.Parallel.For(0, h, y =>
            {
                for (int x = 0; x < w; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float first = Word("COMBAT", (p - new Vector2(604, 392)) / unit, 0.13f) * unit;
                    float second = Word("ARENA", (p - new Vector2(566, 118)) / unit, 0.13f) * unit;
                    // The emblem: a cut steel frame in two halves with an amber key between them.
                    var c = new Vector2(p.x - 288, p.y - 378) / 262f;
                    float hull = Cut(c, -0.94f, -0.94f, 0.94f, 0.94f, 0.42f), body = Mathf.Max(hull, -Cut(c, -0.76f, -0.76f, 0.76f, 0.76f, 0.345f));
                    float split = Mathf.Abs(c.x + c.y * 0.35f - 0.12f) - 0.05f;
                    bool key = c.y > 0 && c.x > 0.1f && c.x < 0.62f;
                    float ring = Mathf.Max(body, -split) * 262f;
                    float inner = Mathf.Max(Cut(c, -0.68f, -0.68f, 0.68f, 0.68f, 0.31f), -Cut(c, -0.655f, -0.655f, 0.655f, 0.655f, 0.3f)) * 262f;
                    float mark = Word("AR", (new Vector2(p.x - 288, p.y - 378) + new Vector2(133, 72)) / 145f, 0.14f) * 145f;

                    float letters = Mathf.Clamp01(0.5f - Mathf.Min(first, second)), ringA = Mathf.Clamp01(0.5f - ring), innerA = Mathf.Clamp01(0.5f - inner), markA = Mathf.Clamp01(0.5f - mark);
                    // Satin steel: a slight fall of light and a lit upper edge, no glow.
                    float row = Mathf.Repeat(p.y > 372 ? p.y - 392 : p.y - 118, unit) / unit;
                    float metal = Mathf.Lerp(0.74f, 0.94f, row) + (Mathf.PerlinNoise(p.x * 0.004f, p.y * 0.9f) - 0.5f) * 0.05f;
                    metal = Mathf.Lerp(metal, 1f, Mathf.Clamp01(1f + Mathf.Min(first, second) / 4f) * 0.5f);
                    var colour = new Color(metal * 0.965f, metal * 0.985f, metal);
                    float alpha = letters;
                    float plate = 0.5f + 0.16f * c.y + (Mathf.PerlinNoise(p.x * 0.9f, p.y * 0.004f) - 0.5f) * 0.05f;
                    if (ringA > alpha) { colour = key ? new Color(0.85f, 0.604f, 0.333f) : new Color(plate * 0.94f, plate * 1.02f, plate * 1.08f); alpha = ringA; }
                    if (innerA > alpha) { colour = new Color(0.259f, 0.749f, 0.753f); alpha = innerA; }
                    if (markA > alpha) { colour = new Color(0.91f, 0.93f, 0.94f); alpha = markA; }
                    colour.a = alpha;
                    pixels[y * w + x] = colour;
                }
            });
            texture.SetPixels(pixels);
            File.WriteAllBytes(Dir + "Logo.png", texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }

        // ---- Files ----

        private static void Icon(string name, Func<Vector2, float> distance) =>
            Alpha(name, 128, 128, (x, y) => Mathf.Clamp01(0.5f - distance(new Vector2(x - 64f, y - 64f) / 62f) * 62f));

        private static void Alpha(string name, int w, int h, Func<float, float, float> alpha)
        {
            if (File.Exists(Dir + name + ".png")) return;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) texture.SetPixel(x, y, new Color(1, 1, 1, alpha(x + 0.5f, y + 0.5f)));
            File.WriteAllBytes(Dir + name + ".png", texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }

        internal static Sprite Import(string name, Vector4 border, bool mips = false, bool art = false)
        {
            string path = Dir + name + (art ? ".jpg" : ".png");
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = border;
            importer.alphaIsTransparency = !art;
            importer.mipmapEnabled = mips;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = art ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>A picture of one object with nothing behind it. Two renders, on black and on white, tell how clear each pixel is.</summary>
        public static Sprite Cutout(Camera camera, string name, int w, int h)
        {
            var shots = new Color[2][];
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.aspect = (float)w / h;
            for (int i = 0; i < 2; i++)
            {
                camera.backgroundColor = i == 0 ? Color.black : Color.white;
                var target = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                var shot = new Texture2D(w, h, TextureFormat.RGB24, false);
                shot.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                shots[i] = shot.GetPixels();
                RenderTexture.active = null;
                camera.targetTexture = null;
                UnityEngine.Object.DestroyImmediate(shot);
                UnityEngine.Object.DestroyImmediate(target);
            }
            var pixels = new Color[w * h];
            for (int i = 0; i < pixels.Length; i++)
            {
                Color black = shots[0][i], white = shots[1][i];
                float a = Mathf.Clamp01(1f - (white.g - black.g));
                pixels[i] = a < 0.01f ? Color.clear : new Color(black.r / a, black.g / a, black.b / a, a);
            }
            var picture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            picture.SetPixels(pixels);
            File.WriteAllBytes(Dir + name + ".png", picture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(picture);
            AssetDatabase.Refresh();
            return Import(name, Vector4.zero, true);
        }

        /// <summary>A picture of the real 3D scene, for the loading and secondary screens.</summary>
        public static Sprite Art(Camera camera, string name)
        {
            var target = new RenderTexture(1864, 860, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            camera.targetTexture = target;
            camera.aspect = 1864f / 860f;
            camera.Render();
            camera.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(1864, 860, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, 1864, 860), 0, 0);
            File.WriteAllBytes(Dir + name + ".jpg", picture.EncodeToJPG(92));
            RenderTexture.active = null;
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(picture);
            UnityEngine.Object.DestroyImmediate(target);
            AssetDatabase.Refresh();
            return Import(name, Vector4.zero, false, true);
        }
    }
}
