using System.Collections.Generic;
using UnityEngine;

namespace ARCombatArena.EditorTools
{
    /// <summary>The flying robots of Reality Combat. Their origin is the middle of the body, and the eye looks along +Z.</summary>
    public static partial class RobotFactory
    {
        /// <summary>A narrow dart between two fans. The smallest and quickest.</summary>
        public static GameObject BuildScout()
        {
            var root = Airframe("Scout", new Color(0.34f, 0.36f, 0.37f), new Color(1f, 0.55f, 0.16f), out var body, out var m, new MeshKit(3)
                .Loft(Armour, Vector3.zero, new Vector3(90, 0, 0), new MeshKit.Ring(-0.19f, 0.018f, 0.014f), new MeshKit.Ring(-0.1f, 0.05f, 0.042f), new MeshKit.Ring(0.03f, 0.066f, 0.058f, 0, 0, 3f), new MeshKit.Ring(0.12f, 0.05f, 0.046f, 0, 0, 3f), new MeshKit.Ring(0.15f, 0.034f, 0.032f))
                .Box(Metal, new Vector3(0, -0.055f, 0.0f), new Vector3(0.05f, 0.03f, 0.17f), 0.008f)
                .Box(Armour, new Vector3(0, 0.075f, -0.11f), new Vector3(0.012f, 0.085f, 0.09f), 0.004f, new Vector3(-28, 0, 0), 0.5f)
                .Box(Metal, new Vector3(0, 0, -0.015f), new Vector3(0.24f, 0.016f, 0.036f), 0.005f)
                .Box(Glow, new Vector3(0, -0.012f, -0.182f), new Vector3(0.02f, 0.012f, 0.02f), 0.004f)
                .Box(Glow, new Vector3(0.05f, 0.028f, 0.05f), new Vector3(0.006f, 0.006f, 0.08f), 0.002f, new Vector3(0, 6, 0))
                .Box(Glow, new Vector3(-0.05f, 0.028f, 0.05f), new Vector3(0.006f, 0.006f, 0.08f), 0.002f, new Vector3(0, -6, 0)));
            Lens(body, m, new Vector3(0, 0.03f, 0.145f), 0.03f);
            foreach (float side in Sides)
            {
                var wing = Part("Wing" + Name(side), body, new Vector3(0.155f * side, 0, -0.015f), m, Duct(new MeshKit(3), Vector3.zero, 0.088f, 0.034f)
                    .Box(Armour, new Vector3(0.082f * side, 0.012f, -0.03f), new Vector3(0.02f, 0.02f, 0.13f), 0.006f, new Vector3(0, 0, 14 * side)));
                Rotor(wing, m, Vector3.zero, 0.074f, 3);
                Gun("Cannon" + Name(side), body, m, new Vector3(0.03f * side, -0.07f, 0.06f), 0.009f, 0.1f);
            }
            Fly(root, "Scout", 1.25f);
            return root;
        }

        /// <summary>Four fans on a cross frame around an armoured hull, with a cannon under each side.</summary>
        public static GameObject BuildAssault()
        {
            var kit = new MeshKit(3)
                .Box(Armour, new Vector3(0, 0.01f, 0), new Vector3(0.19f, 0.11f, 0.3f), 0.032f, default, 0.84f)
                .Box(Armour, new Vector3(0, 0.03f, 0.15f), new Vector3(0.13f, 0.075f, 0.1f), 0.022f, new Vector3(14, 0, 0), 0.8f)
                .Box(Metal, new Vector3(0, -0.055f, 0.01f), new Vector3(0.14f, 0.035f, 0.25f), 0.01f)
                .Box(Metal, new Vector3(0, 0.07f, -0.06f), new Vector3(0.09f, 0.02f, 0.13f), 0.006f)
                .Box(Glow, new Vector3(0, 0.083f, -0.06f), new Vector3(0.05f, 0.004f, 0.1f), 0.001f)
                .Cylinder(Metal, new Vector3(0, 0.012f, -0.165f), new Vector3(90, 0, 0), 0.042f, 0.05f, 18).Cylinder(Glow, new Vector3(0, 0.012f, -0.191f), new Vector3(90, 0, 0), 0.03f, 0.006f, 18);
            foreach (float side in Sides)
                foreach (float end in Sides)
                    kit.Box(Metal, new Vector3(0.14f * side, 0.02f, 0.11f * end), new Vector3(0.16f, 0.022f, 0.032f), 0.006f, new Vector3(0, -32 * side * end, 0));
            var root = Airframe("Assault", new Color(0.12f, 0.145f, 0.175f), new Color(1f, 0.38f, 0.1f), out var body, out var m, kit);
            Lens(body, m, new Vector3(0, 0.045f, 0.2f), 0.036f);
            foreach (float side in Sides)
            {
                var fans = new MeshKit(3);
                foreach (float end in Sides)
                {
                    Duct(fans, new Vector3(0.02f * side, 0, 0.165f * end), 0.105f, 0.045f);
                    fans.Box(Armour, new Vector3(0.118f * side, 0.006f, 0.165f * end), new Vector3(0.028f, 0.05f, 0.12f), 0.01f, new Vector3(0, 0, -8 * side))
                        .Box(Glow, new Vector3(0.134f * side, 0.006f, 0.165f * end), new Vector3(0.005f, 0.01f, 0.07f), 0.002f);
                }
                var wing = Part("Wing" + Name(side), body, new Vector3(0.215f * side, 0.02f, 0), m, fans);
                foreach (float end in Sides) Rotor(wing, m, new Vector3(0.02f * side, 0, 0.165f * end), 0.09f, 4);
                Gun("Cannon" + Name(side), body, m, new Vector3(0.075f * side, -0.085f, 0.1f), 0.015f, 0.17f);
            }
            Fly(root, "Assault", 1.15f);
            return root;
        }

        /// <summary>A slow armoured gunship between two large turbines.</summary>
        public static GameObject BuildHeavy()
        {
            var kit = new MeshKit(3)
                .Box(Armour, Vector3.zero, new Vector3(0.34f, 0.24f, 0.44f), 0.07f, default, 0.82f)
                .Box(Armour, new Vector3(0, 0.02f, 0.235f), new Vector3(0.26f, 0.16f, 0.1f), 0.035f, new Vector3(10, 0, 0), 0.86f)
                .Box(Armour, new Vector3(0, 0.125f, -0.05f), new Vector3(0.2f, 0.06f, 0.3f), 0.02f, default, 0.8f)
                .Box(Metal, new Vector3(0, -0.125f, 0.02f), new Vector3(0.24f, 0.06f, 0.36f), 0.018f)
                .Box(Metal, new Vector3(0, 0, -0.01f), new Vector3(0.52f, 0.05f, 0.1f), 0.014f)
                .Box(Glow, new Vector3(0, 0.1565f, 0.02f), new Vector3(0.1f, 0.006f, 0.05f), 0.002f);
            foreach (float side in Sides)
            {
                kit.Box(Armour, new Vector3(0.165f * side, -0.01f, 0.1f), new Vector3(0.05f, 0.2f, 0.2f), 0.018f, new Vector3(0, -10 * side, 0), 0.9f)
                    .Box(Armour, new Vector3(0.165f * side, -0.01f, -0.13f), new Vector3(0.05f, 0.18f, 0.16f), 0.018f, new Vector3(0, 8 * side, 0), 0.9f)
                    .Cylinder(Metal, new Vector3(0.07f * side, 0.03f, -0.235f), new Vector3(90, 0, 0), 0.048f, 0.07f, 18).Cylinder(Glow, new Vector3(0.07f * side, 0.03f, -0.271f), new Vector3(90, 0, 0), 0.034f, 0.006f, 18);
                for (int i = 0; i < 4; i++) kit.Box(Metal, new Vector3(0.05f * side, 0.158f, -0.06f - i * 0.03f), new Vector3(0.06f, 0.008f, 0.012f), 0.002f);
            }
            var root = Airframe("Heavy", new Color(0.19f, 0.2f, 0.15f), new Color(1f, 0.3f, 0.1f), out var body, out var m, kit);
            Lens(body, m, new Vector3(0, 0.07f, 0.285f), 0.042f);
            foreach (float side in Sides)
            {
                var wing = Part("Wing" + Name(side), body, new Vector3(0.345f * side, 0.01f, -0.01f), m, Duct(new MeshKit(3), Vector3.zero, 0.15f, 0.085f)
                    .Plate(Armour, Metal, Vector3.zero, Vector3.zero, side > 0 ? -70 : 110, side > 0 ? 70 : 250, 0.014f, new MeshKit.Ring(-0.07f, 0.165f, 0.165f, 0, 0, 2f), new MeshKit.Ring(0, 0.18f, 0.18f, 0, 0, 2f), new MeshKit.Ring(0.07f, 0.165f, 0.165f, 0, 0, 2f))
                    .Box(Glow, new Vector3(0.184f * side, 0, 0), new Vector3(0.008f, 0.014f, 0.1f), 0.003f));
                Rotor(wing, m, Vector3.zero, 0.13f, 6);
                Gun("Cannon" + Name(side), body, m, new Vector3(0.075f * side, -0.13f, 0.2f), 0.026f, 0.26f);
            }
            Fly(root, "Heavy", 0.8f);
            return root;
        }

        /// <summary>A flat, dark wing without open fans. Only its eye and a thin line of light give it away.</summary>
        public static GameObject BuildStealth()
        {
            var kit = new MeshKit(3)
                .Box(Armour, new Vector3(0, 0, 0.02f), new Vector3(0.14f, 0.05f, 0.34f), 0.022f, default, 0.7f)
                .Box(Armour, new Vector3(0, 0.005f, 0.17f), new Vector3(0.1f, 0.036f, 0.12f), 0.016f, new Vector3(6, 0, 0), 0.7f)
                .Box(Metal, new Vector3(0, -0.026f, -0.02f), new Vector3(0.09f, 0.02f, 0.22f), 0.006f)
                .Box(Glow, new Vector3(0, 0.002f, -0.152f), new Vector3(0.08f, 0.008f, 0.006f), 0.002f);
            var root = Airframe("Stealth", new Color(0.045f, 0.05f, 0.065f), new Color(0.5f, 0.42f, 0.9f), out var body, out var m, kit);
            Lens(body, m, new Vector3(0, 0.022f, 0.225f), 0.026f);
            foreach (float side in Sides)
            {
                Part("Wing" + Name(side), body, new Vector3(0.05f * side, 0, 0), m, new MeshKit(3)
                    .Box(Armour, new Vector3(0.1f * side, 0, 0.0f), new Vector3(0.2f, 0.024f, 0.2f), 0.01f, new Vector3(0, 28 * side, -3 * side))
                    .Box(Armour, new Vector3(0.235f * side, 0.006f, -0.075f), new Vector3(0.17f, 0.018f, 0.13f), 0.008f, new Vector3(0, 40 * side, 7 * side))
                    .Box(Armour, new Vector3(0.315f * side, 0.045f, -0.14f), new Vector3(0.012f, 0.08f, 0.09f), 0.005f, new Vector3(-24, 8 * side, -22 * side), 0.55f)
                    .Box(Metal, new Vector3(0.12f * side, 0.012f, 0.03f), new Vector3(0.09f, 0.012f, 0.09f), 0.004f, new Vector3(0, 28 * side, -3 * side))
                    .Box(Glow, new Vector3(0.15f * side, 0.002f, 0.085f), new Vector3(0.17f, 0.004f, 0.005f), 0.001f, new Vector3(0, 31 * side, -2 * side)));
                Gun("Cannon" + Name(side), body, m, new Vector3(0.05f * side, -0.034f, 0.1f), 0.01f, 0.12f);
            }
            Fly(root, "Stealth", 1f);
            return root;
        }

        /// <summary>The Overseer: a great armoured eye inside turning rings, with six arms. About 1.3 m across.</summary>
        public static GameObject BuildOverseer()
        {
            var kit = new MeshKit(3)
                .Sphere(Metal, Vector3.zero, 0.2f, 28)
                .Lathe(Armour, new Vector3(0, 0, 0.03f), new Vector3(90, 0, 0), 28, new Vector2(0.1f, 0.2f), new Vector2(0.17f, 0.17f), new Vector2(0.215f, 0.09f), new Vector2(0.225f, 0.02f), new Vector2(0.2f, 0.01f))
                .Box(Armour, new Vector3(0, 0.19f, -0.03f), new Vector3(0.15f, 0.1f, 0.26f), 0.03f, new Vector3(-8, 0, 0), 0.7f)
                .Box(Armour, new Vector3(0, -0.19f, -0.03f), new Vector3(0.13f, 0.09f, 0.22f), 0.03f, new Vector3(8, 0, 0), 1.2f)
                .Cylinder(Metal, new Vector3(0, 0, -0.2f), new Vector3(90, 0, 0), 0.11f, 0.12f, 24).Cylinder(Glow, new Vector3(0, 0, -0.262f), new Vector3(90, 0, 0), 0.08f, 0.01f, 24);
            for (int i = 0; i < 6; i++)
            {
                float turn = i * 60f + 30f;
                var way = Quaternion.Euler(0, 0, turn) * Vector3.up;
                kit.Box(Metal, way * 0.31f + Vector3.back * 0.04f, new Vector3(0.045f, 0.26f, 0.06f), 0.014f, new Vector3(0, 0, turn), 0.75f);
            }
            var root = Airframe("Overseer", new Color(0.2f, 0.055f, 0.06f), new Color(1f, 0.16f, 0.14f), out var body, out var m, kit);
            Lens(body, m, new Vector3(0, 0, 0.205f), 0.085f);
            foreach (float side in Sides)
            {
                var wing = Part("Wing" + Name(side), body, new Vector3(0.44f * side, 0, -0.04f), m, new MeshKit(3)
                    .Box(Armour, new Vector3(0.02f * side, 0, 0), new Vector3(0.11f, 0.38f, 0.17f), 0.035f, new Vector3(0, 0, 6 * side), 0.8f)
                    .Box(Armour, new Vector3(0.06f * side, 0.24f, 0), new Vector3(0.06f, 0.2f, 0.11f), 0.02f, new Vector3(0, 0, 24 * side), 0.4f)
                    .Box(Armour, new Vector3(0.06f * side, -0.24f, 0), new Vector3(0.05f, 0.18f, 0.1f), 0.018f, new Vector3(0, 0, 156 * side), 0.4f)
                    .Box(Glow, new Vector3(0.078f * side, 0, 0.03f), new Vector3(0.008f, 0.22f, 0.02f), 0.003f, new Vector3(0, 0, 6 * side))
                    .Box(Metal, new Vector3(0, -0.02f, 0.08f), new Vector3(0.07f, 0.12f, 0.06f), 0.016f));
                Gun("Cannon" + Name(side), wing, m, new Vector3(0, -0.02f, 0.13f), 0.03f, 0.26f);
            }
            // Two broken rings that turn against each other.
            foreach (float way in Sides)
            {
                var ring = Part(way > 0 ? "RingOuter" : "RingInner", body, new Vector3(0, 0, way > 0 ? -0.06f : 0.02f), m, RingSegments(way > 0 ? 0.56f : 0.335f, way > 0 ? 4 : 3, way > 0 ? 0.07f : 0.045f));
                ring.localRotation = Quaternion.Euler(way > 0 ? 90 : -90, 0, 0);
            }
            Fly(root, "Overseer", 0.55f);
            return root;
        }

        // ---- Parts they share ----

        private static readonly float[] Sides = { -1f, 1f };
        private static string Name(float side) => side < 0 ? "L" : "R";

        private static GameObject Airframe(string name, Color armour, Color glow, out Transform body, out Material[] materials, MeshKit kit)
        {
            materials = Materials(name, armour, glow);
            var root = new GameObject(name);
            body = Part("Body", root.transform, Vector3.zero, materials, kit);
            return root;
        }

        private static void Lens(Transform body, Material[] materials, Vector3 at, float radius) =>
            Part("Eye", body, at, materials, new MeshKit(3)
                .Sphere(Glow, Vector3.zero, radius, 20)
                .Lathe(Metal, Vector3.zero, new Vector3(90, 0, 0), 22, new Vector2(radius * 1.02f, -radius * 0.5f), new Vector2(radius * 1.4f, -radius * 0.5f), new Vector2(radius * 1.4f, radius * 0.25f), new Vector2(radius * 1.02f, radius * 0.45f)));

        private static MeshKit Duct(MeshKit kit, Vector3 at, float radius, float height) => kit.Lathe(Metal, at, Vector3.zero, 26,
            new Vector2(radius * 0.84f, -height * 0.5f), new Vector2(radius, -height * 0.36f), new Vector2(radius, height * 0.36f), new Vector2(radius * 0.93f, height * 0.5f),
            new Vector2(radius * 0.84f, height * 0.4f), new Vector2(radius * 0.84f, -height * 0.5f))
            .Box(Metal, at + Vector3.down * height * 0.25f, new Vector3(radius * 1.7f, height * 0.14f, height * 0.3f), 0.002f);

        private static void Rotor(Transform parent, Material[] materials, Vector3 at, float radius, int blades)
        {
            var kit = new MeshKit(3).Cylinder(Metal, Vector3.zero, Vector3.zero, radius * 0.2f, radius * 0.3f, 14);
            for (int i = 0; i < blades; i++)
            {
                float turn = 360f / blades * i;
                kit.Box(Metal, Quaternion.Euler(0, turn, 0) * new Vector3(0, 0, radius * 0.56f), new Vector3(radius * 0.2f, radius * 0.03f, radius * 0.84f), 0.001f, new Vector3(0, turn, 14));
            }
            Part("Rotor" + parent.childCount, parent, at, materials, kit);
        }

        private static void Gun(string name, Transform parent, Material[] materials, Vector3 at, float bore, float length) =>
            Part(name, parent, at, materials, new MeshKit(3)
                .Box(Metal, new Vector3(0, 0, -length * 0.1f), new Vector3(bore * 2.9f, bore * 2.9f, length * 0.6f), bore * 0.5f)
                .Cylinder(Metal, new Vector3(0, 0, length * 0.35f), new Vector3(90, 0, 0), bore, length * 0.5f, 16)
                .Cylinder(Metal, new Vector3(0, 0, length * 0.58f), new Vector3(90, 0, 0), bore * 1.3f, length * 0.12f, 16)
                .Cylinder(Glow, new Vector3(0, 0, length * 0.645f), new Vector3(90, 0, 0), bore * 0.8f, length * 0.02f, 14));

        private static MeshKit RingSegments(float radius, int count, float height)
        {
            var kit = new MeshKit(3);
            float step = 360f / count;
            for (int i = 0; i < count; i++)
            {
                kit.Plate(Armour, Metal, Vector3.zero, Vector3.zero, i * step + 6f, (i + 1) * step - 12f, 0.02f,
                    new MeshKit.Ring(-height * 0.5f, radius * 0.96f, radius * 0.96f, 0, 0, 2f), new MeshKit.Ring(0, radius, radius, 0, 0, 2f), new MeshKit.Ring(height * 0.5f, radius * 0.96f, radius * 0.96f, 0, 0, 2f));
                float middle = (i + 0.5f) * step * Mathf.Deg2Rad;
                kit.Box(Glow, new Vector3(Mathf.Cos(middle), 0, Mathf.Sin(middle)) * (radius * 1.004f), new Vector3(0.012f, height * 0.18f, radius * 0.35f), 0.002f, new Vector3(0, -(i + 0.5f) * step, 0));
            }
            return kit;
        }

        /// <summary>The animations every flying robot has. Flight itself and the turning fans come from DroneFlight.</summary>
        private static void Fly(GameObject root, string name, float liveliness)
        {
            float k = liveliness;
            Vector3 gun = root.transform.Find("Body/CannonL") != null ? root.transform.Find("Body/CannonL").localPosition : Vector3.zero;
            var strike = new ClipMaker(0.35f, false).Move("Body", 2, 0f, -0.07f * k, 0f).Turn("Body", 0, 4, -9 * k, 0).Turn("Body/WingL", 2, 12 * k, 6, 0).Turn("Body/WingR", 2, -12 * k, -6, 0);
            if (gun != Vector3.zero) foreach (string side in new[] { "L", "R" }) strike.Move("Body/Cannon" + side, 2, gun.z, gun.z - 0.05f, gun.z);
            float eye = root.transform.Find("Body/Eye").localPosition.z;
            Animate(root, name, new Dictionary<string, ClipMaker>
            {
                ["Idle"] = new ClipMaker(1.8f / k, true).Move("Body", 1, 0, 0.03f * k, 0).Turn("Body", 2, -2 * k, 2 * k, -2 * k).Turn("Body/WingL", 2, -3, 3, -3).Turn("Body/WingR", 2, 3, -3, 3),
                ["Move"] = new ClipMaker(1.1f / k, true).Move("Body", 1, 0, 0.022f * k, 0).Turn("Body", 0, 7 * k, 10 * k, 7 * k).Turn("Body/WingL", 0, -7 * k, -11 * k, -7 * k).Turn("Body/WingR", 0, -7 * k, -11 * k, -7 * k),
                ["WindUp"] = new ClipMaker(0.8f, false).Move("Body", 1, 0, 0.03f, 0.04f).Turn("Body", 0, 0, -5, 4).Turn("Body/WingL", 2, 0, 10 * k, 12 * k).Turn("Body/WingR", 2, 0, -10 * k, -12 * k).Move("Body/Eye", 2, eye, eye - 0.01f, eye + 0.014f),
                ["Strike"] = strike,
                ["Hit"] = new ClipMaker(0.26f, false).Move("Body", 2, 0f, -0.06f * k, 0f).Turn("Body", 2, 0, 15 * k, 0).Turn("Body", 0, 0, -12 * k, 0),
                ["Die"] = new ClipMaker(0.8f, false).Move("Body", 1, 0, -0.12f, -0.6f).Turn("Body", 2, 0, 80 * k, 210 * k).Turn("Body", 0, 0, 30, 55).Turn("Body/WingL", 2, 0, 35, 60).Turn("Body/WingR", 2, 0, -20, -25),
                ["Appear"] = new ClipMaker(0.8f, false).Move("Body", 1, 0.5f, 0.1f, 0).Turn("Body", 1, 160 * k, 50, 0).Turn("Body/WingL", 2, 55, 30, 0).Turn("Body/WingR", 2, -55, -30, 0)
            });
        }
    }
}
