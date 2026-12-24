using UnityEngine;
using UnityEngine.UI;

namespace GrandPrix
{
    /// <summary>Icons drawn as geometry. They back up colour with shape.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class ToyIcon : MaskableGraphic
    {
        public enum Shape { ArrowLeft, ArrowRight, Check, Lock, Tyre, Dot, TwoTone, Calendar, Gear, Pause, Flag }

        [SerializeField] Shape shape;
        [SerializeField] float thickness = 10;
        [SerializeField] Color second = Color.white;

        public Shape Icon { get => shape; set { shape = value; SetVerticesDirty(); } }
        /// <summary>Tyre: compound ring. TwoTone: lower half. Lock: keyhole.</summary>
        public Color Second { get => second; set { second = value; SetVerticesDirty(); } }
        public float Thickness { get => thickness; set { thickness = value; SetVerticesDirty(); } }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float f = UIShapes.Feather(this);
            Rect r = rectTransform.rect;
            Vector2 P(float x, float y) => new Vector2(r.x + r.width * x, r.y + r.height * y);
            float size = Mathf.Min(r.width, r.height);
            switch (shape)
            {
                case Shape.ArrowLeft:
                    UIShapes.Line(vh, P(.66f, .84f), P(.32f, .5f), thickness, color, f);
                    UIShapes.Line(vh, P(.32f, .5f), P(.66f, .16f), thickness, color, f);
                    break;
                case Shape.ArrowRight:
                    UIShapes.Line(vh, P(.34f, .84f), P(.68f, .5f), thickness, color, f);
                    UIShapes.Line(vh, P(.68f, .5f), P(.34f, .16f), thickness, color, f);
                    break;
                case Shape.Check:
                    UIShapes.Line(vh, P(.16f, .5f), P(.4f, .24f), thickness, color, f);
                    UIShapes.Line(vh, P(.4f, .24f), P(.84f, .76f), thickness, color, f);
                    break;
                case Shape.Lock:
                {
                    Vector2 c = P(.5f, .56f);
                    float ring = size * .22f;
                    Vector2 last = c + new Vector2(ring, 0);
                    UIShapes.Line(vh, c + new Vector2(ring, -size * .1f), last, thickness, color, f);
                    for (int i = 1; i <= 12; i++)
                    {
                        float a = i * Mathf.PI / 12;
                        Vector2 next = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * ring;
                        UIShapes.Line(vh, last, next, thickness, color, f);
                        last = next;
                    }
                    UIShapes.Line(vh, last, last - new Vector2(0, size * .1f), thickness, color, f);
                    var body = new Rect(r.center.x - size * .34f, r.center.y - size * .44f, size * .68f, size * .48f);
                    UIShapes.RoundedRect(vh, body, size * .1f, color, f);
                    UIShapes.Disc(vh, body.center, size * .08f, second, f, 20);
                    break;
                }
                case Shape.Tyre:
                    UIShapes.Disc(vh, r.center, size * .5f, color, f, 56);
                    UIShapes.Disc(vh, r.center, size * .42f, second, f, 56);
                    UIShapes.Disc(vh, r.center, size * .31f, color, f, 56);
                    break;
                case Shape.Calendar:
                {
                    var page = new Rect(r.center.x - size * .42f, r.center.y - size * .44f, size * .84f, size * .8f);
                    UIShapes.RoundedRect(vh, page, size * .12f, color, f);
                    UIShapes.RoundedRect(vh, new Rect(page.x + size * .08f, page.y + size * .08f, page.width - size * .16f, page.height * .62f), size * .05f, second, f);
                    UIShapes.Line(vh, P(.3f, .8f), P(.3f, .94f), size * .09f, color, f);
                    UIShapes.Line(vh, P(.7f, .8f), P(.7f, .94f), size * .09f, color, f);
                    for (int i = 0; i < 6; i++) UIShapes.Disc(vh, new Vector2(page.x + page.width * (.27f + .23f * (i % 3)), page.y + page.height * (.26f + .26f * (i / 3))), size * .055f, color, f, 14);
                    break;
                }
                case Shape.Gear:
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4;
                        var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        UIShapes.Line(vh, r.center + dir * size * .3f, r.center + dir * size * .42f, size * .15f, color, f);
                    }
                    UIShapes.Disc(vh, r.center, size * .34f, color, f, 40);
                    UIShapes.Disc(vh, r.center, size * .14f, second, f, 24);
                    break;
                case Shape.Pause:
                    UIShapes.Line(vh, P(.34f, .22f), P(.34f, .78f), thickness, color, f);
                    UIShapes.Line(vh, P(.66f, .22f), P(.66f, .78f), thickness, color, f);
                    break;
                case Shape.Flag:
                {
                    UIShapes.Line(vh, P(.2f, .06f), P(.2f, .94f), size * .08f, color, f);
                    float cell = size * .17f;
                    for (int x = 0; x < 4; x++)
                        for (int y = 0; y < 3; y++)
                            UIShapes.Quad(vh, new Rect(r.x + r.width * .24f + x * cell, r.y + r.height * .92f - (y + 1) * cell, cell, cell), (x + y) % 2 == 0 ? color : second);
                    break;
                }
                case Shape.Dot:
                    UIShapes.Disc(vh, r.center, size * .5f, color, f, 40);
                    break;
                case Shape.TwoTone:
                {
                    // Team chip: a toy car roof seen from above, body colour with a trim band.
                    UIShapes.RoundedRect(vh, r, size * .28f, Palette.Ink, f);
                    var inside = new Rect(r.x + 4, r.y + 4, r.width - 8, r.height - 8);
                    UIShapes.RoundedRect(vh, inside, size * .28f - 4, color, f);
                    var band = new Rect(inside.x, inside.center.y - inside.height * .16f, inside.width, inside.height * .32f);
                    UIShapes.Quad(vh, band, second);
                    break;
                }
            }
        }
    }
}
