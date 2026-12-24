using UnityEngine;
using UnityEngine.UI;

namespace GrandPrix
{
    /// <summary>Mesh helpers for UI shapes. Every edge gets a thin transparent rim, so curves look smooth without textures.</summary>
    public static class UIShapes
    {
        const int CornerSteps = 10;

        public static void RoundedRect(VertexHelper vh, Rect r, float radius, Color color, float feather)
        {
            if (r.width <= 0 || r.height <= 0) return;
            radius = Mathf.Clamp(radius, 0, Mathf.Min(r.width, r.height) * .5f);
            float inner = Mathf.Max(0, radius - feather * .5f), outer = radius + feather * .5f;
            var clear = new Color(color.r, color.g, color.b, 0);
            int center = vh.currentVertCount;
            vh.AddVert(r.center, color, Vector2.zero);
            for (int corner = 0; corner < 4; corner++)
            {
                var c = new Vector2(corner == 0 || corner == 3 ? r.xMax - radius : r.xMin + radius, corner < 2 ? r.yMax - radius : r.yMin + radius);
                for (int s = 0; s <= CornerSteps; s++)
                {
                    float a = (corner + (float)s / CornerSteps) * Mathf.PI * .5f;
                    var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    // With no radius the feather still has to move away from the edge.
                    vh.AddVert(c + dir * (radius > 0 ? inner : 0), color, Vector2.zero);
                    vh.AddVert(c + dir * outer, clear, Vector2.zero);
                }
            }
            Ring(vh, center, 4 * (CornerSteps + 1));
        }

        public static void Disc(VertexHelper vh, Vector2 c, float radius, Color color, float feather, int steps = 40)
        {
            var clear = new Color(color.r, color.g, color.b, 0);
            int center = vh.currentVertCount;
            vh.AddVert(c, color, Vector2.zero);
            for (int i = 0; i < steps; i++)
            {
                float a = i * Mathf.PI * 2 / steps;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                vh.AddVert(c + dir * Mathf.Max(0, radius - feather * .5f), color, Vector2.zero);
                vh.AddVert(c + dir * (radius + feather * .5f), clear, Vector2.zero);
            }
            Ring(vh, center, steps);
        }

        static void Ring(VertexHelper vh, int center, int count)
        {
            for (int i = 0; i < count; i++)
            {
                int a = center + 1 + i * 2, b = center + 1 + (i + 1) % count * 2;
                vh.AddTriangle(center, a, b);
                vh.AddTriangle(a, a + 1, b + 1);
                vh.AddTriangle(a, b + 1, b);
            }
        }

        /// <summary>A line with round ends.</summary>
        public static void Line(VertexHelper vh, Vector2 a, Vector2 b, float width, Color color, float feather)
        {
            var clear = new Color(color.r, color.g, color.b, 0);
            Vector2 d = (b - a).normalized, n = new Vector2(-d.y, d.x);
            float i = width * .5f - feather * .5f, o = width * .5f + feather * .5f;
            int v = vh.currentVertCount;
            foreach (var p in new[] { a, b })
            {
                vh.AddVert(p + n * o, clear, Vector2.zero);
                vh.AddVert(p + n * i, color, Vector2.zero);
                vh.AddVert(p - n * i, color, Vector2.zero);
                vh.AddVert(p - n * o, clear, Vector2.zero);
            }
            for (int s = 0; s < 3; s++)
            {
                vh.AddTriangle(v + s, v + s + 1, v + s + 5);
                vh.AddTriangle(v + s, v + s + 5, v + s + 4);
            }
            Disc(vh, a, width * .5f, color, feather, 20);
            Disc(vh, b, width * .5f, color, feather, 20);
        }

        public static void Quad(VertexHelper vh, Rect r, Color color)
        {
            int v = vh.currentVertCount;
            vh.AddVert(new Vector2(r.xMin, r.yMin), color, Vector2.zero);
            vh.AddVert(new Vector2(r.xMin, r.yMax), color, Vector2.zero);
            vh.AddVert(new Vector2(r.xMax, r.yMax), color, Vector2.zero);
            vh.AddVert(new Vector2(r.xMax, r.yMin), color, Vector2.zero);
            vh.AddTriangle(v, v + 1, v + 2);
            vh.AddTriangle(v, v + 2, v + 3);
        }

        /// <summary>One screen pixel, in canvas units.</summary>
        public static float Feather(Graphic g)
        {
            var canvas = g.canvas;
            return canvas && canvas.scaleFactor > 0 ? 1.2f / canvas.scaleFactor : 1.2f;
        }
    }
}
