using System.Collections.Generic;
using UnityEngine;

namespace GrandPrix.EditorTools
{
    /// <summary>Generates the smooth, rounded meshes the toy car is made of.</summary>
    public static class ToyMeshes
    {
        /// <summary>One cross-section of a lofted body: position along Z, centre height, half width, half height.</summary>
        public struct Section
        {
            public float z, y, w, h, x;
            public Section(float z, float y, float w, float h, float x = 0) { this.z = z; this.y = y; this.w = w; this.h = h; this.x = x; }
        }

        /// <summary>Skins a smooth body through the sections. "square" above 2 makes the profile boxier.</summary>
        public static Mesh Loft(string name, float square, params Section[] sections)
        {
            const int ring = 40, steps = 8;
            var list = new List<Section>();
            for (int i = 0; i < sections.Length - 1; i++)
            {
                Section p0 = sections[Mathf.Max(0, i - 1)], p1 = sections[i], p2 = sections[i + 1], p3 = sections[Mathf.Min(sections.Length - 1, i + 2)];
                for (int s = 0; s < steps; s++) list.Add(Blend(p0, p1, p2, p3, (float)s / steps));
            }
            list.Add(sections[sections.Length - 1]);

            var v = new List<Vector3>();
            var t = new List<int>();
            foreach (var s in list)
                for (int i = 0; i < ring; i++)
                {
                    float a = i * Mathf.PI * 2 / ring, c = Mathf.Cos(a), n = Mathf.Sin(a), e = 2 / square;
                    v.Add(new Vector3(s.x + s.w * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e), s.y + s.h * Mathf.Sign(n) * Mathf.Pow(Mathf.Abs(n), e), s.z));
                }
            for (int k = 0; k < list.Count - 1; k++)
                for (int i = 0; i < ring; i++)
                {
                    int a = k * ring + i, b = k * ring + (i + 1) % ring, c = a + ring, d = b + ring;
                    t.AddRange(new[] { a, b, d, a, d, c });
                }
            foreach (int end in new[] { 0, list.Count - 1 })
            {
                int center = v.Count;
                v.Add(new Vector3(list[end].x, list[end].y, list[end].z));
                for (int i = 0; i < ring; i++)
                {
                    int a = end * ring + i, b = end * ring + (i + 1) % ring;
                    t.AddRange(end == 0 ? new[] { center, b, a } : new[] { center, a, b });
                }
            }
            return Finish(name, v, t);
        }

        static Section Blend(Section a, Section b, Section c, Section d, float t)
        {
            float C(float p0, float p1, float p2, float p3)
            {
                float m1 = (p2 - p0) * .5f, m2 = (p3 - p1) * .5f, t2 = t * t, t3 = t2 * t;
                return (2 * t3 - 3 * t2 + 1) * p1 + (t3 - 2 * t2 + t) * m1 + (-2 * t3 + 3 * t2) * p2 + (t3 - t2) * m2;
            }
            return new Section(Mathf.Lerp(b.z, c.z, t), C(a.y, b.y, c.y, d.y), Mathf.Max(.002f, C(a.w, b.w, c.w, d.w)), Mathf.Max(.002f, C(a.h, b.h, c.h, d.h)), C(a.x, b.x, c.x, d.x));
        }

        /// <summary>A box with rounded edges.</summary>
        public static Mesh RoundedBox(string name, Vector3 size, float radius)
        {
            const int n = 12;
            radius = Mathf.Min(radius, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * .499f);
            Vector3 half = size * .5f, core = half - Vector3.one * radius;
            var v = new List<Vector3>();
            var normals = new List<Vector3>();
            var t = new List<int>();
            for (int face = 0; face < 6; face++)
            {
                int axis = face / 2;
                float sign = face % 2 == 0 ? 1 : -1;
                int start = v.Count;
                for (int i = 0; i <= n; i++)
                    for (int j = 0; j <= n; j++)
                    {
                        // Bunch the grid lines into the rounded border.
                        float a = Grid(i, n, half[(axis + 1) % 3], core[(axis + 1) % 3]), b = Grid(j, n, half[(axis + 2) % 3], core[(axis + 2) % 3]);
                        var p = Vector3.zero;
                        p[axis] = half[axis] * sign;
                        p[(axis + 1) % 3] = a;
                        p[(axis + 2) % 3] = b;
                        var inner = new Vector3(Mathf.Clamp(p.x, -core.x, core.x), Mathf.Clamp(p.y, -core.y, core.y), Mathf.Clamp(p.z, -core.z, core.z));
                        var dir = (p - inner).normalized;
                        v.Add(inner + dir * radius);
                        normals.Add(dir);
                    }
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < n; j++)
                    {
                        int a = start + i * (n + 1) + j, b = a + 1, c = a + n + 1, d = c + 1;
                        t.AddRange(sign > 0 ? new[] { a, c, d, a, d, b } : new[] { a, d, c, a, b, d });
                    }
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v);
            mesh.SetNormals(normals);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static float Grid(int i, int n, float half, float core)
        {
            const int edge = 5;
            if (i <= edge) return Mathf.Lerp(-half, -core, (float)i / edge);
            if (i >= n - edge) return Mathf.Lerp(core, half, (float)(i - n + edge) / edge);
            return Mathf.Lerp(-core, core, (float)(i - edge) / (n - 2 * edge));
        }

        /// <summary>Spins a profile (radius, offset along the axis) around Y. Used for tyres, hubs and the stand.</summary>
        public static Mesh Lathe(string name, params Vector2[] profile)
        {
            const int seg = 64;
            var v = new List<Vector3>();
            var t = new List<int>();
            foreach (var p in profile)
                for (int i = 0; i < seg; i++)
                {
                    float a = i * Mathf.PI * 2 / seg;
                    v.Add(new Vector3(Mathf.Cos(a) * p.x, p.y, Mathf.Sin(a) * p.x));
                }
            for (int k = 0; k < profile.Length - 1; k++)
                for (int i = 0; i < seg; i++)
                {
                    int a = k * seg + i, b = k * seg + (i + 1) % seg, c = a + seg, d = b + seg;
                    t.AddRange(new[] { a, d, b, a, c, d });
                }
            return Finish(name, v, t);
        }

        /// <summary>Lathe profile for a disc with rounded shoulders, from bottom centre to top centre.</summary>
        public static Vector2[] RoundedDisc(float radius, float height, float round)
        {
            var p = new List<Vector2> { new Vector2(.001f, -height / 2), new Vector2((radius - round) * .98f, -height / 2) };
            for (int i = 0; i <= 6; i++) { float a = -Mathf.PI / 2 + i * Mathf.PI / 12; p.Add(new Vector2(radius - round + Mathf.Cos(a) * round, -height / 2 + round + Mathf.Sin(a) * round)); }
            for (int i = 0; i <= 6; i++) { float a = i * Mathf.PI / 12; p.Add(new Vector2(radius - round + Mathf.Cos(a) * round, height / 2 - round + Mathf.Sin(a) * round)); }
            p.Add(new Vector2((radius - round) * .98f, height / 2));
            p.Add(new Vector2(.001f, height / 2));
            return p.ToArray();
        }

        public static Mesh Torus(string name, float radius, float tube, float flatten = 1)
        {
            const int seg = 64, ring = 16;
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < ring; j++)
                {
                    float a = i * Mathf.PI * 2 / seg, b = j * Mathf.PI * 2 / ring, r = radius + Mathf.Cos(b) * tube;
                    v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(b) * tube * flatten, Mathf.Sin(a) * r));
                }
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < ring; j++)
                {
                    int a = i * ring + j, b = i * ring + (j + 1) % ring, c = (i + 1) % seg * ring + j, d = (i + 1) % seg * ring + (j + 1) % ring;
                    t.AddRange(new[] { a, b, d, a, d, c });
                }
            return Finish(name, v, t);
        }

        /// <summary>A round tube through the points, smoothed.</summary>
        public static Mesh Tube(string name, float radius, params Vector3[] points)
        {
            const int ring = 14, steps = 8;
            var path = new List<Vector3>();
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector3 p0 = points[Mathf.Max(0, i - 1)], p1 = points[i], p2 = points[i + 1], p3 = points[Mathf.Min(points.Length - 1, i + 2)];
                for (int s = 0; s < steps; s++)
                {
                    float t1 = (float)s / steps, t2 = t1 * t1, t3 = t2 * t1;
                    path.Add(.5f * (2 * p1 + (p2 - p0) * t1 + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (3 * p1 - p0 - 3 * p2 + p3) * t3));
                }
            }
            path.Add(points[points.Length - 1]);
            var v = new List<Vector3>();
            var t = new List<int>();
            Vector3 up = Vector3.up;
            for (int k = 0; k < path.Count; k++)
            {
                Vector3 f = (path[Mathf.Min(path.Count - 1, k + 1)] - path[Mathf.Max(0, k - 1)]).normalized;
                if (Mathf.Abs(Vector3.Dot(f, up)) > .98f) up = Vector3.forward;
                Vector3 side = Vector3.Cross(up, f).normalized;
                up = Vector3.Cross(f, side).normalized;
                for (int i = 0; i < ring; i++)
                {
                    float a = i * Mathf.PI * 2 / ring;
                    v.Add(path[k] + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * radius);
                }
            }
            for (int k = 0; k < path.Count - 1; k++)
                for (int i = 0; i < ring; i++)
                {
                    int a = k * ring + i, b = k * ring + (i + 1) % ring, c = a + ring, d = b + ring;
                    t.AddRange(new[] { a, b, d, a, d, c });
                }
            return Finish(name, v, t);
        }

        static Mesh Finish(string name, List<Vector3> v, List<int> t)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            // Guard against an inside-out surface: the normals of a closed body must point away from its centre.
            Vector3 c = Vector3.zero;
            foreach (var p in v) c += p / v.Count;
            float outward = 0;
            var n = mesh.normals;
            for (int i = 0; i < v.Count; i++) outward += Vector3.Dot(n[i], v[i] - c);
            if (outward < 0)
            {
                t.Reverse();
                mesh.SetTriangles(t, 0);
                mesh.RecalculateNormals();
            }
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
