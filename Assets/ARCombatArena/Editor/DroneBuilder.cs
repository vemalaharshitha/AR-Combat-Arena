using System.Linq;
using ARCombatArena.AR;
using ARCombatArena.Combat;
using ARCombatArena.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace ARCombatArena.EditorTools
{
    /// <summary>Everything Reality Combat adds to the combat scenes: flying robots, their display and the scan display.</summary>
    internal static class DroneBuilder
    {
        private struct Airworthy { public float Range, Lowest, Highest, Circling, DodgeAfter, Radius, Spin, EyeReach; public Vector3 Hull; }

        private static Airworthy For(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Scout: return new Airworthy { Range = 2.3f, Lowest = -0.45f, Highest = 0.65f, Circling = 22f, DodgeAfter = 0.9f, Radius = 0.25f, Spin = 1500f, EyeReach = 0.055f, Hull = new Vector3(0.5f, 0.17f, 0.34f) };
                case EnemyKind.Assault: return new Airworthy { Range = 2.6f, Lowest = -0.35f, Highest = 0.6f, Circling = 15f, DodgeAfter = 1.3f, Radius = 0.34f, Spin = 1300f, EyeReach = 0.06f, Hull = new Vector3(0.66f, 0.2f, 0.44f) };
                case EnemyKind.Heavy: return new Airworthy { Range = 3f, Lowest = -0.35f, Highest = 0.35f, Circling = 7f, DodgeAfter = 0f, Radius = 0.5f, Spin = 900f, EyeReach = 0.068f, Hull = new Vector3(0.98f, 0.32f, 0.52f) };
                case EnemyKind.Stealth: return new Airworthy { Range = 2.5f, Lowest = -0.4f, Highest = 0.7f, Circling = 19f, DodgeAfter = 1.1f, Radius = 0.35f, Spin = 0f, EyeReach = 0.052f, Hull = new Vector3(0.68f, 0.13f, 0.42f) };
                default: return new Airworthy { Range = 3.3f, Lowest = -0.1f, Highest = 0.45f, Circling = 9f, DodgeAfter = 0f, Radius = 0.62f, Spin = 55f, EyeReach = 0.15f, Hull = new Vector3(1.05f, 0.62f, 0.5f) };
            }
        }

        public static void Save(EnemyKind kind, GameObject model, Color glow)
        {
            var spec = For(kind);
            var view = model.AddComponent<RobotView>();
            var enemy = model.AddComponent<Enemy>();
            var flight = model.AddComponent<DroneFlight>();
            var body = model.transform.Find("Body");
            var eye = body.Find("Eye");
            bool boss = kind == EnemyKind.Overseer;

            var hull = body.gameObject.AddComponent<BoxCollider>();
            hull.size = spec.Hull;
            hull.center = new Vector3(0, 0, -0.02f);

            var hitboxes = new System.Collections.Generic.List<Object> { hull };
            // The weak point stands out in front of the hull, so a shot from the front reaches it first.
            if (boss)
            {
                var core = new GameObject("WeakPoint", typeof(MeshFilter), typeof(MeshRenderer), typeof(SphereCollider));
                core.transform.SetParent(body, false);
                core.transform.localPosition = new Vector3(0, 0, 0.23f);
                core.GetComponent<MeshFilter>().sharedMesh = RobotFactory.SaveAsset(new MeshKit(1).Sphere(0, Vector3.zero, 0.095f).Build("DroneCore"), "Assets/ARCombatArena/Art/Models/Room/DroneCore.asset");
                core.GetComponent<MeshRenderer>().sharedMaterial = CombatBuilder.Lit("GoalGreen", new Color(0.2f, 0.8f, 0.35f), 0, 0.6f, new Color(0.25f, 2.4f, 0.6f));
                core.GetComponent<SphereCollider>().radius = spec.EyeReach;
                UiFactory.Wire(enemy, ("core", core.GetComponent<SphereCollider>()));
                core.SetActive(false);
            }
            else
            {
                var sensor = eye.gameObject.AddComponent<SphereCollider>();
                sensor.radius = spec.EyeReach;
                sensor.center = new Vector3(0, 0, Mathf.Max(0f, spec.Hull.z * 0.5f - eye.localPosition.z));
                hitboxes.Add(sensor);
                UiFactory.Wire(enemy, ("sensor", sensor));
            }

            float size = Mathf.Lerp(0.8f, 1.6f, Mathf.InverseLerp(0.25f, 0.62f, spec.Radius));
            var sparks = CombatBuilder.Particles("HitSparks", model.transform, new Color(1f, 0.85f, 0.5f), 14, 0.25f, 2.6f, 0.02f, 32f, 0.5f);
            var burst = CombatBuilder.Particles("DestructionBurst", model.transform, glow, boss ? 90 : 45, 0.8f, 2.6f * size, 0.04f * size, 180f, 1f);
            var cloud = CombatBuilder.Particles("Smoke", burst.transform, new Color(0.15f, 0.16f, 0.18f, 0.5f), 12, 1f, 0.6f, 0.34f * size, 180f, -0.1f, false);
            cloud.transform.localPosition = Vector3.zero;
            var trail = CombatBuilder.Particles("DamageSmoke", model.transform, new Color(0.13f, 0.14f, 0.16f, 0.4f), 8, 0.9f, 0.25f, 0.16f * size, 20f, -0.12f, false);
            trail.transform.localPosition = new Vector3(0, 0.04f, -0.1f);
            trail.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            var main = trail.main;
            main.loop = true;
            var emission = trail.emission;
            emission.SetBursts(new ParticleSystem.Burst[0]);
            emission.rateOverTime = 9f;

            UiFactory.Wire(view, ("hitSparks", sparks), ("destructionBurst", burst), ("damageSmoke", trail));
            if (kind == EnemyKind.Stealth) UiFactory.WireArray(view, "seenWhenCloaked", new Object[] { eye.GetComponent<MeshRenderer>() });
            string guns = boss ? "Body/WingL/CannonL|Body/WingR/CannonR" : "Body/CannonL|Body/CannonR";
            var muzzles = guns.Split('|').Select(g => (Object)CombatBuilder.Muzzle(model, g, model.transform.Find(g).GetComponent<MeshFilter>().sharedMesh.bounds.max.z + 0.01f)).ToArray();
            UiFactory.Wire(enemy, ("view", view), ("flight", flight));
            UiFactory.WireArray(enemy, "hitboxes", hitboxes.ToArray());
            UiFactory.WireArray(enemy, "muzzles", muzzles);
            var data = new SerializedObject(enemy);
            data.FindProperty("kind").intValue = (int)kind;
            data.FindProperty("chestHeight").floatValue = 0f;
            data.FindProperty("cloaks").boolValue = kind == EnemyKind.Stealth;
            object tuning = EnemyTuning.For(kind); // Boxed, so reflection reads the filled struct.
            foreach (var field in typeof(EnemyTuning).GetFields())
                data.FindProperty("tuning." + field.Name).floatValue = (float)field.GetValue(tuning);
            data.ApplyModifiedPropertiesWithoutUndo();

            var rotors = model.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Rotor") || t.name.StartsWith("Ring")).Cast<Object>().ToArray();
            UiFactory.WireArray(flight, "rotors", rotors);
            var craft = new SerializedObject(flight);
            craft.FindProperty("range").floatValue = spec.Range;
            craft.FindProperty("lowest").floatValue = spec.Lowest;
            craft.FindProperty("highest").floatValue = spec.Highest;
            craft.FindProperty("circling").floatValue = spec.Circling;
            craft.FindProperty("dodgeAfter").floatValue = spec.DodgeAfter;
            craft.FindProperty("radius").floatValue = spec.Radius;
            craft.FindProperty("rotorSpeed").floatValue = spec.Spin;
            craft.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(model, $"{CombatBuilder.PrefabDir}/{kind}.prefab");
            Object.DestroyImmediate(model);
        }

        public static void BuildHud(RectTransform fight, RectTransform indicators, Canvas canvas, CombatDirector director)
        {
            var brackets = ArSceneBuilder.Paint("TargetFrame", 256, p =>
            {
                float a = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)), b = Mathf.Min(Mathf.Abs(p.x), Mathf.Abs(p.y));
                return CombatBuilder.Edge(0.97f - a, 60) * CombatBuilder.Edge(a - 0.925f, 60) * CombatBuilder.Edge(b - 0.62f, 60);
            });
            var disc = ArSceneBuilder.Paint("HudDisc", 256, p => CombatBuilder.Edge(0.98f - p.magnitude, 50));
            var rings = ArSceneBuilder.Paint("Radar", 256, p =>
            {
                float r = p.magnitude, line = Mathf.Max(CombatBuilder.Edge(0.016f - Mathf.Abs(r - 0.95f), 90), 0.45f * CombatBuilder.Edge(0.01f - Mathf.Abs(r - 0.5f), 90));
                // The wedge is what the player sees now.
                bool ahead = r < 0.95f && p.y > 0f && Mathf.Abs(Mathf.Atan2(p.x, p.y)) < 32f * Mathf.Deg2Rad;
                return Mathf.Max(line, ahead ? 0.2f : 0f);
            });

            var world = UiFactory.Rect("DroneMarks", indicators, 0.5f, 0.5f, 0.5f, 0.5f);
            world.SetAsFirstSibling();
            var worldGroup = world.gameObject.AddComponent<CanvasGroup>();
            worldGroup.blocksRaycasts = worldGroup.interactable = false;
            var frame = CombatBuilder.Icon("TargetFrame", world, Vector2.zero, 200, brackets, UiPalette.Text);
            var name = UiFactory.Text("TargetName", frame.transform, 0.5f, 1, 0.5f, 1, "", 19, UiPalette.Text, TextAlignmentOptions.Bottom, true, 2);
            Place(name.rectTransform, new Vector2(0, 22), new Vector2(320, 26));
            var health = CombatBuilder.Bar("TargetHealth", frame.transform, 0.5f, 1, 0.5f, 1, UiPalette.Text);
            Place((RectTransform)health.parent, new Vector2(0, 4), new Vector2(120, 6));
            var note = UiFactory.Text("TargetNote", frame.transform, 0.5f, 0, 0.5f, 0, "", 19, UiPalette.Muted, TextAlignmentOptions.Top, true, 1);
            Place(note.rectTransform, new Vector2(0, -18), new Vector2(380, 26));

            var popups = new Object[4];
            for (int i = 0; i < popups.Length; i++)
            {
                var text = UiFactory.Text("Points" + i, world, 0.5f, 0.5f, 0.5f, 0.5f, "", 30, UiPalette.Text, TextAlignmentOptions.Left, true, 1);
                Place(text.rectTransform, new Vector2(290, -44), new Vector2(360, 36));
                popups[i] = text;
            }

            var own = UiFactory.Rect("Drones", fight, 0, 0, 1, 1);
            var group = own.gameObject.AddComponent<CanvasGroup>();
            var objective = UiFactory.Text("Objective", own, 0, 0.755f, 0.36f, 0.79f, "", 19, UiPalette.Muted, TextAlignmentOptions.Left, true, 1);
            var radar = CombatBuilder.Icon("Radar", own, new Vector2(88, -88), 176, disc, UiPalette.Fade(UiPalette.Void, 0.55f), new Vector2(0, 0.74f));
            CombatBuilder.Icon("Rings", radar.transform, Vector2.zero, 176, rings, UiPalette.Fade(UiPalette.Muted, 0.75f));
            CombatBuilder.Icon("You", radar.transform, Vector2.zero, 11, disc, UiPalette.Teal);
            var blips = new Object[8];
            for (int i = 0; i < blips.Length; i++) blips[i] = CombatBuilder.Icon("Blip" + i, radar.transform, Vector2.zero, 15, disc, UiPalette.Amber);

            var combo = CombatBuilder.Plate("Combo", own, 0.79f, 0.79f, 1, 0.895f);
            var comboGroup = combo.gameObject.AddComponent<CanvasGroup>();
            var comboTitle = UiFactory.Text("ComboTitle", combo, 0.06f, 0.3f, 0.68f, 0.95f, "", 21, UiPalette.Amber, TextAlignmentOptions.Left, true, 1);
            var comboValue = UiFactory.Text("ComboValue", combo, 0.66f, 0.26f, 0.95f, 0.98f, "", 36, UiPalette.Text, TextAlignmentOptions.Right, true);
            var comboFill = CombatBuilder.Bar("ComboTime", combo, 0.06f, 0.14f, 0.94f, 0.21f, UiPalette.Amber);

            // In the order of the weapons the mission hands out.
            var pictures = new[] { "WeaponRifle", "WeaponLongshot", "WeaponBreacher", "WeaponArcCaster" };
            var buttons = new Object[4];
            var edges = new Object[4];
            for (int i = 0; i < 4; i++)
            {
                float x = 0.72f + i * 0.0715f;
                var plate = CombatBuilder.Plate("Weapon" + i, own, x, 0.52f, x + 0.066f, 0.62f);
                var button = plate.gameObject.AddComponent<Button>();
                button.targetGraphic = plate.GetComponent<Image>();
                button.targetGraphic.raycastTarget = true;
                button.targetGraphic.color = UiPalette.Fade(UiPalette.Muted, 0.5f); // The weapons are dark, so they need a light ground.
                plate.gameObject.AddComponent<UiPress>().Configure(Core.UiCue.Click);
                edges[i] = plate.Find("Outline").GetComponent<Image>();
                var picture = UiFactory.Image(UiFactory.Rect("Picture", plate, 0.08f, 0.12f, 0.92f, 0.88f), MenuArt.Import(pictures[i], Vector4.zero, true), Color.white);
                picture.preserveAspect = true;
                buttons[i] = button;
            }

            var hud = new GameObject("DroneHud").AddComponent<DroneHud>();
            UiFactory.Wire(hud, ("director", director), ("canvas", canvas), ("group", group), ("worldGroup", worldGroup), ("frame", frame), ("targetName", name), ("targetNote", note),
                ("targetHealth", health), ("radar", radar.rectTransform), ("combo", comboGroup), ("comboTitle", comboTitle), ("comboValue", comboValue), ("comboFill", comboFill), ("objective", objective));
            UiFactory.WireArray(hud, "blips", blips);
            UiFactory.WireArray(hud, "popups", popups);
            UiFactory.WireArray(hud, "weapons", buttons);
            UiFactory.WireArray(hud, "weaponEdges", edges);
        }

        public static void BuildScan(RectTransform safe, ArSceneBuilder.Rig rig, CombatSpace space, CombatDirector director)
        {
            var area = UiFactory.Rect("Scan", safe, 0.14f, 0.36f, 0.86f, 0.9f);
            area.SetAsFirstSibling();
            var group = area.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = group.interactable = false;
            var corner = ArSceneBuilder.Paint("ScanCorner", 128, p => Mathf.Max(CombatBuilder.Edge(-0.9f - p.x, 60) * CombatBuilder.Edge(p.x + 0.97f, 60), CombatBuilder.Edge(p.y - 0.9f, 60) * CombatBuilder.Edge(0.97f - p.y, 60)));
            for (int i = 0; i < 4; i++)
            {
                bool right = i == 1 || i == 2, low = i >= 2;
                var mark = CombatBuilder.Icon("Corner" + i, area, new Vector2(right ? -35 : 35, low ? 35 : -35), 70, corner, UiPalette.Fade(UiPalette.Teal, 0.8f), new Vector2(right ? 1 : 0, low ? 0 : 1));
                mark.transform.localRotation = Quaternion.Euler(0, 0, -90 * i);
            }
            var sweep = UiFactory.Rect("Sweep", area, 0, 0.5f, 1, 0.5f);
            sweep.sizeDelta = new Vector2(0, 2);
            UiFactory.Image(sweep, null, UiPalette.Fade(UiPalette.Teal, 0.55f));
            var tracking = UiFactory.Text("Tracking", area, 0.06f, 0.88f, 0.36f, 0.97f, "", 20, UiPalette.Teal, TextAlignmentOptions.Left, true, 2);
            var found = UiFactory.Text("Found", area, 0.36f, 0.88f, 0.64f, 0.97f, "", 20, UiPalette.Text, TextAlignmentOptions.Center, true, 2);
            var floor = UiFactory.Text("Floor", area, 0.64f, 0.88f, 0.94f, 0.97f, "", 20, UiPalette.Text, TextAlignmentOptions.Right, true, 2);

            var banner = UiFactory.Rect("ScanBanner", safe, 0.27f, 0.575f, 0.73f, 0.765f);
            var bannerGroup = banner.gameObject.AddComponent<CanvasGroup>();
            bannerGroup.blocksRaycasts = bannerGroup.interactable = false;
            UiFactory.Image(banner, UiSprites.Panel, UiPalette.Fade(UiPalette.Void, 0.8f));
            UiFactory.Image(UiFactory.Rect("Outline", banner, 0, 0, 1, 1), UiSprites.Outline, UiPalette.Fade(UiPalette.Teal, 0.6f));
            var title = UiFactory.Text("Title", banner, 0.03f, 0.42f, 0.97f, 0.96f, "", 46, UiPalette.Text, TextAlignmentOptions.Center, true, 8);
            var body = UiFactory.Text("Body", banner, 0.03f, 0.08f, 0.97f, 0.42f, "", 25, UiPalette.Text, TextAlignmentOptions.Center);

            var scan = new GameObject("ScanDisplay").AddComponent<ScanDisplay>();
            UiFactory.Wire(scan, ("session", rig.Session), ("surfaces", rig.Surfaces), ("space", space), ("director", director), ("scan", group), ("sweep", sweep),
                ("tracking", tracking), ("found", found), ("area", floor), ("banner", bannerGroup), ("bannerTitle", title), ("bannerBody", body));
        }

        private static void Place(RectTransform rect, Vector2 at, Vector2 size)
        {
            rect.sizeDelta = size;
            rect.anchoredPosition = at;
        }
    }
}
