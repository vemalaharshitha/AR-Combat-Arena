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
        internal const string PrefabDir = Root + "/Prefabs/Combat";
        internal const string DataDir = Root + "/Data/Combat";
        private const string AudioDir = Root + "/Audio/Combat";
        private const string RoomDir = Root + "/Art/Models/Room";

        /// <summary>Creates every asset the fight needs. Tuned values in existing configs are kept.</summary>
        public static void BuildAssets()
        {
            foreach (var dir in new[] { PrefabDir, DataDir, RoomDir }) Directory.CreateDirectory(dir);
            Config("FullSurvival", SurvivalConfig.Full);
            Config("RapidAssault", SurvivalConfig.RapidAssault);
            Config("BossWarden", SurvivalConfig.Warden);
            Config("BossWardenPrime", SurvivalConfig.WardenPrime);
            Config("MissionHoldTheLine", SurvivalConfig.HoldTheLine);
            Config("MissionDataRecovery", SurvivalConfig.DataRecovery);
            Config("MissionSabotage", SurvivalConfig.Sabotage);
            Config("DuelFirstToFive", SurvivalConfig.Duel);
            Config("DuelChampion", SurvivalConfig.Champion);
            Config("TeamElimination", SurvivalConfig.SquadBattle);
            Config("TeamHoldTheZone", SurvivalConfig.HoldTheZone);
            Config("FreeForAll", SurvivalConfig.LastOperator);
            Config("PracticeTraining", SurvivalConfig.BasicTraining);
            Config("PracticeFree", SurvivalConfig.FreePractice);
            Config("PracticeDrill", SurvivalConfig.TargetDrill);
            Config("RealityInvasion", SurvivalConfig.DroneInvasion);
            Config("RealityDefence", SurvivalConfig.Defence360);
            Config("RealityPrecision", SurvivalConfig.PrecisionChallenge);
            Config("RealityHeavy", SurvivalConfig.HeavyAssault);
            Config("RealitySurvival", SurvivalConfig.SurvivalProtocol);
            Config("RealityBoss", SurvivalConfig.BossHunter);
            BuildSounds();
            Robot(EnemyKind.Chaser, RobotFactory.BuildChaser(), new Color(1f, 0.45f, 0.12f));
            Robot(EnemyKind.Shooter, RobotFactory.BuildShooter(), new Color(0.35f, 0.78f, 0.8f));
            Robot(EnemyKind.Boss, RobotFactory.BuildBoss(), new Color(1f, 0.15f, 0.2f));
            Robot(EnemyKind.Rival, HeroFactory.BuildRival(), new Color(1f, 0.6f, 0.2f));
            DroneBuilder.Save(EnemyKind.Scout, RobotFactory.BuildScout(), new Color(1f, 0.6f, 0.25f));
            DroneBuilder.Save(EnemyKind.Assault, RobotFactory.BuildAssault(), new Color(1f, 0.45f, 0.15f));
            DroneBuilder.Save(EnemyKind.Heavy, RobotFactory.BuildHeavy(), new Color(1f, 0.38f, 0.15f));
            DroneBuilder.Save(EnemyKind.Stealth, RobotFactory.BuildStealth(), new Color(0.6f, 0.52f, 1f));
            DroneBuilder.Save(EnemyKind.Overseer, RobotFactory.BuildOverseer(), new Color(1f, 0.25f, 0.2f));
            BuildBolt();
            BuildObjectives();
            AssetDatabase.SaveAssets();
        }

        public static void BuildScene(ArSceneBuilder.Rig rig, RectTransform safe)
        {
            var director = BuildDirector(rig.Camera);
            var stick = BuildHud(safe, director);
            var room = BuildRoom(director, stick);
            var space = director.gameObject.AddComponent<CombatSpace>();
            UiFactory.Wire(space, ("session", rig.Session), ("placer", rig.Placer), ("surfaces", rig.Surfaces), ("room", room), ("viewer", rig.Camera), ("director", director),
                ("cameraView", director.gameObject.AddComponent<CameraView>()));
            UiFactory.Wire(ArSceneBuilder.BuildHud(safe, rig), ("space", space), ("director", director));
            DroneBuilder.BuildScan(safe, rig, space, director);
            BuildGlow();
        }

        /// <summary>The Foundry scene: the same fights in a virtual factory hall.</summary>
        public static void BuildFoundryScene(RectTransform safe)
        {
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.03f, 0.024f, 0.03f);
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 50f;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var director = BuildDirector(camera);
            var stick = BuildHud(safe, director);
            var space = director.gameObject.AddComponent<FoundrySpace>();
            UiFactory.Wire(space, ("room", BuildFoundryHall(director, stick)), ("viewer", camera), ("director", director));
            HeroFactory.Hold(camera, director, Object.FindFirstObjectByType<ShotEffects>());
            FoundryGrade();
        }

        // The Foundry has no camera picture to keep natural, so it gets a full film look.
        private static void FoundryGrade()
        {
            string path = Root + "/Settings/FoundryGrade.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            T Add<T>() where T : VolumeComponent { var c = profile.Add<T>(true); AssetDatabase.AddObjectToAsset(c, profile); return c; }
            Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var bloom = Add<Bloom>();
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.55f);
            bloom.scatter.Override(0.6f);
            var colour = Add<ColorAdjustments>();
            colour.postExposure.Override(0.7f);
            colour.contrast.Override(8f);
            var edge = Add<Vignette>();
            edge.intensity.Override(0.2f);
            edge.smoothness.Override(0.5f);
            EditorUtility.SetDirty(profile);
            var volume = new GameObject("FoundryGrade").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        /// <summary>Photographs the open combat scene with two robots in it, for the battlefield cards.</summary>
        public static void TakeArt(string name, bool foundry)
        {
            ShaderUtil.allowAsyncCompilation = false;
            var room = Object.FindFirstObjectByType<SimulatedRoom>(FindObjectsInactive.Include);
            bool active = room.gameObject.activeSelf;
            room.gameObject.SetActive(true);
            QualitySettings.realtimeReflectionProbes = true;
            foreach (var probe in room.GetComponentsInChildren<ReflectionProbe>()) probe.RenderProbe();
            var props = new GameObject("Props").transform;
            props.SetParent(room.transform, false);
            void Put(string prefab, Vector3 at, float yaw)
            {
                var robot = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>($"{PrefabDir}/{prefab}.prefab"));
                robot.transform.SetParent(props, false);
                robot.transform.SetLocalPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            }
            if (foundry) { Put("Boss", new Vector3(1.9f, 0, 0.4f), 205); Put("Chaser", new Vector3(0.75f, 0, -0.9f), 190); }
            else { Put("Chaser", new Vector3(1.15f, 0, 0.1f), 205); Put("Shooter", new Vector3(-0.2f, 0.75f, 1f), 170); }
            var eye = new GameObject("ArtCamera").AddComponent<Camera>();
            eye.transform.SetParent(props, false);
            eye.transform.localPosition = foundry ? new Vector3(-0.3f, 1.25f, -4.6f) : new Vector3(-0.2f, 1.2f, -2.3f);
            eye.transform.LookAt(room.transform.TransformPoint(foundry ? new Vector3(0.1f, 1.25f, 2f) : new Vector3(0, 0.95f, 1)));
            eye.fieldOfView = foundry ? 42 : 48;
            eye.nearClipPlane = 0.05f;
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = new Color(0.03f, 0.024f, 0.03f);
            eye.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            MenuArt.Art(eye, name);
            Object.DestroyImmediate(props.gameObject);
            room.gameObject.SetActive(active);
        }

        private static CombatDirector BuildDirector(Camera camera)
        {
            var director = new GameObject("CombatDirector").AddComponent<CombatDirector>();
            var audio = new GameObject("CombatAudio").AddComponent<CombatAudio>();
            audio.transform.SetParent(camera.transform, false); // Sounds without a place in the room stay with the player.
            UiFactory.Wire(audio, ("sounds", Load<CombatSounds>(DataDir + "/CombatSounds.asset")));
            UiFactory.Wire(director, ("boltPrefab", Load<GameObject>(PrefabDir + "/Bolt.prefab").GetComponent<Bolt>()), ("effects", BuildShotEffects()), ("sounds", audio), ("zoneMark", BuildZone()));
            UiFactory.WireArray(director, "variants", new[] { "FullSurvival", "RapidAssault", "BossWarden", "BossWardenPrime", "MissionHoldTheLine", "MissionDataRecovery", "MissionSabotage", "DuelFirstToFive", "DuelChampion", "TeamElimination", "TeamHoldTheZone", "FreeForAll", "PracticeTraining", "PracticeFree", "PracticeDrill",
                    "RealityInvasion", "RealityDefence", "RealityPrecision", "RealityHeavy", "RealitySurvival", "RealityBoss" }
                .Select(name => (Object)Load<SurvivalConfig>($"{DataDir}/{name}.asset")).ToArray());
            UiFactory.WireArray(director, "objectivePrefabs", Enum.GetNames(typeof(ObjectiveKind))
                .Select(name => (Object)Load<GameObject>($"{PrefabDir}/Objective{name}.prefab").GetComponent<Objective>()).ToArray());
            UiFactory.WireArray(director, "enemyPrefabs", Enum.GetNames(typeof(EnemyKind))
                .Select(name => (Object)Load<GameObject>($"{PrefabDir}/{name}.prefab").GetComponent<Enemy>()).ToArray());
            return director;
        }

        /// <summary>The ring squads fight over, one metre in radius before the fight scales it.</summary>
        private static GameObject BuildZone()
        {
            var zone = new GameObject("Zone");
            var mark = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(mark.GetComponent<Collider>());
            mark.name = "Ring";
            mark.transform.SetParent(zone.transform, false);
            mark.transform.SetLocalPositionAndRotation(new Vector3(0, 0.015f, 0), Quaternion.Euler(90, 0, 0));
            mark.transform.localScale = Vector3.one * 2f;
            var ring = ArSceneBuilder.Paint("ZoneRing", 512, p =>
            {
                float r = p.magnitude, turn = Mathf.Repeat(Mathf.Atan2(p.y, p.x) / (Mathf.PI * 2f) * 24f, 1f);
                float edge = Edge(0.99f - r, 90) * Edge(r - 0.955f, 90), marks = Edge(0.94f - r, 90) * Edge(r - 0.89f, 90) * (turn < 0.5f ? 0.6f : 0f);
                return Mathf.Max(Mathf.Max(edge, marks), r < 0.95f ? 0.1f * r * r : 0f);
            });
            mark.GetComponent<MeshRenderer>().sharedMaterial = ArSceneBuilder.Unlit("ZoneRing", ring.texture, new Color(0.75f, 0.8f, 0.85f, 0.45f));
            mark.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            zone.SetActive(false);
            return zone;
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
                if (kind == EnemyKind.Rival)
                {
                    capsule.center = new Vector3(0, 0.92f, 0);
                    capsule.height = 1.84f;
                    capsule.radius = 0.27f;
                    muzzles = new Object[] { model.transform.Find("Body/Hips/Torso/Muzzle") };
                }
                if (kind == EnemyKind.Boss) muzzles = new Object[] { Muzzle(model, "Body/Hips/Torso/CannonL", 0.3f), Muzzle(model, "Body/Hips/Torso/CannonR", 0.3f) };
            }

            if (kind == EnemyKind.Boss)
            {
                var core = new GameObject("WeakPoint", typeof(MeshFilter), typeof(MeshRenderer), typeof(SphereCollider));
                core.transform.SetParent(model.transform.Find("Body/Hips/Torso"), false);
                core.transform.localPosition = new Vector3(0, 0.25f, 0.2f);
                core.GetComponent<MeshFilter>().sharedMesh = RobotFactory.SaveAsset(new MeshKit(1).Sphere(0, Vector3.zero, 0.075f).Build("WeakPoint"), $"{RoomDir}/WeakPoint.asset");
                core.GetComponent<MeshRenderer>().sharedMaterial = Lit("GoalGreen", new Color(0.2f, 0.8f, 0.35f), 0, 0.6f, new Color(0.25f, 2.4f, 0.6f));
                core.GetComponent<SphereCollider>().radius = 0.11f; // A little larger than it looks.
                UiFactory.Wire(enemy, ("core", core.GetComponent<SphereCollider>()));
                core.SetActive(false);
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
            data.FindProperty("chestHeight").floatValue = kind == EnemyKind.Rival ? 1.33f : kind == EnemyKind.Boss ? 1.2f : kind == EnemyKind.Shooter ? 0.97f : 0.8f;
            object tuning = EnemyTuning.For(kind); // Boxed, so reflection reads the filled struct.
            foreach (var field in typeof(EnemyTuning).GetFields())
                data.FindProperty("tuning." + field.Name).floatValue = (float)field.GetValue(tuning);
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(model, $"{PrefabDir}/{kind}.prefab");
            Object.DestroyImmediate(model);
        }

        internal static Transform Muzzle(GameObject model, string cannon, float forward)
        {
            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(model.transform.Find(cannon), false);
            muzzle.localPosition = new Vector3(0, 0, forward);
            return muzzle;
        }

        private static Texture2D Glow => UiSprites.Glow.texture;

        internal static ParticleSystem Particles(string name, Transform parent, Color colour, int count, float life, float speed, float size, float cone, float gravity, bool bright = true)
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

        internal static Material ParticleMaterial(bool bright)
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
            tracer.startColor = new Color(0.4f, 0.8f, 0.8f, 0.15f);
            tracer.endColor = new Color(0.75f, 0.95f, 0.95f, 1f);
            tracer.shadowCastingMode = ShadowCastingMode.Off;
            var muzzle = Particles("MuzzleFlash", go.transform, new Color(1f, 0.85f, 0.62f), 5, 0.07f, 1.2f, 0.035f, 22f, 0f);
            var impact = Particles("Impact", go.transform, new Color(1f, 0.86f, 0.66f), 9, 0.3f, 1.6f, 0.02f, 50f, 0.6f);
            var effects = go.AddComponent<ShotEffects>();
            var arc = new GameObject("Arc").AddComponent<LineRenderer>();
            arc.transform.SetParent(go.transform, false);
            arc.positionCount = 9;
            arc.enabled = false;
            arc.widthMultiplier = 0.018f;
            arc.sharedMaterial = ParticleMaterial(true);
            arc.startColor = arc.endColor = new Color(0.55f, 0.9f, 1f, 1f);
            arc.shadowCastingMode = ShadowCastingMode.Off;
            UiFactory.Wire(effects, ("tracer", tracer), ("muzzle", muzzle), ("impact", impact), ("arc", arc));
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

        private static Material[] RoomMaterials() => new[]
        {
            Lit("RoomPanel", new Color(0.24f, 0.28f, 0.34f), 0.2f, 0.45f, Color.black),
            Lit("RoomTrim", new Color(0.1f, 0.12f, 0.16f), 0.6f, 0.5f, Color.black),
            Lit("RoomLight", new Color(0.16f, 0.3f, 0.3f), 0, 0.5f, new Color(0.16f, 0.62f, 0.64f))
        };

        private static SimulatedRoom BuildRoom(CombatDirector director, TouchStick stick)
        {
            var root = new GameObject("SimulatedRoom");
            root.transform.position = new Vector3(0, -20, 0); // Clear of anything AR places.
            var materials = RoomMaterials();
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
            UiFactory.Wire(room, ("arena", arena), ("start", start), ("director", director), ("stick", stick));
            root.SetActive(false);
            return room;
        }

        // ---- Foundry ----

        private static SimulatedRoom BuildFoundryHall(CombatDirector director, TouchStick stick)
        {
            const float half = 7.5f, height = 6f, channel = 6.6f;
            var root = new GameObject("FoundryHall");
            var materials = new[]
            {
                Surfaces.Material("HallPanel", "Steel", new Color(0.5f, 0.53f, 0.55f), 0.62f, 0.3f, 0.8f),
                Surfaces.Material("HallTrim", "Paint", new Color(0.22f, 0.25f, 0.28f), 0.75f, 0.35f, 1f),
                Surfaces.Material("HallMelt", null, new Color(0.5f, 0.12f, 0.02f), 0.4f, 1f, 1f, new Color(1.7f, 0.5f, 0.1f)),
                Surfaces.Material("HallFloor", "Paint", new Color(0.32f, 0.345f, 0.36f), 0.72f, 0.25f, 0.9f)
            };
            var shell = new MeshKit(4).Box(3, new Vector3(0, -0.1f, 0), new Vector3(half * 2, 0.2f, half * 2), 0.01f);
            for (float i = -6f; i <= 6f; i += 1.5f)
            {
                shell.Box(1, new Vector3(i, 0.001f, 0), new Vector3(0.03f, 0.006f, half * 2), 0.001f);
                shell.Box(1, new Vector3(0, 0.001f, i), new Vector3(half * 2, 0.006f, 0.03f), 0.001f);
            }
            for (int side = 0; side < 4; side++)
            {
                var turn = Quaternion.Euler(0, side * 90, 0);
                var euler = new Vector3(0, side * 90, 0);
                shell.Box(0, turn * new Vector3(0, height / 2, half + 0.1f), new Vector3(half * 2, height, 0.2f), 0.01f, euler);
                shell.Box(1, turn * new Vector3(0, 0.2f, half - 0.05f), new Vector3(half * 2, 0.4f, 0.14f), 0.03f, euler);
                shell.Box(1, turn * new Vector3(0, 3.4f, half - 0.06f), new Vector3(half * 2, 0.3f, 0.2f), 0.04f, euler);
                for (int i = -2; i <= 2; i++) shell.Box(1, turn * new Vector3(i * 3f, height / 2, half - 0.08f), new Vector3(0.35f, height, 0.25f), 0.05f, euler);
            }
            foreach (float x in new[] { -channel, channel })
            {
                // Molten metal runs along both side walls, behind a kerb.
                shell.Box(2, new Vector3(x, 0.05f, 0), new Vector3(0.9f, 0.1f, half * 2 - 0.3f), 0.01f);
                shell.Box(1, new Vector3(x - Mathf.Sign(x) * 0.55f, 0.13f, 0), new Vector3(0.18f, 0.26f, half * 2 - 0.3f), 0.03f);
            }
            for (int i = -2; i <= 2; i++) shell.Box(1, new Vector3(0, height - 0.3f, i * 3f), new Vector3(half * 2, 0.35f, 0.3f), 0.05f); // Roof beams.
            // The furnace mouth fills the far wall, so the player always knows which way they face.
            shell.Box(1, new Vector3(0, 1.5f, half - 0.3f), new Vector3(3.4f, 3f, 0.6f), 0.12f, default, 0.85f)
                .Box(2, new Vector3(0, 1.3f, half - 0.62f), new Vector3(1.8f, 1.5f, 0.1f), 0.05f)
                .Cylinder(1, new Vector3(0, 4.3f, half - 0.5f), Vector3.zero, 0.5f, 3.2f, 18);
            for (int i = -2; i <= 2; i++) shell.Box(1, new Vector3(i * 0.36f, 1.3f, half - 0.69f), new Vector3(0.07f, 1.5f, 0.06f), 0.015f);
            // Warning lights, ducts and cable runs give the walls depth.
            foreach (float s in new[] { -1f, 1f })
            {
                shell.Box(1, new Vector3(7.1f * s, 4.5f, 0), new Vector3(0.7f, 0.6f, half * 2 - 0.4f), 0.08f);
                for (int i = -3; i <= 3; i++) shell.Box(0, new Vector3(7.05f * s, 4.5f, i * 2f + 0.6f), new Vector3(0.82f, 0.72f, 0.14f), 0.03f);
                for (int i = -2; i < 2; i++)
                    shell.Box(1, new Vector3(7.36f * s, 1.95f, i * 3f + 1.5f), new Vector3(0.2f, 1.9f, 1.9f), 0.05f).Box(0, new Vector3(7.28f * s, 1.95f, i * 3f + 1.5f), new Vector3(0.12f, 1.5f, 1.5f), 0.04f)
                        .Box(2, new Vector3(7.2f * s, 2.5f, i * 3f + 1.5f), new Vector3(0.04f, 0.035f, 0.9f), 0.01f);
                for (int i = 0; i < 3; i++) shell.Cylinder(1, new Vector3((5.2f + i * 0.16f) * s, 5.4f, 0), new Vector3(90, 0, 0), 0.05f, half * 2 - 0.3f, 10);
            }
            foreach (float x in new[] { -4.2f, 4.2f }) shell.Cylinder(1, new Vector3(x, 4.4f, 0), new Vector3(90, 0, 0), 0.18f, half * 2 - 0.4f);
            Solid("FoundryShell", root.transform, Vector3.zero, shell, materials);
            var props = materials.Take(3).ToArray(); // One material per submesh; a fourth would be drawn over the last one.

            var pillar = new MeshKit(3).Box(1, new Vector3(0, 0.15f, 0), new Vector3(0.95f, 0.3f, 0.95f), 0.06f).Box(0, new Vector3(0, height / 2, 0), new Vector3(0.6f, height, 0.6f), 0.08f)
                .Box(2, new Vector3(0, 1.7f, 0), new Vector3(0.63f, 0.05f, 0.63f), 0.01f).Box(1, new Vector3(0, 2.6f, 0), new Vector3(0.72f, 0.3f, 0.72f), 0.05f);
            int count = 0;
            foreach (float x in new[] { -3.2f, 3.2f }) foreach (float z in new[] { -2.4f, 2.8f }) Solid("Pillar" + count++, root.transform, new Vector3(x, 0, z), pillar, props);
            var ladle = new MeshKit(3).Lathe(1, Vector3.zero, Vector3.zero, 20, new Vector2(0, 0), new Vector2(0.55f, 0), new Vector2(0.75f, 0.95f), new Vector2(0.82f, 0.98f), new Vector2(0.82f, 1.06f), new Vector2(0.66f, 1.06f), new Vector2(0.62f, 0.92f))
                .Cylinder(2, new Vector3(0, 0.9f, 0), Vector3.zero, 0.64f, 0.06f, 20);
            Solid("LadleLeft", root.transform, new Vector3(-4.9f, 0, 5.6f), ladle, props);
            Solid("LadleRight", root.transform, new Vector3(4.9f, 0, 5.6f), ladle, props);
            // Low enough to shoot over, high enough to hide a Chaser's legs.
            var barrier = new MeshKit(3).Box(0, new Vector3(0, 0.35f, 0), new Vector3(1.5f, 0.7f, 0.3f), 0.06f).Box(1, new Vector3(0, 0.72f, 0), new Vector3(1.56f, 0.1f, 0.38f), 0.03f)
                .Box(2, new Vector3(0, 0.35f, -0.16f), new Vector3(1.1f, 0.04f, 0.02f), 0.004f);
            Solid("BarrierNear", root.transform, new Vector3(0, 0, -3.1f), barrier, props);
            Solid("BarrierFar", root.transform, new Vector3(0, 0, 3.4f), barrier, props);

            foreach (float x in new[] { -channel, channel }) Lamp(root.transform, new Vector3(x, 1.1f, 0), new Color(1f, 0.62f, 0.36f), 8f, 8f);
            Lamp(root.transform, new Vector3(0, 1.6f, half - 1.6f), new Color(1f, 0.64f, 0.38f), 10f, 8f);
            var sun = new GameObject("Key Light", typeof(Light)).GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.5f;
            sun.color = new Color(0.93f, 0.96f, 1f); // Cool from above, so the melt reads as the warm light.
            sun.shadows = LightShadows.None; // The roof beams and walls would put the whole hall in shadow.
            sun.transform.rotation = Quaternion.Euler(60, -30, 0);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.66f, 0.71f, 0.76f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.53f, 0.54f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.27f, 0.25f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.13f, 0.135f, 0.14f);
            RenderSettings.fogStartDistance = 6f;
            RenderSettings.fogEndDistance = 30f;
            var probe = new GameObject("Reflections").AddComponent<ReflectionProbe>(); // Taken once, when the hall opens.
            probe.transform.SetParent(root.transform, false);
            probe.transform.localPosition = new Vector3(0, 2f, -1f);
            probe.size = new Vector3(16, 14, 18);
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.resolution = 128;
            probe.hdr = true;
            probe.boxProjection = true;
            probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
            probe.backgroundColor = new Color(0.03f, 0.024f, 0.03f);

            var arena = new GameObject("FoundryArena").transform;
            arena.SetParent(root.transform, false);
            var start = new GameObject("PlayerStart").transform;
            start.SetParent(root.transform, false);
            start.localPosition = new Vector3(0, 0, -5.4f);
            var room = root.AddComponent<SimulatedRoom>();
            UiFactory.Wire(room, ("arena", arena), ("start", start), ("director", director), ("stick", stick));
            var data = new SerializedObject(room);
            data.FindProperty("halfSize").vector2Value = new Vector2(channel - 0.6f, half - 0.8f);
            data.FindProperty("walkSpeed").floatValue = 3.2f;
            data.ApplyModifiedPropertiesWithoutUndo();
            return room;
        }

        private static void Lamp(Transform parent, Vector3 position, Color colour, float intensity, float range)
        {
            var lamp = new GameObject("MeltLight", typeof(Light)).GetComponent<Light>();
            lamp.transform.SetParent(parent, false);
            lamp.transform.localPosition = position;
            lamp.type = LightType.Point;
            lamp.color = colour;
            lamp.intensity = intensity;
            lamp.range = range;
            lamp.shadows = LightShadows.None;
        }

        // ---- Mission objectives ----

        private static void BuildObjectives()
        {
            var metal = RoomMaterials();
            var green = Lit("GoalGreen", new Color(0.2f, 0.8f, 0.35f), 0, 0.6f, new Color(0.25f, 2.4f, 0.6f));
            var core = new MeshKit(3).Box(2, Vector3.zero, new Vector3(0.2f, 0.2f, 0.2f), 0.04f, new Vector3(45, 0, 35))
                .Box(1, Vector3.zero, new Vector3(0.36f, 0.03f, 0.36f), 0.01f).Box(1, Vector3.zero, new Vector3(0.03f, 0.36f, 0.03f), 0.01f);
            SaveObjective(ObjectiveKind.Core, core, 0.95f, null, new[] { metal[0], metal[1], green });
            var reactor = new MeshKit(3).Box(2, Vector3.zero, new Vector3(0.24f, 0.5f, 0.24f), 0.06f).Box(1, new Vector3(0, 0.3f, 0), new Vector3(0.42f, 0.08f, 0.42f), 0.02f)
                .Box(1, new Vector3(0, -0.3f, 0), new Vector3(0.42f, 0.08f, 0.42f), 0.02f);
            foreach (float x in new[] { -0.17f, 0.17f }) foreach (float z in new[] { -0.17f, 0.17f }) reactor.Box(0, new Vector3(x, 0, z), new Vector3(0.05f, 0.56f, 0.05f), 0.01f);
            var stand = new MeshKit(3).Box(1, new Vector3(0, 0.06f, 0), new Vector3(0.62f, 0.12f, 0.62f), 0.03f).Box(0, new Vector3(0, 0.3f, 0), new Vector3(0.24f, 0.4f, 0.24f), 0.03f, default, 0.8f);
            SaveObjective(ObjectiveKind.Reactor, reactor, 0.85f, stand, new[] { metal[0], metal[1], green });
        }

        private static void SaveObjective(ObjectiveKind kind, MeshKit turning, float centre, MeshKit stand, Material[] materials)
        {
            var go = new GameObject("Objective" + kind);
            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            Transform Piece(string name, MeshKit kit, float y)
            {
                var piece = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                piece.transform.SetParent(visual.transform, false);
                piece.transform.localPosition = new Vector3(0, y, 0);
                piece.GetComponent<MeshFilter>().sharedMesh = RobotFactory.SaveAsset(kit.Build($"Objective_{kind}_{name}"), $"{RoomDir}/Objective{kind}{name}.asset");
                piece.GetComponent<MeshRenderer>().sharedMaterials = materials;
                return piece.transform;
            }
            var spinner = Piece("Turning", turning, centre);
            if (stand != null) Piece("Stand", stand, 0);
            var mark = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(mark.GetComponent<Collider>());
            mark.name = "FloorGlow";
            mark.transform.SetParent(visual.transform, false);
            mark.transform.localPosition = new Vector3(0, 0.01f, 0);
            mark.transform.localRotation = Quaternion.Euler(90, 0, 0);
            mark.transform.localScale = Vector3.one * (Objective.TouchDistance * 2.2f);
            mark.GetComponent<MeshRenderer>().sharedMaterial = ArSceneBuilder.Unlit("GoalGlow", Glow, new Color(0.3f, 1f, 0.5f, 0.55f));
            mark.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            Object solid = null;
            if (kind == ObjectiveKind.Reactor)
            {
                var capsule = go.AddComponent<CapsuleCollider>();
                capsule.center = new Vector3(0, 0.62f, 0);
                capsule.height = 1.24f;
                capsule.radius = 0.27f;
                solid = capsule;
            }
            var burst = Particles("Burst", go.transform, new Color(0.45f, 1f, 0.6f), 50, 0.9f, 2.6f, 0.04f, 180f, 0.6f);
            burst.transform.localPosition = new Vector3(0, centre, 0);
            var objective = go.AddComponent<Objective>();
            UiFactory.Wire(objective, ("visual", visual), ("spinner", spinner), ("burst", burst));
            if (solid != null) UiFactory.Wire(objective, ("solid", solid));
            var data = new SerializedObject(objective);
            data.FindProperty("kind").intValue = (int)kind;
            data.FindProperty("centreHeight").floatValue = centre;
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/Objective{kind}.prefab");
            Object.DestroyImmediate(go);
        }

        internal static Material Lit(string name, Color colour, float metallic, float smooth, Color emission)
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

        private static TouchStick BuildHud(RectTransform safe, CombatDirector director)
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

            var vitals = Plate("Vitals", fightRect, 0, 0.8f, 0.24f, 0.915f);
            UiFactory.Text("HealthLabel", vitals, 0.06f, 0.5f, 0.5f, 0.92f, "HEALTH", 17, UiPalette.Muted, TextAlignmentOptions.Left, true, 3);
            var healthText = UiFactory.Text("Health", vitals, 0.5f, 0.48f, 0.94f, 0.94f, "100", 32, UiPalette.Text, TextAlignmentOptions.Right, true);
            var healthFill = Bar("HealthBar", vitals, 0.06f, 0.33f, 0.94f, 0.45f, UiPalette.Text);
            var shieldFill = Bar("ShieldBar", vitals, 0.06f, 0.16f, 0.94f, 0.23f, UiPalette.Teal);

            var wave = Plate("Wave", fightRect, 0.37f, 0.875f, 0.63f, 1);
            var waveText = UiFactory.Text("WaveText", wave, 0.05f, 0.42f, 0.95f, 0.94f, "", 34, UiPalette.Text, TextAlignmentOptions.Center, true, 3);
            var status = UiFactory.Text("Status", wave, 0.05f, 0.1f, 0.95f, 0.42f, "", 19, UiPalette.Muted, TextAlignmentOptions.Center, true, 1);
            var boss = UiFactory.Rect("BossBar", fightRect, 0.32f, 0.79f, 0.68f, 0.855f);
            var bossGroup = boss.gameObject.AddComponent<CanvasGroup>();
            var bossName = UiFactory.Text("BossName", boss, 0, 0.4f, 1, 1, "", 21, UiPalette.Text, TextAlignmentOptions.Center, true, 4);
            var bossFill = Bar("BossHealth", boss, 0, 0.1f, 1, 0.3f, UiPalette.Danger);

            var score = Plate("Score", fightRect, 0.73f, 0.915f, 0.875f, 1);
            UiFactory.Text("ScoreLabel", score, 0.09f, 0.1f, 0.5f, 0.9f, "SCORE", 16, UiPalette.Muted, TextAlignmentOptions.Left, true, 2);
            var scoreText = UiFactory.Text("ScoreText", score, 0.4f, 0.1f, 0.91f, 0.9f, "0", 28, UiPalette.Text, TextAlignmentOptions.Right, true);

            var crosshair = Icon("Crosshair", indicators, Vector2.zero, 74, cross, UiPalette.Text);
            var hitMarker = Icon("HitMarker", indicators, Vector2.zero, 84, marker, Color.white);
            var damageArrow = UiFactory.Rect("DamageArrow", indicators, 0.5f, 0.5f, 0.5f, 0.5f);
            Icon("Tip", damageArrow, new Vector2(0, 165), 90, arrow, UiPalette.Danger).transform.localRotation = Quaternion.Euler(0, 0, 90);
            var arrows = new Object[5];
            for (int i = 0; i < arrows.Length; i++) arrows[i] = Icon("EnemyArrow" + i, indicators, Vector2.zero, 64, arrow, UiPalette.Teal);

            var goalArrow = Icon("GoalArrow", indicators, Vector2.zero, 74, arrow, Color.white);

            var stickBase = Icon("Stick", fightRect, new Vector2(170, 170), 280, disc, UiPalette.Fade(UiPalette.Void, 0.35f), Vector2.zero);
            stickBase.raycastTarget = true;
            Icon("Ring", stickBase.rectTransform, Vector2.zero, 280, ring, UiPalette.Fade(UiPalette.Muted, 0.6f));
            var knob = Icon("Knob", stickBase.rectTransform, Vector2.zero, 120, disc, UiPalette.Fade(UiPalette.Muted, 0.6f));
            var stick = stickBase.gameObject.AddComponent<TouchStick>();
            UiFactory.Wire(stick, ("knob", knob.rectTransform));
            stickBase.gameObject.SetActive(false); // Only virtual arenas on a phone show it.

            var fire = Icon("Fire", fightRect, new Vector2(-135, 135), 250, disc, UiPalette.Fade(UiPalette.Void, 0.5f), new Vector2(1, 0));
            fire.raycastTarget = true;
            Icon("Ring", fire.rectTransform, Vector2.zero, 250, ring, UiPalette.Fade(UiPalette.Text, 0.75f));
            Icon("Sight", fire.rectTransform, Vector2.zero, 120, cross, Color.white);
            var hold = fire.gameObject.AddComponent<HoldButton>();
            UiFactory.Wire(hold, ("visual", fire.rectTransform));

            var reload = Icon("Reload", fightRect, new Vector2(-355, 85), 150, disc, UiPalette.Fade(UiPalette.Void, 0.6f), new Vector2(1, 0));
            reload.raycastTarget = true;
            Icon("Ring", reload.rectTransform, Vector2.zero, 150, ring, UiPalette.Fade(UiPalette.Muted, 0.6f));
            var progress = Icon("Progress", reload.rectTransform, Vector2.zero, 150, ring, UiPalette.Amber);
            progress.type = Image.Type.Filled;
            progress.fillMethod = Image.FillMethod.Radial360;
            progress.fillOrigin = (int)Image.Origin360.Top;
            progress.fillAmount = 0;
            UiFactory.Text("Label", reload.rectTransform, 0.12f, 0.3f, 0.88f, 0.7f, "RELOAD", 22, UiPalette.Text, TextAlignmentOptions.Center, true, 1);
            var reloadButton = reload.gameObject.AddComponent<Button>();
            reloadButton.targetGraphic = reload;
            var ammo = Plate("Ammo", fightRect, 0.82f, 0.36f, 1, 0.5f);
            var switchButton = ammo.gameObject.AddComponent<Button>();
            switchButton.targetGraphic = ammo.GetComponent<Image>();
            switchButton.targetGraphic.raycastTarget = true;
            var weaponName = UiFactory.Text("WeaponName", ammo, 0.06f, 0.62f, 0.94f, 0.96f, "", 22, UiPalette.Muted, TextAlignmentOptions.Right, true, 2);
            var ammoText = UiFactory.Text("Loaded", ammo, 0.05f, 0.04f, 0.56f, 0.64f, "", 50, UiPalette.Text, TextAlignmentOptions.Right, true);
            var reserve = UiFactory.Text("Reserve", ammo, 0.6f, 0.04f, 0.95f, 0.56f, "", 24, UiPalette.Muted, TextAlignmentOptions.Left, true);

            var news = UiFactory.Rect("Announcement", fightRect, 0.27f, 0.575f, 0.73f, 0.765f);
            var newsGroup = news.gameObject.AddComponent<CanvasGroup>();
            newsGroup.blocksRaycasts = false;
            UiFactory.Image(news, UiSprites.Panel, UiPalette.Fade(UiPalette.Void, 0.72f));
            var newsTitle = UiFactory.Text("Title", news, 0, 0.4f, 1, 1, "", 54, UiPalette.Text, TextAlignmentOptions.Center, true, 10);
            var newsBody = UiFactory.Text("Body", news, 0, 0, 1, 0.4f, "", 26, UiPalette.Text, TextAlignmentOptions.Center);

            var brief = UiFactory.Rect("Briefing", safe, 0.17f, 0.02f, 0.83f, 0.5f);
            var briefing = brief.gameObject.AddComponent<CanvasGroup>();
            UiFactory.Image(brief, UiSprites.Panel, UiPalette.Fade(UiPalette.Panel, 0.94f));
            UiFactory.Image(UiFactory.Rect("Outline", brief, 0, 0, 1, 1), UiSprites.Outline, UiPalette.Line);
            var heading = UiFactory.Text("Title", brief, 0.04f, 0.76f, 0.96f, 0.95f, "CHOOSE YOUR FIGHT", 32, UiPalette.Text, TextAlignmentOptions.Left, true, 3);
            // CombatHud spreads as many of these as the mode has fights.
            var buttons = new Object[6];
            var notes = new Object[6];
            for (int i = 0; i < buttons.Length; i++)
            {
                float x = 0.04f + 0.1f * i;
                notes[i] = UiFactory.Text("Note" + i, brief, x, 0.42f, x + 0.45f, 0.74f, "", 22, UiPalette.Muted, TextAlignmentOptions.BottomLeft);
                buttons[i] = UiFactory.Button("Variant" + i, brief, x, 0.09f, x + 0.45f, 0.39f, "", i == 0, 25, Core.UiCue.Deploy);
            }
            var back = UiFactory.Button("Back", brief, 0.3f, 0.09f, 0.7f, 0.39f, "BACK TO MODES", true, 26, Core.UiCue.Back);

            var hud = new GameObject("CombatHud").AddComponent<CombatHud>();
            UiFactory.Wire(hud, ("director", director), ("canvas", canvas), ("briefing", briefing), ("briefingTitle", heading), ("backButton", back),
                ("fight", fight), ("healthFill", healthFill), ("shieldFill", shieldFill), ("healthText", healthText), ("waveText", waveText), ("statusText", status),
                ("scoreText", scoreText), ("ammoText", ammoText), ("reserveText", reserve), ("reloadRing", progress), ("fireButton", hold), ("reloadButton", reloadButton),
                ("crosshair", crosshair), ("hitMarker", hitMarker), ("damageFlash", flash), ("damageArrow", damageArrow), ("announcement", newsGroup),
                ("announcementTitle", newsTitle), ("announcementBody", newsBody), ("bossBar", bossGroup), ("bossFill", bossFill), ("bossName", bossName), ("switchButton", switchButton), ("weaponName", weaponName), ("goalArrow", goalArrow));
            UiFactory.WireArray(hud, "variantButtons", buttons);
            UiFactory.WireArray(hud, "variantNotes", notes);
            UiFactory.WireArray(hud, "arrows", arrows);
            DroneBuilder.BuildHud(fightRect, indicators, canvas, director);
            return stick;
        }

        internal static float Edge(float distance, float sharpness) => Mathf.Clamp01(distance * sharpness);

        internal static RectTransform Plate(string name, Transform parent, float x0, float y0, float x1, float y1)
        {
            var rect = UiFactory.Rect(name, parent, x0, y0, x1, y1);
            var fill = UiPalette.Void; fill.a = 0.6f;
            UiFactory.Image(rect, UiSprites.Panel, fill);
            var line = UiPalette.Fade(UiPalette.Muted, 0.28f);
            UiFactory.Image(UiFactory.Rect("Outline", rect, 0, 0, 1, 1), UiSprites.Outline, line);
            return rect;
        }

        internal static RectTransform Bar(string name, Transform parent, float x0, float y0, float x1, float y1, Color colour)
        {
            var track = UiFactory.Rect(name, parent, x0, y0, x1, y1);
            var back = UiPalette.Fade(UiPalette.Line, 0.8f);
            UiFactory.Image(track, null, back);
            var fill = UiFactory.Rect("Fill", track, 0, 0, 1, 1);
            UiFactory.Image(fill, null, colour);
            return fill;
        }

        internal static Image Icon(string name, Transform parent, Vector2 position, float size, Sprite sprite, Color colour, Vector2? anchor = null)
        {
            var at = anchor ?? new Vector2(0.5f, 0.5f);
            var rect = UiFactory.Rect(name, parent, at.x, at.y, at.x, at.y);
            rect.sizeDelta = Vector2.one * size;
            rect.anchoredPosition = position;
            return UiFactory.Image(rect, sprite, colour);
        }
    }
}
