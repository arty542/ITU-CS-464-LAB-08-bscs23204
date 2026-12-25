using UnityEngine;
using UnityEngine.UI;

namespace GrandPrix
{
    /// <summary>A short tint over the race: red when you leave the track, green when you gain a place.</summary>
    [RequireComponent(typeof(Image))]
    public class ScreenFlash : MonoBehaviour
    {
        [Range(0, 1)] public float strength = .3f;
        public float fade = 1.1f;

        Image image;
        RaceSession race;

        void OnEnable()
        {
            image = GetComponent<Image>();
            Show(Palette.Crimson, 0);
            race = RaceSession.Instance;
            if (!race) return;
            race.WentOffTrack += OffTrack;
            race.PlaceChanged += Place;
        }

        void OnDisable()
        {
            if (!race) return;
            race.WentOffTrack -= OffTrack;
            race.PlaceChanged -= Place;
        }

        void OffTrack() => Show(Palette.Crimson, strength);
        void Place(int from, int to) { if (to < from) Show(Palette.Teal, strength * .7f); }

        void Show(Color color, float alpha)
        {
            color.a = GameState.ReducedMotion ? 0 : alpha;
            image.color = color;
        }

        void Update()
        {
            var color = image.color;
            if (color.a <= 0) return;
            color.a = Mathf.MoveTowards(color.a, 0, fade * Time.deltaTime);
            image.color = color;
        }
    }
}
