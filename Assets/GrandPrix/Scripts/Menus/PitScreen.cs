using System;
using UnityEngine;
using UnityEngine.UI;

namespace GrandPrix
{
    /// <summary>
    /// Pit stop: fit a different tyre, then stop the marker in the middle. A dry Grand Prix needs two
    /// different compounds, so the set you arrive on is locked. A better pit crew gives a wider target.
    /// </summary>
    public class PitScreen : GameScreen
    {
        public ToyButton[] tyres;
        public ToyButton primary;
        public Text subtitle, tyreText, hint, result, verdict;
        public RectTransform zone, marker;
        public RawImage carView;

        /// <summary>Raised when you stop the marker. True when the stop was great.</summary>
        public event Action<bool> Stopped;

        int arrivedOn, chosen, place;
        float phase, seconds;
        bool sweeping, stopped;

        static readonly string[] Notes = { "Soft: fastest, wears quickly", "Medium: a bit of both", "Hard: slowest, lasts longest" };

        protected override void Setup()
        {
            for (int i = 0; i < tyres.Length; i++)
            {
                int compound = i;
                tyres[i].Clicked += () => Pick(compound);
            }
            primary.Clicked += Primary;
        }

        public void Prepare(int currentTyre, int rank)
        {
            arrivedOn = currentTyre;
            place = rank;
            chosen = currentTyre == 2 ? 1 : 2;
        }

        public override void Enter()
        {
            Stage.Attach(carView);
            Stage.SetTeam(SeasonData.Teams[Mathf.Max(0, GameState.Team)], false);
            Stage.SetTyre(chosen);
            subtitle.text = "Running P" + place + "  ·  You need a different tyre";
            float half = (.07f + .09f * SeasonData.Teams[Mathf.Max(0, GameState.Team)].pitCrew) * .5f;
            zone.anchorMin = new Vector2(.5f - half, 0);
            zone.anchorMax = new Vector2(.5f + half, 1);
            phase = 0;
            stopped = false;
            sweeping = true;
            result.text = "0.0 s";
            verdict.text = "Perfect stop: 1.9 s";
            result.color = verdict.color = Palette.SandInk;
            hint.text = "Tap Stop when the marker is in the middle";
            primary.SetText("Stop");
            // The wheel guns are the sound of this tap.
            primary.cue = ToyButton.Cue.None;
            primary.SetLook(ToyButton.Look.Primary);
            RefreshTyres(false);
        }

        void Pick(int compound)
        {
            if (stopped || compound == chosen) return;
            chosen = compound;
            Stage.SetTyre(compound);
            RefreshTyres(true);
        }

        void RefreshTyres(bool animate)
        {
            for (int i = 0; i < tyres.Length; i++)
            {
                bool used = i == arrivedOn;
                tyres[i].SetLook(used ? ToyButton.Look.Disabled : i == chosen ? ToyButton.Look.Selected : ToyButton.Look.Secondary);
                tyres[i].icon.gameObject.SetActive(used);
                if (!animate || i != chosen) continue;
                var content = tyres[i].content;
                Tween.Run(content, .3f, EaseType.OutBack, t => content.localScale = Vector3.one * Mathf.LerpUnclamped(.8f, 1, t));
            }
            tyreText.text = Notes[chosen];
        }

        void Update()
        {
            if (!sweeping || Manager.Busy) return;
            // The marker moves at a steady speed (linear), because the player has to predict it.
            phase += Time.unscaledDeltaTime / 1.15f;
            Place(Mathf.PingPong(phase, 1));
        }

        void Place(float x)
        {
            marker.anchorMin = new Vector2(x, 0);
            marker.anchorMax = new Vector2(x, 1);
        }

        void Primary()
        {
            if (Manager.Busy) return;
            if (stopped)
            {
                Manager.Race.LeavePit(chosen, seconds);
                Manager.Go(Manager.drive, true);
                return;
            }
            sweeping = false;
            stopped = true;
            result.color = verdict.color = Palette.Ink;
            float miss = Mathf.Abs(marker.anchorMin.x - .5f), half = zone.anchorMax.x - .5f;
            bool perfect = miss <= half;
            seconds = perfect ? 1.9f + .5f * miss / half : 2.6f + 3.6f * (miss - half);
            verdict.text = perfect ? "Great stop" : seconds < 3.4f ? "A bit slow" : "Slow stop";
            hint.text = "New " + Palette.TyreNames[chosen].ToLowerInvariant() + " tyres are on";
            primary.SetText("Back to the race");
            primary.cue = ToyButton.Cue.Press;
            Stopped?.Invoke(perfect);
            Haptics.Buzz();
            // Count up to the stop time, like the board above a real pit box.
            Tween.Run(result, .45f, EaseType.OutCubic, t => result.text = (seconds * t).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " s");
            var rt = result.rectTransform;
            Tween.Run(rt, .35f, EaseType.OutBack, t => rt.localScale = Vector3.one * Mathf.LerpUnclamped(.7f, 1, t));
            for (int i = 0; i < tyres.Length; i++) if (i != chosen) tyres[i].SetLook(ToyButton.Look.Disabled);
        }

        /// <summary>You cannot leave a pit stop half done. Android back does the same as the main button once the stop is finished.</summary>
        public override void Back() { if (stopped) Primary(); }
    }
}
