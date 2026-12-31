using System.Collections.Generic;
using UnityEngine;

namespace ARCombatArena.EditorTools
{
    /// <summary>Collects hard-surface shapes into one mesh with a submesh per material, so a robot part is one renderer.</summary>
    internal sealed class MeshKit
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<int>[] triangles;

        public MeshKit(int materials)
        {
            triangles = new List<int>[materials];
            for (int i = 0; i < materials; i++) triangles[i] = new List<int>();
        }

        /// <summary>A box with chamfered edges; the chamfers catch the light and stop it looking like a plain cube.</summary>
        public MeshKit Box(int material, Vector3 centre, Vector3 size, float bevel, Vector3 euler = default, float taper = 1f)
        {
            var rotation = Quaternion.Euler(euler);
            Vector3 h = size * 0.5f;
            bevel = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.95f);
            Vector3 P(int axis, float sx, float sy, float sz)
            {
                // The corner point that belongs to the face perpendicular to the given axis.
                var p = new Vector3(
                    sx * (h.x - (axis == 0 ? 0 : bevel)),
                    sy * (h.y - (axis == 1 ? 0 : bevel)),
                    sz * (h.z - (axis == 2 ? 0 : bevel)));
                float k = Mathf.Lerp(1f, taper, p.y / size.y + 0.5f);
                return centre + rotation * new Vector3(p.x * k, p.y, p.z * k);
            }

            foreach (float s in new[] { -1f, 1f })
            {
                Face(material, centre, P(0, s, -1, -1), P(0, s, 1, -1), P(0, s, 1, 1), P(0, s, -1, 1));
                Face(material, centre, P(1, -1, s, -1), P(1, 1, s, -1), P(1, 1, s, 1), P(1, -1, s, 1));
                Face(material, centre, P(2, -1, -1, s), P(2, 1, -1, s), P(2, 1, 1, s), P(2, -1, 1, s));
                foreach (float r in new[] { -1f, 1f })
                {
                    Face(material, centre, P(0, s, r, -1), P(0, s, r, 1), P(1, s, r, 1), P(1, s, r, -1));
                    Face(material, centre, P(1, -1, s, r), P(1, 1, s, r), P(2, 1, s, r), P(2, -1, s, r));
                    Face(material, centre, P(0, s, -1, r), P(0, s, 1, r), P(2, s, 1, r), P(2, s, -1, r));
                    foreach (float q in new[] { -1f, 1f })
                        Face(material, centre, P(0, s, r, q), P(1, s, r, q), P(2, s, r, q));
                }
            }
            return this;
        }

        /// <summary>Revolves a profile of (radius, height) points around the local Y axis.</summary>
        public MeshKit Lathe(int material, Vector3 centre, Vector3 euler, int sides, params Vector2[] profile)
        {
            var rotation = Quaternion.Euler(euler);
            Vector3 Point(Vector2 p, float angle) => centre + rotation * new Vector3(Mathf.Cos(angle) * p.x, p.y, Mathf.Sin(angle) * p.x);
            for (int ring = 0; ring + 1 < profile.Length; ring++)
            {
                Vector2 a = profile[ring], b = profile[ring + 1];
                Vector2 slope = (b - a).normalized;
                for (int side = 0; side < sides; side++)
                {
                    float a0 = side * Mathf.PI * 2f / sides, a1 = (side + 1) * Mathf.PI * 2f / sides;
                    Vector3 Normal(float angle) => rotation * new Vector3(Mathf.Cos(angle) * slope.y, -slope.x, Mathf.Sin(angle) * slope.y);
                    int start = vertices.Count;
                    vertices.AddRange(new[] { Point(a, a0), Point(b, a0), Point(b, a1), Point(a, a1) });
                    normals.AddRange(new[] { Normal(a0), Normal(a0), Normal(a1), Normal(a1) });
                    if (b.x > 1e-5f) triangles[material].AddRange(new[] { start, start + 1, start + 2 });
                    if (a.x > 1e-5f) triangles[material].AddRange(new[] { start, start + 2, start + 3 });
                }
            }
            return this;
        }

        public MeshKit Cylinder(int material, Vector3 centre, Vector3 euler, float radius, float length, int sides = 14)
        {
            float h = length * 0.5f, c = Mathf.Min(radius, h) * 0.18f;
            return Lathe(material, centre, euler, sides, new Vector2(0, -h), new Vector2(radius - c, -h), new Vector2(radius, -h + c),
                new Vector2(radius, h - c), new Vector2(radius - c, h), new Vector2(0, h));
        }

        public MeshKit Sphere(int material, Vector3 centre, float radius, int sides = 16)
        {
            var profile = new Vector2[9];
            for (int i = 0; i < profile.Length; i++)
            {
                float angle = Mathf.PI * (i / 8f - 0.5f);
                profile[i] = new Vector2(i == 0 || i == 8 ? 0 : Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
            }
            return Lathe(material, centre, Vector3.zero, sides, profile);
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.subMeshCount = triangles.Length;
            for (int i = 0; i < triangles.Length; i++) mesh.SetTriangles(triangles[i], i);
            mesh.RecalculateBounds();
            return mesh;
        }

        // Flat-shaded and always wound to face away from the shape's centre.
        private void Face(int material, Vector3 centre, params Vector3[] corners)
        {
            Vector3 normal = Vector3.Cross(corners[1] - corners[0], corners[2] - corners[0]).normalized;
            if (Vector3.Dot(normal, corners[0] - centre) < 0f) { System.Array.Reverse(corners); normal = -normal; }
            int start = vertices.Count;
            foreach (var corner in corners) { vertices.Add(corner); normals.Add(normal); }
            for (int i = 1; i + 1 < corners.Length; i++) triangles[material].AddRange(new[] { start, start + i, start + i + 1 });
        }
    }
}
