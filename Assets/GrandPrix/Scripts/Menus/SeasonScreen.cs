using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace GrandPrix
{
    /// <summary>Season calendar: 2025 to look back on, 2026 to play, 2027 coming soon.</summary>
    public class SeasonScreen : GameScreen
    {
        public ToyButton back;
        public ToyButton[] tabs;   // 2025, 2026, 2027
        public Text subtitle;
        public ScrollRect scroll;
        public RoundCard cardPrefab;

        readonly List<RoundCard> cards = new List<RoundCard>();
        int tab = 1;

        protected override void Setup()
        {
            back.Clicked += Back;
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                tabs[i].Clicked += () => { if (tab != index) Show(index, index > tab ? 1 : -1); };
            }
        }

        public override void Enter()
        {
            Show(1, 0);
            // Start with the current round in view.
            int row = PaddockScreen.NextRound() / 4, rows = (SeasonData.Rounds.Count + 3) / 4;
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = 1 - Mathf.Clamp01((float)row / Mathf.Max(1, rows - 3));
        }

        void Show(int index, int direction)
        {
            tab = index;
            for (int i = 0; i < tabs.Length; i++) tabs[i].SetLook(i == index ? ToyButton.Look.Selected : ToyButton.Look.Secondary);
            int count = index == 1 ? SeasonData.Rounds.Count : (index == 0 ? ArchiveData.Season2025 : ArchiveData.Season2027).Count;
            while (cards.Count < count) cards.Add(NewCard(cards.Count));
            for (int i = 0; i < cards.Count; i++)
            {
                cards[i].gameObject.SetActive(i < count);
                if (i >= count) continue;
                if (index == 1) Playable(cards[i], i);
                else Archive(cards[i], i, (index == 0 ? ArchiveData.Season2025 : ArchiveData.Season2027)[i], index == 2);
            }
            subtitle.text = index == 0 ? "Finished  ·  Champion: Lando Norris" : index == 1 ? "Your season  ·  23 rounds, 6 sprints" : "Coming soon  ·  24 rounds, 10 sprints";
            scroll.verticalNormalizedPosition = 1;
            if (direction == 0) return;
            // Later years come in from the right, earlier years from the left.
            var content = scroll.content;
            var group = content.GetComponent<CanvasGroup>();
            Tween.Run(content, .3f, EaseType.OutCubic, t =>
            {
                content.anchoredPosition = new Vector2(direction * 160 * (1 - t), content.anchoredPosition.y);
                group.alpha = t;
            });
        }

        RoundCard NewCard(int index)
        {
            var card = Instantiate(cardPrefab, scroll.content);
            card.name = "Round " + (index + 1);
            card.button.Clicked += () => Pick(index);
            return card;
        }

        void Playable(RoundCard card, int i)
        {
            var round = SeasonData.Rounds[i];
            int progress = GameState.Progress(i);
            bool done = progress >= round.Sessions.Length, next = i == PaddockScreen.NextRound() && !done;
            card.number.text = "Round " + (i + 1);
            card.title.text = round.name;
            card.detail.text = done ? "Finished P" + GameState.Result(i, round.Sessions.Length - 1) : next ? (progress > 0 ? "In progress" : "Up next") : round.Dates;
            card.sprint.SetActive(round.sprint);
            card.tick.gameObject.SetActive(done);
            Paint(card, next ? ToyButton.Look.Selected : ToyButton.Look.Secondary);
            card.tick.color = Palette.Teal;
        }

        void Archive(RoundCard card, int i, ArchiveData.Item item, bool future)
        {
            card.number.text = "Round " + (i + 1);
            card.title.text = item.name;
            card.detail.text = future ? item.race.ToString("d MMM", CultureInfo.InvariantCulture) + (item.unconfirmed ? "  ·  To be confirmed" : "") : item.detail;
            card.sprint.SetActive(item.sprint);
            card.tick.gameObject.SetActive(false);
            Paint(card, future ? ToyButton.Look.Disabled : ToyButton.Look.Secondary);
        }

        static void Paint(RoundCard card, ToyButton.Look look) => card.button.SetLook(look);

        void Pick(int index)
        {
            if (tab == 0)
            {
                var item = ArchiveData.Season2025[index];
                Manager.Toast("2025 " + item.name + ": " + item.winner + " won on " + item.race.ToString("d MMMM", CultureInfo.InvariantCulture));
                return;
            }
            GameState.Round = index;
            Manager.Go(Manager.weekend, true);
        }

        public override void Back() => Manager.Go(Manager.paddock, false);
    }
}
