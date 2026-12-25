using UnityEngine;
using UnityEngine.UI;

namespace GrandPrix
{
    /// <summary>
    /// Pick a team at the start of the season, or switch between race weekends.
    /// Points stay with the driver, as they do in real Formula 1.
    /// </summary>
    public class GarageScreen : GameScreen
    {
        public ToyButton back, primary;
        public Text title, subtitle, teamName, finish, level, note;
        public ToyIcon lockIcon;
        public RawImage carView;
        public RectTransform[] bars;     // speed, grip, pit crew
        public Text[] barValues;
        public ToyButton[] cards;
        public GameObject[] ticks;

        int viewed;
        float[] shown = new float[3];
        TweenHandle barMotion;

        protected override void Setup()
        {
            back.Clicked += Back;
            primary.Clicked += Primary;
            for (int i = 0; i < cards.Length; i++)
            {
                int index = i;
                cards[i].Clicked += () => View(index, true);
            }
        }

        public override void Enter()
        {
            Stage.Attach(carView);
            Stage.SetTyre(GameState.Tyre);
            bool signed = GameState.HasTeam;
            title.text = signed ? "Garage" : "Pick your team";
            subtitle.text = signed ? "Your driver keeps every point if you switch" : "Your contract for the " + SeasonData.Year + " season";
            for (int i = 0; i < 3; i++) shown[i] = 0;
            View(signed ? GameState.Team : 1, false);

            // Cards rise one after another, left to right, so the row reads as a set of choices.
            for (int i = 0; i < cards.Length; i++)
            {
                var rt = (RectTransform)cards[i].transform;
                float y = CardY(i);
                Tween.Run(cards[i], .38f, EaseType.OutBack, t => rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, Mathf.LerpUnclamped(y - 70, y, t)), null, .12f + i * .045f);
            }
        }

        const float Rest = 212, Lift = 12;
        float CardY(int i) => i == viewed ? Rest + Lift : Rest;

        void View(int index, bool animate)
        {
            int before = viewed;
            viewed = index;
            var team = SeasonData.Teams[index];
            Stage.SetTeam(team, animate && before != index);

            teamName.text = team.name;
            finish.text = SeasonData.Ordinal(team.finish2026) + " in the real " + SeasonData.Year + " season";
            level.text = team.Underdog ? "Underdog: harder to win" : "Front runner: built to win";

            for (int i = 0; i < cards.Length; i++)
            {
                bool on = i == index;
                cards[i].SetLook(on ? ToyButton.Look.Selected : ToyButton.Look.Secondary);
                ticks[i].SetActive(on);
                if (!animate || i != index && i != before) continue;
                var rt = (RectTransform)cards[i].transform;
                float from = rt.anchoredPosition.y, to = CardY(i);
                Tween.Run(cards[i], .25f, EaseType.OutBack, t => rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, Mathf.LerpUnclamped(from, to, t)));
            }

            // Bars grow or shrink from the last team's values, which makes the difference easy to see.
            var start = (float[])shown.Clone();
            var goal = new[] { team.speed, team.grip, team.pitCrew };
            barMotion?.Kill();
            barMotion = Tween.Run(this, .5f, EaseType.OutCubic, t =>
            {
                for (int i = 0; i < 3; i++)
                {
                    shown[i] = Mathf.Lerp(start[i], goal[i], t);
                    bars[i].anchorMax = new Vector2(shown[i], 1);
                    barValues[i].text = Mathf.RoundToInt(shown[i] * 100).ToString();
                }
            });
            RefreshPrimary();
        }

        void RefreshPrimary()
        {
            var team = SeasonData.Teams[viewed];
            int open = GameState.OpenWeekend();
            bool same = GameState.Team == viewed, locked = GameState.HasTeam && !same && open >= 0;
            primary.SetText(!GameState.HasTeam ? "Sign for " + team.name : same ? "Keep " + team.name : locked ? "Locked" : "Switch to " + team.name);
            primary.SetLook(locked ? ToyButton.Look.Disabled : ToyButton.Look.Primary);
            lockIcon.gameObject.SetActive(locked);
            note.text = locked ? "Finish the " + SeasonData.Rounds[open].name + " weekend before you switch team."
                : !GameState.HasTeam ? "You can switch between race weekends."
                : same ? "This is your team." : "";
        }

        void Primary()
        {
            if (Manager.Busy) return;
            bool first = !GameState.HasTeam;
            if (GameState.Team != viewed)
            {
                GameState.Team = viewed;
                Manager.Toast("Signed for " + SeasonData.Teams[viewed].name);
            }
            if (first) Manager.Go(Manager.paddock, true);
            else Back();
        }

        public override void Back()
        {
            Manager.Go(CameFrom ? CameFrom : Manager.title, false);
        }
    }
}
