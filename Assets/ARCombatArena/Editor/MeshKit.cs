using System.Collections.Generic;
using UnityEngine;

namespace ARCombatArena.EditorTools
{
    /// <summary>Collects hard-surface shapes into one mesh with a submesh per material, so a robot part is one renderer.</summary>
    internal sealed class MeshKit
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>(); // In metres, so every surface has the same texture density.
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
                    float wide = Mathf.Max(a.x, b.x), across = a.y + a.x, next = b.y + b.x;
                    uvs.AddRange(new[] { new Vector2(a0 * wide, across), new Vector2(a0 * wide, next), new Vector2(a1 * wide, next), new Vector2(a1 * wide, across) });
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

        /// <summary>One cross-section of a curved shape: its height, half width, half depth, shift, and how square it is (2 is round).</summary>
        public readonly struct Ring
        {
            public readonly float Y, Wide, Deep, X, Z, Square;
            public Ring(float y, float wide, float deep, float x = 0, float z = 0, float square = 2.4f) { Y = y; Wide = wide; Deep = deep; X = x; Z = z; Square = square; }

            // Smooth curve through b and c.
            public static Ring Between(Ring a, Ring b, Ring c, Ring d, float t)
            {
                float K(float p0, float p1, float p2, float p3) =>
                    0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (3f * p1 - p0 - 3f * p2 + p3) * t * t * t);
                return new Ring(Mathf.Lerp(b.Y, c.Y, t), Mathf.Max(0.001f, K(a.Wide, b.Wide, c.Wide, d.Wide)), Mathf.Max(0.001f, K(a.Deep, b.Deep, c.Deep, d.Deep)),
                    K(a.X, b.X, c.X, d.X), K(a.Z, b.Z, c.Z, d.Z), K(a.Square, b.Square, c.Square, d.Square));
            }

            public Vector3 Point(float degrees)
            {
                float c = Mathf.Cos(degrees * Mathf.Deg2Rad), s = Mathf.Sin(degrees * Mathf.Deg2Rad), p = 2f / Square;
                return new Vector3(X + Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), p) * Wide, Y, Z + Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), p) * Deep);
            }
        }

        private static List<Ring> Smooth(Ring[] rings, int steps)
        {
            var result = new List<Ring>();
            for (int i = 0; i + 1 < rings.Length; i++)
                for (int k = 0; k < steps; k++)
                    result.Add(Ring.Between(rings[Mathf.Max(i - 1, 0)], rings[i], rings[i + 1], rings[Mathf.Min(i + 2, rings.Length - 1)], k / (float)steps));
            result.Add(rings[rings.Length - 1]);
            return result;
        }

        /// <summary>A closed, smoothly curved body through cross-sections from bottom to top.</summary>
        public MeshKit Loft(int material, Vector3 centre, Vector3 euler, params Ring[] rings) => Curved(material, material, centre, euler, rings, 0, 360, 0);

        /// <summary>
        /// An armour plate with real thickness, covering part of the way around. 0 degrees is +X, 90 is +Z.
        /// Its rim uses a second material, so the edge can catch the light like bare metal.
        /// </summary>
        public MeshKit Plate(int material, int rim, Vector3 centre, Vector3 euler, float from, float to, float thickness, params Ring[] rings) =>
            Curved(material, rim, centre, euler, rings, from, to, thickness);

        private MeshKit Curved(int material, int rim, Vector3 centre, Vector3 euler, Ring[] shape, float from, float to, float thickness)
        {
            var rotation = Quaternion.Euler(euler);
            bool closed = thickness <= 0f;
            var rings = Smooth(shape, 4);
            int rows = rings.Count, columns = Mathf.Max(6, Mathf.CeilToInt((to - from) / 11f)) + 1;
            var points = new Vector3[rows, columns];
            var facing = new Vector3[rows, columns];
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < columns; c++) points[r, c] = rings[r].Point(Mathf.Lerp(from, to, c / (columns - 1f)));
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < columns; c++)
                {
                    int left = c > 0 ? c - 1 : closed ? columns - 2 : 0, right = c < columns - 1 ? c + 1 : closed ? 1 : columns - 1;
                    Vector3 around = points[r, right] - points[r, left], up = points[Mathf.Min(r + 1, rows - 1), c] - points[Mathf.Max(r - 1, 0), c];
                    facing[r, c] = Vector3.Cross(up, around).normalized;
                }

            void Sheet(int mat, Vector3[,] p, Vector3[,] n, bool inward)
            {
                int start = vertices.Count;
                for (int r = 0; r < rows; r++)
                {
                    float along = 0;
                    for (int c = 0; c < columns; c++)
                    {
                        if (c > 0) along += Vector3.Distance(p[r, c], p[r, c - 1]);
                        vertices.Add(centre + rotation * p[r, c]);
                        normals.Add(rotation * (inward ? -n[r, c] : n[r, c]));
                        uvs.Add(new Vector2(along, rings[r].Y));
                    }
                }
                for (int r = 0; r + 1 < rows; r++)
                    for (int c = 0; c + 1 < columns; c++)
                    {
                        int a = start + r * columns + c, b = a + columns;
                        triangles[mat].AddRange(inward ? new[] { a, a + 1, b, a + 1, b + 1, b } : new[] { a, b, a + 1, a + 1, b, b + 1 });
                    }
            }

            Sheet(material, points, facing, false);
            Vector3 World(Vector3 p) => centre + rotation * p;
            if (closed)
            {
                foreach (int r in new[] { 0, rows - 1 })
                {
                    var middle = new Vector3(rings[r].X, rings[r].Y, rings[r].Z);
                    Vector3 inside = World(new Vector3(0, rings[rows / 2].Y, 0));
                    for (int c = 0; c + 1 < columns; c++) Face(material, inside, World(middle), World(points[r, c]), World(points[r, c + 1]));
                }
                return this;
            }
            var inner = new Vector3[rows, columns];
            for (int r = 0; r < rows; r++) for (int c = 0; c < columns; c++) inner[r, c] = points[r, c] - facing[r, c] * thickness;
            Sheet(rim, inner, facing, true);
            void Edge(int r0, int c0, int r1, int c1)
            {
                // Away from the middle of the plate.
                Vector3 inside = World(points[rows / 2, columns / 2]);
                Face(rim, inside, World(points[r0, c0]), World(points[r1, c1]), World(inner[r1, c1]), World(inner[r0, c0]));
            }
            for (int c = 0; c + 1 < columns; c++) { Edge(0, c, 0, c + 1); Edge(rows - 1, c, rows - 1, c + 1); }
            for (int r = 0; r + 1 < rows; r++) { Edge(r, 0, r + 1, 0); Edge(r, columns - 1, r + 1, columns - 1); }
            return this;
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.subMeshCount = triangles.Length;
            for (int i = 0; i < triangles.Length; i++) mesh.SetTriangles(triangles[i], i);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Flat-shaded and always wound to face away from the shape's centre.
        private void Face(int material, Vector3 centre, params Vector3[] corners)
        {
            // Vector3.normalized returns zero for short vectors, and a tiny face has a tiny cross product. A zero normal
            // makes the lighting divide by zero, and bloom spreads that one pixel into a white glare. So: enlarge first.
            Vector3 normal = Vector3.zero;
            for (int i = 1; i + 1 < corners.Length; i++)
                normal += Vector3.Cross((corners[i] - corners[0]) * 1000f, (corners[i + 1] - corners[0]) * 1000f);
            normal = normal.normalized;
            if (normal == Vector3.zero) return; // No area, nothing to see.
            if (Vector3.Dot(normal, corners[0] - centre) < 0f) { System.Array.Reverse(corners); normal = -normal; }
            int start = vertices.Count;
            Vector3 n = new Vector3(Mathf.Abs(normal.x), Mathf.Abs(normal.y), Mathf.Abs(normal.z));
            foreach (var corner in corners)
            {
                vertices.Add(corner);
                normals.Add(normal);
                uvs.Add(n.y >= n.x && n.y >= n.z ? new Vector2(corner.x, corner.z) : n.x >= n.z ? new Vector2(corner.z, corner.y) : new Vector2(corner.x, corner.y));
            }
            for (int i = 1; i + 1 < corners.Length; i++) triangles[material].AddRange(new[] { start, start + i, start + i + 1 });
        }
    }
}
