using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GrandPrix
{
    /// <summary>Podium, your points and what they did to the championship.</summary>
    public class ResultsScreen : GameScreen
    {
        public ToyButton primary, season;
        public Text title, subtitle, points, championship;
        public RectTransform[] steps;      // 1st, 2nd, 3rd
        public Text[] stepNames;
        public ToyIcon[] stepChips;
        public TimingRow[] table;

        static readonly float[] Heights = { 400, 300, 216 };
        const float Low = 136;   // just tall enough for the number

        int round, index, position, grid;
        float raceTime;

        protected override void Setup()
        {
            primary.Clicked += () => Manager.Go(Manager.weekend, false);
            season.Clicked += () => Manager.Go(Manager.season, false);
        }

        public void Prepare(int roundIndex, int sessionIndex, int finish, int start, float time)
        {
            round = roundIndex;
            index = sessionIndex;
            position = finish;
            grid = start;
            raceTime = time;
        }

        public override void Enter()
        {
            var data = SeasonData.Rounds[round];
            var kind = data.Sessions[index].kind;
            int team = GameState.TeamIn(round), won = Field.Points(kind, position);
            title.text = position == 1 ? "You win!" : position <= 3 ? "On the podium!" : won > 0 ? "In the points" : "Finished P" + position;
            int gained = grid - position;
            subtitle.text = data.name + "  ·  " + data.Sessions[index].name + "  ·  P" + grid + " to P" + position + (gained > 0 ? "  (up " + gained + ")" : gained < 0 ? "  (down " + -gained + ")" : "");

            var order = Field.Order(round, index, team, position);
            for (int i = 0; i < 3; i++)
            {
                stepNames[i].text = order[i].name;
                stepNames[i].color = Palette.Ink;
                stepChips[i].color = order[i].color;
                var step = steps[i];
                float height = Heights[i];
                step.sizeDelta = new Vector2(step.sizeDelta.x, Low);
                // Third, second, then first, the order a podium is announced. The bounce gives the blocks weight.
                Tween.Run(step, .55f, EaseType.OutBounce, t => step.sizeDelta = new Vector2(step.sizeDelta.x, Mathf.Lerp(Low, height, t)), null, .25f + (2 - i) * .3f);
            }

            Tween.Run(points, .8f, EaseType.OutCubic, t => points.text = "+" + Mathf.RoundToInt(won * t), null, .5f);

            var after = Field.Standings();
            var earlier = Field.Standings(round, index);
            int now = Field.PlayerRank(after), before = Field.PlayerRank(earlier);
            // Before anyone has scored there is no old place to compare with.
            if (earlier[0].points == 0) before = now;
            championship.text = "Championship: " + SeasonData.Ordinal(now) + (now < before ? ", up from " + SeasonData.Ordinal(before) : now > before ? ", down from " + SeasonData.Ordinal(before) : "");
            int first = Mathf.Clamp(now - 3, 0, after.Count - table.Length);
            for (int i = 0; i < table.Length; i++)
            {
                var e = after[first + i];
                table[i].Set(e, first + i + 1, e.points.ToString(), e.you ? TimingRow.Style.You : TimingRow.Style.Normal);
                var rt = (RectTransform)table[i].transform;
                float y = rt.anchoredPosition.y;
                Tween.Run(rt, .3f, EaseType.OutCubic, t => rt.anchoredPosition = new Vector2(60 * (1 - t), y), null, .35f + i * .05f);
            }
        }

        public override void Back() => Manager.Go(Manager.weekend, false);
    }
}
