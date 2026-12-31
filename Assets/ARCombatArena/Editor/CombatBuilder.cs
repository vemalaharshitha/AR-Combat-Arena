using System;
using System.IO;
using System.Linq;
using ARCombatArena.AR;
using ARCombatArena.Combat;
using ARCombatArena.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ARCombatArena.EditorTools
{
    /// <summary>Builds the robot prefabs, combat assets, simulated room and combat display.</summary>
    internal static class CombatBuilder
    {
        private const string Root = "Assets/ARCombatArena";
        private const string PrefabDir = Root + "/Prefabs/Combat";
        private const string DataDir = Root + "/Data/Combat";
        private const string AudioDir = Root + "/Audio/Combat";
        private const string RoomDir = Root + "/Art/Models/Room";

        /// <summary>Creates every asset the fight needs. Tuned values in existing configs are kept.</summary>
        public static void BuildAssets()
        {
            foreach (var dir in new[] { PrefabDir, DataDir, RoomDir }) Directory.CreateDirectory(dir);
            Config("FullSurvival", SurvivalConfig.Full);
            Config("ProfessorDemo", SurvivalConfig.ProfessorDemo);
            BuildSounds();
            Robot(EnemyKind.Chaser, RobotFactory.BuildChaser(), new Color(1f, 0.45f, 0.12f));
            Robot(EnemyKind.Shooter, RobotFactory.BuildShooter(), new Color(0.2f, 0.8f, 1f));
            Robot(EnemyKind.Boss, RobotFactory.BuildBoss(), new Color(1f, 0.15f, 0.2f));
            BuildBolt();
            AssetDatabase.SaveAssets();
        }

        public static void BuildScene(ArSceneBuilder.Rig rig, RectTransform safe)
        {
            var directorObject = new GameObject("CombatDirector");
            var director = directorObject.AddComponent<CombatDirector>();
            var audio = new GameObject("CombatAudio").AddComponent<CombatAudio>();
            audio.transform.SetParent(rig.Camera.transform, false); // Sounds without a place in the room stay with the player.
            UiFactory.Wire(audio, ("sounds", Load<CombatSounds>(DataDir + "/CombatSounds.asset")));
            UiFactory.Wire(director, ("boltPrefab", Load<GameObject>(PrefabDir + "/Bolt.prefab").GetComponent<Bolt>()), ("effects", BuildShotEffects()), ("sounds", audio));
            UiFactory.WireArray(director, "variants", new Object[] { Load<SurvivalConfig>(DataDir + "/FullSurvival.asset"), Load<SurvivalConfig>(DataDir + "/ProfessorDemo.asset") });
            UiFactory.WireArray(director, "enemyPrefabs", Enum.GetNames(typeof(EnemyKind))
                .Select(name => (Object)Load<GameObject>($"{PrefabDir}/{name}.prefab").GetComponent<Enemy>()).ToArray());

            var room = BuildRoom(director);
            var space = directorObject.AddComponent<CombatSpace>();
            UiFactory.Wire(space, ("session", rig.Session), ("placer", rig.Placer), ("surfaces", rig.Surfaces), ("room", room), ("viewer", rig.Camera), ("director", director));
            BuildHud(safe, director);
            UiFactory.Wire(ArSceneBuilder.BuildHud(safe, rig), ("space", space), ("director", director));
            BuildGlow();
        }

        private static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset != null ? asset : throw new InvalidOperationException("Missing asset: " + path);
        }

        private static void Config(string name, Func<SurvivalConfig> create)
        {
            string path = $"{DataDir}/{name}.asset";
            if (AssetDatabase.LoadAssetAtPath<SurvivalConfig>(path) == null) AssetDatabase.CreateAsset(create(), path);
        }

        private static void BuildSounds()
        {
            string path = DataDir + "/CombatSounds.asset";
            var sounds = AssetDatabase.LoadAssetAtPath<CombatSounds>(path);
            if (sounds == null)
            {
                sounds = ScriptableObject.CreateInstance<CombatSounds>();
                AssetDatabase.CreateAsset(sounds, path);
            }
            sounds.entries = ((CombatSound[])Enum.GetValues(typeof(CombatSound))).Select(sound =>
            {
                var (clip, volume, pitchSpread, spatial) = CombatSounds.Default(sound);
                string file = $"{AudioDir}/{clip}.wav";
                var importer = (AudioImporter)AssetImporter.GetAtPath(file);
                if (importer == null) throw new InvalidOperationException("Missing sound: " + file);
                var settings = importer.defaultSampleSettings;
                if (!importer.forceToMono || settings.loadType != AudioClipLoadType.DecompressOnLoad)
                {
                    importer.forceToMono = true;
                    settings.loadType = AudioClipLoadType.DecompressOnLoad; // Shots must not start late.
                    importer.defaultSampleSettings = settings;
                    importer.SaveAndReimport();
                }
                return new CombatSounds.Entry { sound = sound, clip = Load<AudioClip>(file), volume = volume, pitchSpread = pitchSpread, spatial = spatial };
            }).ToArray();
            EditorUtility.SetDirty(sounds);
        }

        private static void Robot(EnemyKind kind, GameObject model, Color glow)
        {
            var view = model.AddComponent<RobotView>();
            var enemy = model.AddComponent<Enemy>();
            float scale = model.transform.localScale.x;
            Collider hitbox;
            var muzzles = new Object[0];
            if (kind == EnemyKind.Shooter)
            {
                var sphere = model.transform.Find("Body").gameObject.AddComponent<SphereCollider>();
                sphere.radius = 0.3f;
                hitbox = sphere;
                muzzles = new Object[] { Muzzle(model, "Body/WingL/CannonL", 0.28f), Muzzle(model, "Body/WingR/CannonR", 0.28f) };
            }
            else
            {
                var capsule = model.AddComponent<CapsuleCollider>();
                capsule.center = new Vector3(0, 0.6f, 0);
                capsule.height = 1.24f;
                capsule.radius = 0.24f;
                hitbox = capsule;
                if (kind == EnemyKind.Boss) muzzles = new Object[] { Muzzle(model, "Body/Hips/Torso/CannonL", 0.3f), Muzzle(model, "Body/Hips/Torso/CannonR", 0.3f) };
            }

            var shadow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(shadow.GetComponent<Collider>());
            shadow.name = "GroundShadow";
            shadow.transform.SetParent(model.transform, false);
            shadow.transform.localPosition = new Vector3(0, 0.008f, 0);
            shadow.transform.localRotation = Quaternion.Euler(90, 0, 0);
            shadow.transform.localScale = Vector3.one * (kind == EnemyKind.Shooter ? 0.75f : 0.95f);
            var shadowRenderer = shadow.GetComponent<MeshRenderer>();
            shadowRenderer.sharedMaterial = ArSceneBuilder.Unlit("GroundShadow", Glow, new Color(0, 0, 0, 0.6f));
            shadowRenderer.shadowCastingMode = ShadowCastingMode.Off;

            var sparks = Particles("HitSparks", model.transform, new Color(1f, 0.85f, 0.5f), 14, 0.25f, 2.6f, 0.02f, 32f, 0.5f);
            var burst = Particles("DestructionBurst", model.transform, glow, 60, 0.9f, 2.8f * Mathf.Sqrt(scale), 0.045f * scale, 180f, 1f);
            burst.transform.localPosition = new Vector3(0, 0.35f, 0);
            var smoke = Particles("Smoke", burst.transform, new Color(0.15f, 0.16f, 0.18f, 0.5f), 14, 1.1f, 0.6f, 0.4f * scale, 180f, -0.1f, false);
            smoke.transform.localPosition = Vector3.zero;

            UiFactory.Wire(view, ("hitSparks", sparks), ("destructionBurst", burst));
            UiFactory.Wire(enemy, ("view", view));
            UiFactory.WireArray(enemy, "hitboxes", new Object[] { hitbox });
            UiFactory.WireArray(enemy, "muzzles", muzzles);
            var data = new SerializedObject(enemy);
            data.FindProperty("kind").intValue = (int)kind;
            data.FindProperty("chestHeight").floatValue = kind == EnemyKind.Boss ? 1.2f : kind == EnemyKind.Shooter ? 0.97f : 0.8f;
            object tuning = EnemyTuning.For(kind); // Boxed, so reflection reads the filled struct.
            foreach (var field in typeof(EnemyTuning).GetFields())
                data.FindProperty("tuning." + field.Name).floatValue = (float)field.GetValue(tuning);
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(model, $"{PrefabDir}/{kind}.prefab");
            Object.DestroyImmediate(model);
        }

        private static Transform Muzzle(GameObject model, string cannon, float forward)
        {
            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(model.transform.Find(cannon), false);
            muzzle.localPosition = new Vector3(0, 0, forward);
            return muzzle;
        }

        private static Texture2D Glow => UiSprites.Glow.texture;

        private static ParticleSystem Particles(string name, Transform parent, Color colour, int count, float life, float speed, float size, float cone, float gravity, bool bright = true)
        {
            var go = new GameObject(name, typeof(ParticleSystem));
            go.transform.SetParent(parent, false);
            var system = go.GetComponent<ParticleSystem>();
            system.Stop();
            var main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.5f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.35f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = colour;
            main.gravityModifier = gravity;
            main.maxParticles = count * 4;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            var emission = system.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0, (short)count) });
            var shape = system.shape;
            shape.shapeType = cone >= 180f ? ParticleSystemShapeType.Sphere : ParticleSystemShapeType.Cone;
            shape.angle = Mathf.Min(cone, 89f);
            shape.radius = cone >= 180f ? 0.15f : 0.01f;
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.9f, 0.4f), new GradientAlphaKey(0, 1) });
            fade.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = ParticleMaterial(bright);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (bright)
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = 0.05f;
                renderer.lengthScale = 1.5f;
            }
            return system;
        }

        private static Material ParticleMaterial(bool bright)
        {
            string path = $"{Root}/Art/Materials/AR/{(bright ? "Spark" : "Smoke")}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetFloat("_Surface", 1);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)(bright ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            material.SetFloat("_ZWrite", 0);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.mainTexture = Glow;
            material.SetColor("_BaseColor", bright ? new Color(2.2f, 2.2f, 2.2f, 1) : Color.white);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void BuildBolt()
        {
            var go = new GameObject("Bolt");
            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(core.GetComponent<Collider>());
            core.transform.SetParent(go.transform, false);
            core.transform.localScale = new Vector3(0.03f, 0.03f, 0.13f);
            core.GetComponent<MeshRenderer>().sharedMaterial = ArSceneBuilder.Unlit("Bolt", null, new Color(1f, 0.8f, 0.55f, 1f));
            core.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            var halo = Object.Instantiate(core, go.transform, false);
            halo.name = "Halo";
            halo.transform.localScale = new Vector3(0.055f, 0.055f, 0.18f);
            halo.GetComponent<MeshRenderer>().sharedMaterial = ArSceneBuilder.Unlit("BoltHalo", null, new Color(1f, 0.25f, 0.04f, 0.45f));
            var trail = go.AddComponent<TrailRenderer>();
            trail.time = 0.14f;
            trail.widthCurve = AnimationCurve.Linear(0, 0.07f, 1, 0);
            trail.sharedMaterial = ParticleMaterial(true);
            trail.startColor = new Color(1f, 0.5f, 0.15f, 0.9f);
            trail.endColor = new Color(1f, 0.2f, 0.05f, 0f);
            trail.shadowCastingMode = ShadowCastingMode.Off;
            UiFactory.Wire(go.AddComponent<Bolt>(), ("trail", trail));
            PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/Bolt.prefab");
            Object.DestroyImmediate(go);
        }

        private static ShotEffects BuildShotEffects()
        {
            var go = new GameObject("ShotEffects");
            var tracer = go.AddComponent<LineRenderer>();
            tracer.positionCount = 2;
            tracer.enabled = false;
            tracer.widthCurve = AnimationCurve.Linear(0, 0.006f, 1, 0.014f);
            tracer.sharedMaterial = ParticleMaterial(true);
            tracer.startColor = new Color(0.2f, 0.9f, 1f, 0.2f);
            tracer.endColor = new Color(0.5f, 1f, 1f, 1f);
            tracer.shadowCastingMode = ShadowCastingMode.Off;
            var muzzle = Particles("MuzzleFlash", go.transform, new Color(0.35f, 0.9f, 1f), 5, 0.07f, 1.2f, 0.035f, 22f, 0f);
            var impact = Particles("Impact", go.transform, new Color(0.5f, 0.9f, 1f), 9, 0.3f, 1.6f, 0.02f, 50f, 0.6f);
            var effects = go.AddComponent<ShotEffects>();
            UiFactory.Wire(effects, ("tracer", tracer), ("muzzle", muzzle), ("impact", impact));
            return effects;
        }

        private static void BuildGlow()
        {
            string path = Root + "/Settings/CombatGlow.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
                var bloom = profile.Add<Bloom>(true);
                bloom.threshold.Override(1.1f); // Above the camera picture, so only robot lights and shots glow.
                bloom.intensity.Override(0.55f);
                bloom.scatter.Override(0.55f);
                AssetDatabase.AddObjectToAsset(bloom, profile);
                EditorUtility.SetDirty(profile);
            }
            var volume = new GameObject("Glow").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        // ---- Simulated room ----

        private static SimulatedRoom BuildRoom(CombatDirector director)
        {
            var root = new GameObject("SimulatedRoom");
            root.transform.position = new Vector3(0, -20, 0); // Clear of anything AR places.
            Material Lit(string name, Color colour, float metallic, float smooth, Color emission)
            {
                string path = $"{Root}/Art/Materials/AR/{name}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    AssetDatabase.CreateAsset(material, path);
                }
                material.SetColor("_BaseColor", colour);
                material.SetFloat("_Metallic", metallic);
                material.SetFloat("_Smoothness", smooth);
                if (emission.maxColorComponent > 0)
                {
                    material.EnableKeyword("_EMISSION");
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; // With None, URP switches the glow off again.
                    material.SetColor("_EmissionColor", emission);
                }
                EditorUtility.SetDirty(material);
                return material;
            }
            var materials = new[]
            {
                Lit("RoomPanel", new Color(0.24f, 0.28f, 0.34f), 0.2f, 0.45f, Color.black),
                Lit("RoomTrim", new Color(0.1f, 0.12f, 0.16f), 0.6f, 0.5f, Color.black),
                Lit("RoomLight", new Color(0.1f, 0.5f, 0.6f), 0, 0.5f, new Color(0.1f, 1.6f, 2f))
            };
            const float half = 4f, height = 3f;
            var shell = new MeshKit(3).Box(0, new Vector3(0, -0.1f, 0), new Vector3(half * 2, 0.2f, half * 2), 0.01f);
            for (int i = -3; i <= 3; i++)
            {
                // Floor seams give a sense of distance.
                shell.Box(1, new Vector3(i, 0.001f, 0), new Vector3(0.02f, 0.006f, half * 2), 0.001f);
                shell.Box(1, new Vector3(0, 0.001f, i), new Vector3(half * 2, 0.006f, 0.02f), 0.001f);
            }
            for (int side = 0; side < 4; side++)
            {
                var turn = Quaternion.Euler(0, side * 90, 0);
                Vector3 At(float x, float y, float z) => turn * new Vector3(x, y, z);
                var euler = new Vector3(0, side * 90, 0);
                shell.Box(0, At(0, height / 2, half + 0.1f), new Vector3(half * 2, height, 0.2f), 0.01f, euler);
                shell.Box(1, At(0, 0.12f, half - 0.03f), new Vector3(half * 2, 0.24f, 0.08f), 0.02f, euler);
                shell.Box(2, At(0, 0.28f, half - 0.02f), new Vector3(half * 2, 0.025f, 0.04f), 0.005f, euler);
                shell.Box(2, At(0, height - 0.3f, half - 0.02f), new Vector3(half * 2, 0.04f, 0.04f), 0.008f, euler);
                for (int i = -3; i <= 3; i += 2) shell.Box(1, At(i, height / 2, half - 0.03f), new Vector3(0.16f, height, 0.1f), 0.03f, euler);
            }
            Solid("Shell", root.transform, Vector3.zero, shell, materials);
            var crate = new MeshKit(3).Box(1, new Vector3(0, 0.4f, 0), new Vector3(0.8f, 0.8f, 0.8f), 0.05f)
                .Box(0, new Vector3(0, 0.4f, 0), new Vector3(0.62f, 0.62f, 0.83f), 0.03f).Box(0, new Vector3(0, 0.4f, 0), new Vector3(0.83f, 0.62f, 0.62f), 0.03f)
                .Box(2, new Vector3(0, 0.4f, 0), new Vector3(0.4f, 0.03f, 0.85f), 0.005f);
            Solid("CrateLeft", root.transform, new Vector3(-1.9f, 0, 0.9f), crate, materials);
            var bench = new MeshKit(3).Box(1, new Vector3(0, 0.25f, 0), new Vector3(1.5f, 0.5f, 0.6f), 0.05f).Box(2, new Vector3(0, 0.42f, 0), new Vector3(1.52f, 0.025f, 0.62f), 0.005f)
                .Box(0, new Vector3(0, 0.53f, 0), new Vector3(1.4f, 0.08f, 0.52f), 0.02f);
            Solid("BenchRight", root.transform, new Vector3(1.8f, 0, 1.6f), bench, materials);

            var arena = new GameObject("RoomArena").transform;
            arena.SetParent(root.transform, false);
            var start = new GameObject("PlayerStart").transform;
            start.SetParent(root.transform, false);
            start.localPosition = new Vector3(0, 0, -2.4f);
            var room = root.AddComponent<SimulatedRoom>();
            UiFactory.Wire(room, ("arena", arena), ("start", start), ("director", director));
            root.SetActive(false);
            return room;
        }

        private static void Solid(string name, Transform parent, Vector3 position, MeshKit kit, Material[] materials)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var mesh = RobotFactory.SaveAsset(kit.Build("Room_" + name), $"{RoomDir}/{name}.asset");
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterials = materials;
            go.GetComponent<MeshCollider>().sharedMesh = mesh;
        }

        // ---- Display ----

        private static void BuildHud(RectTransform safe, CombatDirector director)
        {
            var canvas = safe.GetComponentInParent<Canvas>();
            var ring = ArSceneBuilder.Paint("HudRing", 256, p => Edge(0.98f - p.magnitude, 40) * Edge(p.magnitude - 0.9f, 40));
            var disc = ArSceneBuilder.Paint("HudDisc", 256, p => Edge(0.98f - p.magnitude, 50));
            var cross = ArSceneBuilder.Paint("Crosshair", 128, p =>
            {
                float a = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)), b = Mathf.Min(Mathf.Abs(p.x), Mathf.Abs(p.y));
                return Mathf.Max(Edge(0.035f - b, 40) * Edge(a - 0.35f, 40) * Edge(0.85f - a, 40), Edge(0.06f - p.magnitude, 40));
            });
            var marker = ArSceneBuilder.Paint("HitMarker", 128, p =>
            {
                float a = Mathf.Abs(Mathf.Abs(p.x) - Mathf.Abs(p.y)), r = p.magnitude;
                return Edge(0.06f - a, 40) * Edge(r - 0.45f, 40) * Edge(0.95f - r, 40);
            });
            var arrow = ArSceneBuilder.Paint("Arrow", 128, p => Edge(0.8f - p.x - Mathf.Abs(p.y) * 1.3f, 30) * Edge(p.x + 0.1f + Mathf.Abs(p.y) * 1.3f * 0.9f, 30) * Edge(p.x + 0.7f, 30));
            var vignette = ArSceneBuilder.Paint("Vignette", 256, p => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.62f, 1.25f, p.magnitude)));

            // Full screen, behind the controls and outside the safe area.
            var flash = UiFactory.Image(UiFactory.Rect("DamageFlash", canvas.transform, 0, 0, 1, 1), vignette, new Color(1f, 0.12f, 0.1f, 0f));
            flash.transform.SetAsFirstSibling();

            var fightRect = UiFactory.Rect("Fight", safe, 0, 0, 1, 1);
            var fight = fightRect.gameObject.AddComponent<CanvasGroup>();
            var indicators = UiFactory.Rect("Indicators", canvas.transform, 0.5f, 0.5f, 0.5f, 0.5f);
            indicators.SetSiblingIndex(1);

            var vitals = Plate("Vitals", fightRect, 0, 0.76f, 0.25f, 0.89f);
            UiFactory.Text("HealthLabel", vitals, 0.06f, 0.52f, 0.5f, 0.95f, "HEALTH", 20, UiPalette.Muted, TextAlignmentOptions.Left, true, 3);
            var healthText = UiFactory.Text("Health", vitals, 0.5f, 0.52f, 0.94f, 0.95f, "100", 34, UiPalette.Text, TextAlignmentOptions.Right, true);
            var healthFill = Bar("HealthBar", vitals, 0.06f, 0.34f, 0.94f, 0.5f, UiPalette.Text);
            var shieldFill = Bar("ShieldBar", vitals, 0.06f, 0.14f, 0.94f, 0.26f, UiPalette.Cyan);

            var wave = Plate("Wave", fightRect, 0.36f, 0.86f, 0.64f, 1);
            var waveText = UiFactory.Text("WaveText", wave, 0.05f, 0.42f, 0.95f, 0.95f, "", 38, UiPalette.Text, TextAlignmentOptions.Center, true, 6);
            var status = UiFactory.Text("Status", wave, 0.05f, 0.08f, 0.95f, 0.44f, "", 22, UiPalette.Cyan, TextAlignmentOptions.Center, true, 2);
            var boss = UiFactory.Rect("BossBar", fightRect, 0.3f, 0.77f, 0.7f, 0.84f);
            var bossGroup = boss.gameObject.AddComponent<CanvasGroup>();
            UiFactory.Text("BossName", boss, 0, 0.45f, 1, 1, "THE WARDEN", 24, new Color(1f, 0.35f, 0.35f), TextAlignmentOptions.Center, true, 8);
            var bossFill = Bar("BossHealth", boss, 0, 0.08f, 1, 0.36f, new Color(1f, 0.2f, 0.22f));

            var score = Plate("Score", fightRect, 0.67f, 0.88f, 0.84f, 1);
            UiFactory.Text("ScoreLabel", score, 0.08f, 0.58f, 0.92f, 0.95f, "SCORE", 18, UiPalette.Muted, TextAlignmentOptions.Left, true, 3);
            var scoreText = UiFactory.Text("ScoreText", score, 0.08f, 0.06f, 0.92f, 0.62f, "0", 36, UiPalette.Text, TextAlignmentOptions.Left);

            var crosshair = Icon("Crosshair", indicators, Vector2.zero, 74, cross, UiPalette.Cyan);
            var hitMarker = Icon("HitMarker", indicators, Vector2.zero, 84, marker, Color.white);
            var damageArrow = UiFactory.Rect("DamageArrow", indicators, 0.5f, 0.5f, 0.5f, 0.5f);
            Icon("Tip", damageArrow, new Vector2(0, 165), 90, arrow, new Color(1f, 0.25f, 0.2f)).transform.localRotation = Quaternion.Euler(0, 0, 90);
            var arrows = new Object[5];
            for (int i = 0; i < arrows.Length; i++) arrows[i] = Icon("EnemyArrow" + i, indicators, Vector2.zero, 64, arrow, UiPalette.Cyan);

            var fire = Icon("Fire", fightRect, new Vector2(-135, 135), 250, disc, new Color(0.18f, 0.9f, 1f, 0.22f), new Vector2(1, 0));
            fire.raycastTarget = true;
            Icon("Ring", fire.rectTransform, Vector2.zero, 250, ring, UiPalette.Cyan);
            Icon("Sight", fire.rectTransform, Vector2.zero, 120, cross, Color.white);
            var hold = fire.gameObject.AddComponent<HoldButton>();
            UiFactory.Wire(hold, ("visual", fire.rectTransform));

            var reload = Icon("Reload", fightRect, new Vector2(-355, 85), 150, disc, new Color(0.04f, 0.09f, 0.15f, 0.8f), new Vector2(1, 0));
            reload.raycastTarget = true;
            Icon("Ring", reload.rectTransform, Vector2.zero, 150, ring, UiPalette.Line);
            var progress = Icon("Progress", reload.rectTransform, Vector2.zero, 150, ring, UiPalette.Orange);
            progress.type = Image.Type.Filled;
            progress.fillMethod = Image.FillMethod.Radial360;
            progress.fillOrigin = (int)Image.Origin360.Top;
            progress.fillAmount = 0;
            UiFactory.Text("Label", reload.rectTransform, 0.12f, 0.3f, 0.88f, 0.7f, "RELOAD", 22, UiPalette.Text, TextAlignmentOptions.Center, true, 1);
            var reloadButton = reload.gameObject.AddComponent<Button>();
            reloadButton.targetGraphic = reload;
            var ammo = Plate("Ammo", fightRect, 0.855f, 0.36f, 1, 0.49f);
            var ammoText = UiFactory.Text("Loaded", ammo, 0.05f, 0.05f, 0.5f, 0.95f, "", 54, UiPalette.Text, TextAlignmentOptions.Right, true);
            var reserve = UiFactory.Text("Reserve", ammo, 0.54f, 0.05f, 0.97f, 0.8f, "", 24, UiPalette.Muted, TextAlignmentOptions.Left, true);

            var news = UiFactory.Rect("Announcement", fightRect, 0.2f, 0.56f, 0.8f, 0.75f);
            var newsGroup = news.gameObject.AddComponent<CanvasGroup>();
            newsGroup.blocksRaycasts = false;
            var newsTitle = UiFactory.Text("Title", news, 0, 0.4f, 1, 1, "", 64, UiPalette.Text, TextAlignmentOptions.Center, true, 10);
            var newsBody = UiFactory.Text("Body", news, 0, 0, 1, 0.4f, "", 28, UiPalette.Cyan, TextAlignmentOptions.Center, true, 1);

            var brief = UiFactory.Rect("Briefing", safe, 0.17f, 0.02f, 0.83f, 0.5f);
            var briefing = brief.gameObject.AddComponent<CanvasGroup>();
            var fill = UiPalette.Void; fill.a = 0.78f;
            UiFactory.Image(brief, UiSprites.Panel, fill);
            UiFactory.Image(UiFactory.Rect("Outline", brief, 0, 0, 1, 1), UiSprites.Outline, UiPalette.Line);
            var heading = UiFactory.Text("Title", brief, 0.04f, 0.76f, 0.96f, 0.95f, "CHOOSE YOUR FIGHT", 38, UiPalette.Text, TextAlignmentOptions.Center, true, 5);
            var buttons = new Object[2];
            var notes = new Object[2];
            for (int i = 0; i < 2; i++)
            {
                float x = 0.04f + 0.47f * i;
                notes[i] = UiFactory.Text("Note" + i, brief, x, 0.42f, x + 0.45f, 0.74f, "", 25, UiPalette.Muted, TextAlignmentOptions.Center);
                buttons[i] = UiFactory.Button("Variant" + i, brief, x, 0.09f, x + 0.45f, 0.39f, "", i == 1);
            }
            var back = UiFactory.Button("Back", brief, 0.3f, 0.09f, 0.7f, 0.39f, "BACK TO MODES", true);

            var hud = new GameObject("CombatHud").AddComponent<CombatHud>();
            UiFactory.Wire(hud, ("director", director), ("canvas", canvas), ("briefing", briefing), ("briefingTitle", heading), ("backButton", back),
                ("fight", fight), ("healthFill", healthFill), ("shieldFill", shieldFill), ("healthText", healthText), ("waveText", waveText), ("statusText", status),
                ("scoreText", scoreText), ("ammoText", ammoText), ("reserveText", reserve), ("reloadRing", progress), ("fireButton", hold), ("reloadButton", reloadButton),
                ("crosshair", crosshair), ("hitMarker", hitMarker), ("damageFlash", flash), ("damageArrow", damageArrow), ("announcement", newsGroup),
                ("announcementTitle", newsTitle), ("announcementBody", newsBody), ("bossBar", bossGroup), ("bossFill", bossFill));
            UiFactory.WireArray(hud, "variantButtons", buttons);
            UiFactory.WireArray(hud, "variantNotes", notes);
            UiFactory.WireArray(hud, "arrows", arrows);
        }

        private static float Edge(float distance, float sharpness) => Mathf.Clamp01(distance * sharpness);

        private static RectTransform Plate(string name, Transform parent, float x0, float y0, float x1, float y1)
        {
            var rect = UiFactory.Rect(name, parent, x0, y0, x1, y1);
            var fill = UiPalette.Void; fill.a = 0.6f;
            UiFactory.Image(rect, UiSprites.Panel, fill);
            var line = UiPalette.Cyan; line.a = 0.35f;
            UiFactory.Image(UiFactory.Rect("Outline", rect, 0, 0, 1, 1), UiSprites.Outline, line);
            return rect;
        }

        private static RectTransform Bar(string name, Transform parent, float x0, float y0, float x1, float y1, Color colour)
        {
            var track = UiFactory.Rect(name, parent, x0, y0, x1, y1);
            var back = UiPalette.Line; back.a = 0.6f;
            UiFactory.Image(track, null, back);
            var fill = UiFactory.Rect("Fill", track, 0, 0, 1, 1);
            UiFactory.Image(fill, null, colour);
            return fill;
        }

        private static Image Icon(string name, Transform parent, Vector2 position, float size, Sprite sprite, Color colour, Vector2? anchor = null)
        {
            var at = anchor ?? new Vector2(0.5f, 0.5f);
            var rect = UiFactory.Rect(name, parent, at.x, at.y, at.x, at.y);
            rect.sizeDelta = Vector2.one * size;
            rect.anchoredPosition = position;
            return UiFactory.Image(rect, sprite, colour);
        }
    }
}
