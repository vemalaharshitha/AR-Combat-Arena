using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ARCombatArena.EditorTools
{
    /// <summary>Generates the interface shapes, so the project needs no third-party UI art.</summary>
    public static class UiSprites
    {
        private const string Dir = "Assets/ARCombatArena/Art/Textures/UI/";

        public static Sprite Panel { get; private set; }
        public static Sprite Outline { get; private set; }
        public static Sprite Glow { get; private set; }
        public static Texture2D Grid { get; private set; }

        public static void Generate()
        {
            Directory.CreateDirectory(Dir);
            Write("Panel", 96, (x, y) => Mathf.Clamp01(0.5f - CutCorner(x, y, 96, 24)));
            Write("Outline", 96, (x, y) => Mathf.Clamp01(1.75f - Mathf.Abs(CutCorner(x, y, 96, 24) + 1.75f)));
            Write("Glow", 256, (x, y) =>
            {
                float r = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, y), new Vector2(128, 128)) / 128f);
                return r * r * (3f - 2f * r);
            });
            Write("Grid", 128, (x, y) =>
            {
                float line = Mathf.Min(Mathf.Min(x, 128 - x), Mathf.Min(y, 128 - y));
                float cross = Mathf.Max(Mathf.Min(x, 128 - x), Mathf.Min(y, 128 - y));
                return line < 1f ? (cross < 8f ? 1f : 0.35f) : 0f;
            });
            AssetDatabase.Refresh();

            Panel = ImportSprite("Panel", 32);
            Outline = ImportSprite("Outline", 32);
            Glow = ImportSprite("Glow", 0);

            var grid = (TextureImporter)AssetImporter.GetAtPath(Dir + "Grid.png");
            grid.textureType = TextureImporterType.Default;
            grid.wrapMode = TextureWrapMode.Repeat;
            grid.alphaIsTransparency = true;
            grid.SaveAndReimport();
            Grid = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "Grid.png");
        }

        // Signed distance to a square whose top-left and bottom-right corners are cut diagonally.
        private static float CutCorner(float x, float y, float size, float cut)
        {
            float box = Mathf.Max(Mathf.Max(-x, x - size), Mathf.Max(-y, y - size));
            float topLeft = (cut - (x + (size - y))) / Mathf.Sqrt(2f);
            float bottomRight = (cut - ((size - x) + y)) / Mathf.Sqrt(2f);
            return Mathf.Max(box, Mathf.Max(topLeft, bottomRight));
        }

        private static void Write(string name, int size, Func<float, float, float> alpha)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha(x + 0.5f, y + 0.5f)));
            File.WriteAllBytes(Dir + name + ".png", texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }

        private static Sprite ImportSprite(string name, int border)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Dir + name + ".png");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = Vector4.one * border;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(Dir + name + ".png");
        }
    }
}
