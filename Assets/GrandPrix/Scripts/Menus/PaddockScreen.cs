using UnityEngine;
using UnityEngine.UI;

namespace GrandPrix
{
    /// <summary>Main menu. The biggest button is always the next thing to do in the season.</summary>
    public class PaddockScreen : GameScreen
    {
        public ToyButton back, nextRace, season, garage, settings;
        public Text subtitle, nextLabel, nextName, nextDetail;
        public ToyIcon garageChip;
        public RawImage carView;
        public TimingRow[] standings;

        protected override void Setup()
        {
            back.Clicked += Back;
            nextRace.Clicked += () => { GameState.Round = NextRound(); Manager.Go(Manager.weekend, true); };
            season.Clicked += () => Manager.Go(Manager.season, true);
            garage.Clicked += () => Manager.Go(Manager.garage, true);
            settings.Clicked += () => Manager.Go(Manager.settings, true);
        }

        /// <summary>The half-finished weekend if there is one, otherwise the first round not raced yet.</summary>
        public static int NextRound()
        {
            int open = GameState.OpenWeekend();
            if (open >= 0) return open;
            for (int i = 0; i < SeasonData.Rounds.Count; i++) if (GameState.Progress(i) == 0) return i;
            return SeasonData.Rounds.Count - 1;
        }

        public override void Enter()
        {
            var team = SeasonData.Teams[Mathf.Max(0, GameState.Team)];
            Stage.Attach(carView);
            Stage.SetTyre(GameState.Tyre);
            Stage.SetTeam(team, false);
            garageChip.color = team.body;
            garageChip.Second = team.trim;

            int next = NextRound();
            var round = SeasonData.Rounds[next];
            bool open = GameState.WeekendInProgress(next);
            nextLabel.text = open ? "Continue round " + (next + 1) : "Next: round " + (next + 1);
            nextName.text = round.name;
            nextDetail.text = open ? "Up next: " + round.Sessions[GameState.Progress(next)].name : round.Dates + (round.sprint ? "  ·  Sprint weekend" : "");

            var table = Field.Standings();
            int rank = Field.PlayerRank(table), points = table[rank - 1].points;
            subtitle.text = team.name + "  ·  " + (points == 0 ? "No points yet" : SeasonData.Ordinal(rank) + " with " + points + (points == 1 ? " point" : " points"));
            for (int i = 0; i < standings.Length; i++)
            {
                // Top three, then you if you are further down.
                int place = i < standings.Length - 1 || rank <= standings.Length ? i : rank - 1;
                var e = table[place];
                standings[i].Set(e, place + 1, e.points.ToString(), e.you ? TimingRow.Style.You : TimingRow.Style.Normal);
            }
            // The next-race card arrives last and overshoots a little, so it is what you notice.
            var card = (RectTransform)nextRace.transform;
            float x = -56;
            Tween.Run(card, .45f, EaseType.OutBack, t => card.anchoredPosition = new Vector2(Mathf.LerpUnclamped(x + 140, x, t), card.anchoredPosition.y), null, .12f);
        }

        public override void Back() => Manager.Go(Manager.title, false);
    }
}
