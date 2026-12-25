using UnityEngine;
using UnityEngine.UI;

namespace GrandPrix
{
    /// <summary>Freezes the race. Resume is the biggest button because it is what you usually want.</summary>
    public class PauseScreen : GameScreen
    {
        public ToyButton resume, restart, settings, leave;
        public Text info;
        public RectTransform card;
        public Image dim;

        public override bool ShowsTrack => true;

        protected override void Setup()
        {
            resume.Clicked += Back;
            restart.Clicked += () => { if (Manager.Busy) return; Manager.Race.Restart(); Manager.Go(Manager.drive, false); };
            settings.Clicked += () => Manager.Go(Manager.settings, true);
            leave.Clicked += () => Manager.Go(Manager.weekend, false);
        }

        public override void Enter()
        {
            var race = Manager.Race;
            info.text = race.Title + (race.Laps > 1 ? "  ·  Lap " + race.CurrentLap + " of " + race.Laps : "");
            SetDrop(1, 0);
        }

        /// <summary>0 = above the screen, 1 = in place.</summary>
        public void SetDrop(float t, float height)
        {
            card.anchoredPosition = new Vector2(0, height * (1 - t));
            dim.color = new Color(Palette.Ink.r, Palette.Ink.g, Palette.Ink.b, .62f * Mathf.Clamp01(t));
        }

        public override void Back() => Manager.Go(Manager.drive, false);
    }
}
