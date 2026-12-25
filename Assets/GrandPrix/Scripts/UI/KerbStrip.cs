using UnityEngine;
using UnityEngine.UI;

namespace GrandPrix
{
    /// <summary>Red and white race kerb along the bottom of every screen: the visual thread of the game.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class KerbStrip : MaskableGraphic
    {
        [SerializeField] float block = 96;
        [SerializeField] float line = 4;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            UIShapes.Quad(vh, r, Palette.White);
            // Count from the centre so the pattern stays symmetrical on every phone width.
            int half = Mathf.CeilToInt(r.width * .5f / block) + 1;
            for (int i = -half; i <= half; i++)
            {
                if ((i & 1) != 0) continue;
                float a = Mathf.Max(r.xMin, r.center.x + (i - .5f) * block), b = Mathf.Min(r.xMax, r.center.x + (i + .5f) * block);
                if (b > a) UIShapes.Quad(vh, new Rect(a, r.y, b - a, r.height), color);
            }
            UIShapes.Quad(vh, new Rect(r.x, r.yMax - line, r.width, line), Palette.Ink);
        }
    }
}
