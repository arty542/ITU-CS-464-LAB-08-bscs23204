using System;
using UnityEngine;
using UnityEngine.UI;

namespace GrandPrix
{
    /// <summary>
    /// The 3D toy car on its stand. A separate camera films it into a texture,
    /// so each screen can place the car in its own responsive layout.
    /// </summary>
    public class CarStage : MonoBehaviour
    {
        public Camera stageCamera;
        public Transform turntable;
        public Transform car;
        [Tooltip("Body, Cover, Trim, Accent, Compound")]
        public Material[] paint;
        [Tooltip("Width and height, in metres, that must stay in view")]
        public Vector2 framing = new Vector2(4.75f, 3.3f);

        RawImage view;
        RenderTexture texture;
        Material[] live;
        TweenHandle drop, spin;
        Vector3 carRest;
        float angle, idle;
        bool dragging;

        const float FrontAngle = 0;

        void Awake()
        {
            carRest = car.localPosition;
            // Paint copies, so changing team never edits the material files.
            live = new Material[paint.Length];
            for (int i = 0; i < paint.Length; i++) live[i] = new Material(paint[i]);
            foreach (var r in turntable.GetComponentsInChildren<Renderer>(true))
            {
                int index = Array.IndexOf(paint, r.sharedMaterial);
                if (index >= 0) r.sharedMaterial = live[index];
            }
        }

        public void Attach(RawImage target)
        {
            view = target;
            Fit();
        }

        public void SetTeam(Team team, bool animate)
        {
            if (!animate) { Paint(team); return; }
            // The new car drops onto the stand like a toy being put down: OutBounce gives it weight.
            drop?.Kill();
            Paint(team);
            drop = Tween.Run(this, .6f, EaseType.OutBounce, t => car.localPosition = carRest + Vector3.up * (1.1f * (1 - t)));
            spin?.Kill();
            float from = angle - 50, to = angle;
            spin = Tween.Run(this, .7f, EaseType.OutCubic, t => angle = Mathf.Lerp(from, to, t));
        }

        void Paint(Team team)
        {
            var colors = new[] { team.body, team.cover, team.trim, team.accent };
            for (int i = 0; i < colors.Length; i++) live[i].SetColor("_BaseColor", colors[i]);
        }

        public void SetTyre(int compound) => live[4].SetColor("_BaseColor", Palette.Tyre(compound));

        public void Drag(float pixels) { dragging = true; spin?.Kill(); angle -= pixels * .35f; }

        public void EndDrag()
        {
            dragging = false;
            float from = Mathf.DeltaAngle(0, angle);
            spin = Tween.Run(this, .8f, EaseType.OutCubic, t => angle = Mathf.Lerp(from, FrontAngle, t), null, 1.2f);
        }

        void LateUpdate()
        {
            Fit();
            if (!dragging && !Tween.Reduced) idle = Mathf.Sin(Time.unscaledTime * .6f) * 5;
            turntable.localRotation = Quaternion.Euler(0, angle + idle, 0);
        }

        void Fit()
        {
            if (!view || !view.canvas) return;
            Rect r = view.rectTransform.rect;
            float scale = view.canvas.scaleFactor;
            int w = Mathf.Clamp(Mathf.RoundToInt(r.width * scale), 16, 4096), h = Mathf.Clamp(Mathf.RoundToInt(r.height * scale), 16, 4096);
            if (!texture || texture.width != w || texture.height != h)
            {
                Release();
                texture = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "Car view" };
                stageCamera.targetTexture = texture;
                float aspect = (float)w / h;
                stageCamera.aspect = aspect;
                // Fit both the width and the height of the stand, whatever the shape of the slot.
                float distance = Vector3.Distance(stageCamera.transform.position, turntable.position);
                float tall = Mathf.Max(framing.y, framing.x / aspect);
                stageCamera.fieldOfView = 2 * Mathf.Atan(tall * .5f / distance) * Mathf.Rad2Deg;
            }
            if (view.texture != texture) view.texture = texture;
        }

        void Release()
        {
            if (!texture) return;
            stageCamera.targetTexture = null;
            texture.Release();
            Destroy(texture);
            texture = null;
        }

        void OnDestroy()
        {
            Release();
            if (live != null) foreach (var m in live) Destroy(m);
        }
    }
}
