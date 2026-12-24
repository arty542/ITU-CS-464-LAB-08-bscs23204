using UnityEngine;
using UnityEngine.UI;

namespace GrandPrix
{
    /// <summary>Small map of the circuit with your position on it.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class TrackMap : MaskableGraphic
    {
        [SerializeField] float thickness = 10;
        Track track;
        float progress = -1;

        public void Show(Track value) { track = value; progress = -1; SetVerticesDirty(); }
        public void SetProgress(float distance)
        {
            float p = Mathf.Repeat(distance, Track.Length);
            if (Mathf.Abs(p - progress) < 2) return;
            progress = p;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (track == null) return;
            float f = UIShapes.Feather(this);
            var bounds = new Bounds(track.Points[0], Vector3.zero);
            foreach (var p in track.Points) bounds.Encapsulate(p);
            Rect r = rectTransform.rect;
            float scale = Mathf.Min((r.width - thickness * 2) / bounds.size.x, (r.height - thickness * 2) / bounds.size.z);
            Vector2 Map(Vector3 p) => r.center + new Vector2(p.x - bounds.center.x, p.z - bounds.center.z) * scale;
            const int step = 8;
            for (int i = 0; i < Track.Count; i += step) UIShapes.Line(vh, Map(track.Points[i]), Map(track.Points[(i + step) % Track.Count]), thickness, color, f);
            // Start line: a white dot with a dark ring, so the loop still looks closed.
            UIShapes.Disc(vh, Map(track.Points[0]), thickness * 1.15f, color, f, 20);
            UIShapes.Disc(vh, Map(track.Points[0]), thickness * .6f, Palette.White, f, 20);
            if (progress < 0) return;
            Vector2 at = Map(track.Position(progress, 0));
            UIShapes.Disc(vh, at, thickness * 1.5f, Palette.Ink, f, 24);
            UIShapes.Disc(vh, at, thickness * 1.1f, Palette.Medium, f, 24);
        }
    }
}
