using System;
using UnityEngine;

namespace GrandPrix
{
    /// <summary>Colours one toy car on the track without changing the shared material files.</summary>
    public class CarPaint : MonoBehaviour
    {
        Material[] live;

        public void Init(Material[] paint)
        {
            live = new Material[paint.Length];
            for (int i = 0; i < paint.Length; i++) live[i] = new Material(paint[i]);
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                int index = Array.IndexOf(paint, r.sharedMaterial);
                if (index >= 0) r.sharedMaterial = live[index];
            }
        }

        public void Set(Color body, Color cover, Color trim, Color accent)
        {
            var colors = new[] { body, cover, trim, accent };
            for (int i = 0; i < colors.Length; i++) live[i].SetColor("_BaseColor", colors[i]);
        }

        public void Set(Team team) => Set(team.body, team.cover, team.trim, team.accent);
        public void SetTyre(int compound) => live[4].SetColor("_BaseColor", Palette.Tyre(compound));

        void OnDestroy() { if (live != null) foreach (var m in live) Destroy(m); }
    }
}
