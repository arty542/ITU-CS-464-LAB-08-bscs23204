using UnityEngine;
using UnityEngine.UI;

namespace GrandPrix
{
    /// <summary>
    /// Rounded toy block: a face with an outline, standing on a darker base.
    /// The base is what makes a button look pushable, even in greyscale.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class ToyPanel : MaskableGraphic
    {
        [SerializeField] float radius = 24;
        [SerializeField] float line = 4;
        [SerializeField] float baseDepth;
        [SerializeField] Color lineColor = Color.black;
        [SerializeField] Color depthColor = Color.black;
        [SerializeField, Range(0, 1)] float press;

        public float Radius { get => radius; set { radius = value; SetVerticesDirty(); } }
        public float LineWidth { get => line; set { line = value; SetVerticesDirty(); } }
        public float Depth { get => baseDepth; set { baseDepth = value; SetVerticesDirty(); } }
        public Color LineColor { get => lineColor; set { lineColor = value; SetVerticesDirty(); } }
        public Color DepthColor { get => depthColor; set { depthColor = value; SetVerticesDirty(); } }
        /// <summary>0 = raised, 1 = pushed flat onto its base.</summary>
        public float Press { get => press; set { press = value; SetVerticesDirty(); } }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float f = UIShapes.Feather(this);
            Rect r = rectTransform.rect;
            float lift = baseDepth * (1 - press);
            var face = new Rect(r.x, r.y + lift, r.width, r.height - baseDepth);
            if (lift > .01f)
            {
                var side = new Rect(r.x, r.y, r.width, r.height - baseDepth + lift);
                Block(vh, side, depthColor, f);
            }
            Block(vh, face, color, f);
        }

        void Block(VertexHelper vh, Rect r, Color fill, float f)
        {
            if (line <= 0) { UIShapes.RoundedRect(vh, r, radius, fill, f); return; }
            UIShapes.RoundedRect(vh, r, radius, lineColor, f);
            var inside = new Rect(r.x + line, r.y + line, r.width - line * 2, r.height - line * 2);
            UIShapes.RoundedRect(vh, inside, radius - line, fill, f);
        }
    }
}
