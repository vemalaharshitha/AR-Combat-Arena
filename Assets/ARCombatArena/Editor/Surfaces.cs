using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace ARCombatArena.EditorTools
{
    /// <summary>
    /// Paints original, seamless surface textures (colour, normal, metal and gloss, light) and the sky.
    /// They are written once; raise <see cref="Version"/> after changing a recipe.
    /// </summary>
    internal static class Surfaces
    {
        private const int Version = 7;
        private const string Dir = "Assets/ARCombatArena/Art/Textures/Surfaces";
        private const string MaterialDir = "Assets/ARCombatArena/Art/Materials/Stage";
        private const int Size = 1024;

        private struct Texel
        {
            public float Height, Shade, Metal, Gloss;
            public Color Light;
        }

        public static void Generate()
        {
            string stamp = $"{Dir}/version.txt";
            if (File.Exists(stamp) && File.ReadAllText(stamp) == Version.ToString()) return;
            Directory.CreateDirectory(Dir);
            var plates = Plates(5, 70, 11);
            Paint("Paint", 5f, false, (x, y) => Armour(plates, x, y, false));
            Paint("Steel", 5f, false, (x, y) => Armour(plates, x, y, true));
            var slabs = Plates(2, 480, 3);
            Paint("Ground", 7f, false, (x, y) => Ground(slabs, x, y));
            Paint("Facade", 9f, true, Facade);
            Paint("Glass", 5f, true, Curtain);
            Paint("Cloth", 4f, false, (x, y) =>
            {
                float weave = Mathf.Sin(x * Mathf.PI * 2 / 16f) * Mathf.Sin(y * Mathf.PI * 2 / 16f);
                float fold = Fbm(x, y, 4, 4, 77);
                return new Texel { Height = weave * 0.12f + fold * 0.3f, Shade = 0.8f + fold * 0.25f + weave * 0.05f, Metal = 0, Gloss = 0.45f + fold * 0.15f };
            });
            PaintSky();
            AssetDatabase.Refresh();
            foreach (var name in new[] { "Paint", "Steel", "Ground", "Facade", "Glass", "Cloth" })
            {
                Import(name + "_Colour", true, false);
                Import(name + "_Normal", false, true);
                Import(name + "_Mask", false, false);
            }
            Import("Facade_Light", true, false);
            Import("Glass_Light", true, false);
            var sky = Import("Sky", true, false);
            sky.maxTextureSize = 4096;
            sky.wrapModeV = TextureWrapMode.Clamp;
            sky.mipmapEnabled = false;
            sky.SaveAndReimport();
            File.WriteAllText(stamp, Version.ToString());
        }

        /// <param name="tilesPerMetre">How often the texture repeats.</param>
        public static Material Material(string name, string surface, Color tint, float gloss, float tilesPerMetre, float bump = 1f, Color light = default)
        {
            string path = $"{MaterialDir}/{name}.mat";
            Directory.CreateDirectory(MaterialDir);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true };
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Smoothness", gloss);
            if (surface != null)
            {
                material.SetTexture("_BaseMap", Load(surface + "_Colour"));
                material.SetTextureScale("_BaseMap", Vector2.one * tilesPerMetre);
                material.SetTexture("_BumpMap", Load(surface + "_Normal"));
                material.SetFloat("_BumpScale", bump);
                material.EnableKeyword("_NORMALMAP");
                material.SetTexture("_MetallicGlossMap", Load(surface + "_Mask"));
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            if (light.maxColorComponent > 0)
            {
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                material.SetColor("_EmissionColor", light);
                if (surface == "Facade" || surface == "Glass") material.SetTexture("_EmissionMap", Load(surface + "_Light"));
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        public static Material Sky()
        {
            string path = $"{MaterialDir}/Sky.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Directory.CreateDirectory(MaterialDir);
                material = new Material(Shader.Find("Skybox/Panoramic"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_MainTex", Load("Sky"));
            material.SetFloat("_Exposure", 0.95f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Texture2D Load(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dir}/{name}.png");

        // ---- Recipes ----

        private static Texel Armour((float edge, float value)[] plates, int x, int y, bool steel)
        {
            var (edge, value) = plates[y * Size + x];
            float broad = Fbm(x, y, 6, 4, 21), fine = Fbm(x, y, 90, 2, 5);
            float groove = Mathf.Clamp01(1f - edge / 3.5f);
            // Long thin scratches in two directions.
            float scratch = Mathf.Pow(Mathf.Clamp01(Noise(x * 0.5f + y * 6f, y * 0.5f - x * 0.02f, 512, 41) - 0.86f) * 7f, 2f);
            float wear = Mathf.Clamp01((1f - Mathf.Abs(edge - 6f) / 5f)) * Mathf.Clamp01((broad - 0.52f) * 5f);
            float bare = steel ? 1f : Mathf.Clamp01(wear + scratch * 0.35f);
            return new Texel
            {
                Height = value * 0.25f - groove * 0.75f + fine * 0.035f - scratch * 0.05f,
                Shade = Mathf.Lerp(0.78f + value * 0.12f + broad * 0.12f, 1f, bare * 0.6f) * (1f - groove * 0.65f),
                Metal = steel ? 1f : bare * 0.9f,
                Gloss = Mathf.Clamp01((steel ? 0.72f : 0.62f) + (broad - 0.5f) * 0.45f + (fine - 0.5f) * 0.12f - groove * 0.4f)
            };
        }

        private static Texel Ground((float edge, float value)[] slabs, int x, int y)
        {
            var (edge, value) = slabs[y * Size + x];
            float broad = Fbm(x, y, 3, 5, 61), grain = Fbm(x, y, 128, 2, 62);
            float crack = Mathf.Clamp01(1f - Mathf.Abs(Fbm(x, y, 7, 5, 63) - 0.5f) * 90f) * Mathf.Clamp01((broad - 0.45f) * 6f);
            float seam = Mathf.Clamp01(1f - edge / 4f);
            float puddle = Step(0.31f, 0.275f, broad); // Water gathers where the ground is low.
            float dry = 1f - puddle;
            return new Texel
            {
                Height = (broad * 0.35f + grain * 0.022f - crack * 0.3f - seam * 0.5f + value * 0.06f) * dry,
                Shade = Mathf.Lerp(0.3f, 0.52f + value * 0.14f + grain * 0.28f + broad * 0.14f, dry) * (1f - 0.6f * Mathf.Max(crack, seam) * dry),
                Metal = 0f,
                Gloss = Mathf.Lerp(0.93f, 0.3f + broad * 0.2f, dry)
            };
        }

        // Four storeys by eight window bays.
        private static Texel Facade(int x, int y)
        {
            const int floor = Size / 4, bay = Size / 8;
            int column = x / bay, storey = y / floor;
            float u = (x % bay) / (float)bay, v = (y % floor) / (float)floor;
            float frame = Mathf.Min(Mathf.Min(u - 0.025f, 0.975f - u), Mathf.Min(v - 0.1f, 0.95f - v) * 2f);
            float glass = Mathf.Clamp01(frame * 60f);
            float dirt = Fbm(x, y, 5, 5, 31), streak = Fbm(x, y * 0.08f, 64, 3, 33);
            float band = Mathf.Clamp01(1f - Mathf.Abs(v - 0.06f) * 40f);
            float mullion = Mathf.Clamp01(1f - Mathf.Abs(u - 0.5f) * 50f) * glass;
            float chance = Hash(column, storey, 91);
            var light = Color.black;
            if (chance > 0.8f)
            {
                float fade = Mathf.Lerp(0.3f, 1f, v) * (0.4f + 0.6f * Hash(column, storey, 92)) * (0.7f + 0.3f * Fbm(x, y, 24, 2, 94));
                light = (chance > 0.95f ? new Color(0.62f, 0.74f, 0.85f) : new Color(1f, 0.76f, 0.5f)) * 0.55f * fade * glass * (1f - mullion);
            }
            return new Texel
            {
                Height = -glass * 0.9f - band * 0.35f + mullion * 0.5f + dirt * 0.1f,
                Shade = Mathf.Lerp((0.55f + dirt * 0.3f) * (0.72f + 0.4f * streak), 0.3f, glass) * (1f - band * 0.35f),
                Metal = glass * 0.7f,
                Gloss = Mathf.Lerp(0.3f + dirt * 0.15f, 0.93f - dirt * 0.12f, glass),
                Light = light
            };
        }

        // A curtain wall: four storeys by twelve panes, with a solid band at each floor.
        private static Texel Curtain(int x, int y)
        {
            const int floor = Size / 4;
            float bays = x * 12f / Size;
            int column = (int)bays, storey = y / floor;
            float u = bays - column, v = (y % floor) / (float)floor;
            float bar = Mathf.Clamp01(1f - Mathf.Min(u, 1f - u) * 30f), rail = Mathf.Clamp01(1f - Mathf.Abs(v - 0.24f) * 70f) + Mathf.Clamp01(1f - Mathf.Abs(v - 0.985f) * 70f);
            float frame = Mathf.Clamp01(bar + rail), solid = v < 0.24f ? 1f : 0f, tilt = Hash(column, storey, 51) - 0.5f;
            float dirt = Fbm(x, y, 6, 4, 52);
            var light = Color.black;
            float chance = Hash(column / 2, storey, 53);
            if (solid == 0f && chance > 0.84f)
                light = (chance > 0.96f ? new Color(0.62f, 0.74f, 0.85f) : new Color(1f, 0.78f, 0.54f)) * (0.42f * (0.45f + 0.55f * Hash(column / 2, storey, 54)) * Mathf.Lerp(0.35f, 1f, v) * (1f - frame));
            return new Texel
            {
                Height = frame * 0.7f + solid * 0.12f + tilt * 0.06f * u,
                Shade = Mathf.Lerp(solid > 0f ? 0.36f + dirt * 0.14f : 0.24f + tilt * 0.06f, 0.62f, frame),
                Metal = Mathf.Lerp(solid > 0f ? 0.4f : 0.75f, 0.9f, frame),
                Gloss = Mathf.Lerp(solid > 0f ? 0.62f : 0.94f - dirt * 0.07f, 0.6f, frame),
                Light = light
            };
        }

        private static void PaintSky()
        {
            const int w = 4096, h = 2048;
            var pixels = new Color[w * h];
            Color zenith = new Color(0.035f, 0.06f, 0.11f), middle = new Color(0.11f, 0.17f, 0.25f), low = new Color(0.37f, 0.36f, 0.38f), horizon = new Color(0.9f, 0.56f, 0.34f);
            Parallel.For(0, h, y =>
            {
                float up = (y / (float)h - 0.5f) * 2f; // -1 straight down, 0 horizon, 1 straight up.
                for (int x = 0; x < w; x++)
                {
                    float around = Mathf.Abs(Mathf.DeltaAngle(x * 360f / w, 90f)) / 180f; // The sun stands at the end of the street.
                    float e = Mathf.Max(up, 0f);
                    var c = Color.Lerp(middle, zenith, Step(0.1f, 0.75f, e));
                    c = Color.Lerp(Color.Lerp(low, middle, around * 0.8f), c, Step(0f, 0.28f, e));
                    float glow = Mathf.Exp(-e * 11f) * Mathf.Exp(-around * 3.2f);
                    c += horizon * glow * 0.6f;
                    float sun = new Vector2(around * 2f, e - 0.06f).magnitude;
                    c += new Color(1f, 0.75f, 0.45f) * (Mathf.Exp(-sun * 20f) * 1.3f);
                    // Long, flat clouds lit from below near the sun.
                    float stretch = 1f / (e * 1.6f + 0.18f);
                    float cloud = FbmX(x / (float)w * 20f, e * stretch * 14f, 20, 7, 7);
                    float cover = Step(0.46f, 0.72f, cloud) * Step(0.005f, 0.05f, e) * Step(0.95f, 0.45f, e);
                    var body = Color.Lerp(new Color(0.11f, 0.13f, 0.17f), new Color(0.72f, 0.46f, 0.34f), Mathf.Clamp01(glow * 2.1f + Mathf.Exp(-around * 4f) * 0.3f * (1f - e)));
                    float rim = Mathf.Clamp01(1f - Mathf.Abs(cloud - 0.53f) * 16f) * Mathf.Exp(-around * 3f) * 0.35f;
                    c = Color.Lerp(c, body, cover * 0.7f) + new Color(0.9f, 0.6f, 0.42f) * (rim * 0.6f) * Step(0.01f, 0.08f, e);
                    if (up < 0f) c = Color.Lerp(c, new Color(0.03f, 0.035f, 0.05f), Step(0f, 0.12f, -up));
                    c.r = Mathf.LinearToGammaSpace(c.r); c.g = Mathf.LinearToGammaSpace(c.g); c.b = Mathf.LinearToGammaSpace(c.b); c.a = 1f;
                    // Dither, or the smooth gradient shows bands.
                    float d = (Hash(x, y, 9) - 0.5f) / 255f;
                    pixels[y * w + x] = new Color(c.r + d, c.g + d, c.b + d, 1f);
                }
            });
            Save("Sky", w, h, pixels);
        }

        /// <summary>0 before the first edge, 1 after the second, smooth in between. Mathf.SmoothStep does something else.</summary>
        private static float Step(float a, float b, float v)
        {
            float t = Mathf.Clamp01((v - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        // ---- Painting ----

        private static void Paint(string name, float bumpStrength, bool lights, Func<int, int, Texel> recipe)
        {
            var texels = new Texel[Size * Size];
            Parallel.For(0, Size, y => { for (int x = 0; x < Size; x++) texels[y * Size + x] = recipe(x, y); });
            var colour = new Color[texels.Length];
            var normal = new Color[texels.Length];
            var mask = new Color[texels.Length];
            var light = new Color[texels.Length];
            Parallel.For(0, Size, y =>
            {
                for (int x = 0; x < Size; x++)
                {
                    int i = y * Size + x;
                    var t = texels[i];
                    float H(int dx, int dy) => texels[((y + dy + Size) % Size) * Size + (x + dx + Size) % Size].Height;
                    var n = new Vector3((H(-1, 0) - H(1, 0)) * bumpStrength, (H(0, -1) - H(0, 1)) * bumpStrength, 1f).normalized;
                    colour[i] = new Color(t.Shade, t.Shade, t.Shade, 1f);
                    normal[i] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                    mask[i] = new Color(t.Metal, t.Metal, t.Metal, Mathf.Clamp01(t.Gloss));
                    light[i] = new Color(t.Light.r, t.Light.g, t.Light.b, 1f);
                }
            });
            Save(name + "_Colour", Size, Size, colour);
            Save(name + "_Normal", Size, Size, normal);
            Save(name + "_Mask", Size, Size, mask);
            if (lights) Save(name + "_Light", Size, Size, light);
        }

        private static void Save(string name, int width, int height, Color[] pixels)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            File.WriteAllBytes($"{Dir}/{name}.png", texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }

        private static TextureImporter Import(string name, bool colour, bool normal)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath($"{Dir}/{name}.png");
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = colour;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.anisoLevel = 6;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return importer;
        }

        // ---- Seamless patterns ----

        /// <summary>Divides the tile into rectangular plates; returns each pixel's distance to its plate's edge and a random value per plate.</summary>
        private static (float edge, float value)[] Plates(int depth, int smallest, int seed)
        {
            var random = new System.Random(seed);
            var result = new (float, float)[Size * Size];
            var queue = new Queue<(RectInt area, int depth)>();
            queue.Enqueue((new RectInt(0, 0, Size, Size), depth));
            while (queue.Count > 0)
            {
                var (area, left) = queue.Dequeue();
                bool wide = area.width > area.height;
                int length = wide ? area.width : area.height;
                if (left > 0 && length >= smallest * 2 && (left > 2 || random.NextDouble() < 0.8))
                {
                    int cut = Mathf.RoundToInt(Mathf.Lerp(smallest, length - smallest, 0.25f + 0.5f * (float)random.NextDouble()));
                    queue.Enqueue((wide ? new RectInt(area.x, area.y, cut, area.height) : new RectInt(area.x, area.y, area.width, cut), left - 1));
                    queue.Enqueue((wide ? new RectInt(area.x + cut, area.y, area.width - cut, area.height) : new RectInt(area.x, area.y + cut, area.width, area.height - cut), left - 1));
                    continue;
                }
                float value = (float)random.NextDouble();
                for (int y = area.yMin; y < area.yMax; y++)
                    for (int x = area.xMin; x < area.xMax; x++)
                        result[y * Size + x] = (Mathf.Min(Mathf.Min(x - area.xMin, area.xMax - 1 - x), Mathf.Min(y - area.yMin, area.yMax - 1 - y)), value);
            }
            return result;
        }

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777215f;
            }
        }

        // Value noise on a lattice that repeats after "period" cells in x, and in y when it is the same lattice.
        private static float Lattice(float x, float y, int periodX, int periodY, int seed)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            int Wrap(int v, int p) => p <= 0 ? v : ((v % p) + p) % p;
            int x0 = Wrap(ix, periodX), x1 = Wrap(ix + 1, periodX), y0 = Wrap(iy, periodY), y1 = Wrap(iy + 1, periodY);
            return Mathf.Lerp(Mathf.Lerp(Hash(x0, y0, seed), Hash(x1, y0, seed), fx), Mathf.Lerp(Hash(x0, y1, seed), Hash(x1, y1, seed), fx), fy);
        }

        private static float Noise(float x, float y, int cells, int seed) => Lattice(x * cells / Size, y * cells / Size, cells, cells, seed);

        private static float Fbm(float x, float y, int cells, int octaves, int seed)
        {
            float sum = 0, weight = 0.5f, total = 0;
            for (int i = 0; i < octaves; i++, cells *= 2, weight *= 0.5f) { sum += Noise(x, y, cells, seed + i) * weight; total += weight; }
            return sum / total;
        }

        private static float FbmX(float x, float y, int period, int octaves, int seed)
        {
            float sum = 0, weight = 0.5f, total = 0;
            for (int i = 0; i < octaves; i++, x *= 2, y *= 2, period *= 2, weight *= 0.5f) { sum += Lattice(x, y, period, 0, seed + i) * weight; total += weight; }
            return sum / total;
        }
    }
}
