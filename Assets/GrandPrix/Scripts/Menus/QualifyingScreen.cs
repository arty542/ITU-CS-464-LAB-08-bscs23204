using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GrandPrix
{
    /// <summary>
    /// The real 2026 knockout: Q1 drops the slowest 6 of 22, Q2 drops 6 more, and the last 10 fight for pole in Q3.
    /// </summary>
    public class QualifyingScreen : GameScreen
    {
        public ToyButton back, primary, skip;
        public Text title, subtitle, note;
        public ToyPanel[] parts;
        public Text[] partLabels;
        public RectTransform board, cutLine;
        public TimingRow rowPrefab;

        static readonly int[] Survivors = { 16, 10, 0 };
        /// <summary>Eleven rows fill the board, whatever the screen height.</summary>
        float RowHeight => board.rect.height / 11;

        /// <summary>Raised when your lap time is on the board. True when you are through.</summary>
        public event Action<bool> LapJudged;

        readonly Dictionary<int, TimingRow> rows = new Dictionary<int, TimingRow>();
        List<Field.Entry> running, knockedOut;
        int round, index, part;
        bool lapDone, finished, pendingReveal;
        float pace;

        protected override void Setup()
        {
            back.Clicked += Back;
            primary.Clicked += Primary;
            skip.Clicked += Skip;
        }

        /// <summary>Call before opening the session from the weekend screen.</summary>
        public void Prepare(int roundIndex, int sessionIndex)
        {
            round = roundIndex;
            index = sessionIndex;
            part = 0;
            lapDone = finished = pendingReveal = false;
            int team = Mathf.Max(0, GameState.Team);
            running = Field.Rivals(team);
            running.Add(Field.Player(team));
            knockedOut = new List<Field.Entry>();
            foreach (var r in rows.Values) Destroy(r.gameObject);
            rows.Clear();
            StartPart();
        }

        string PartName(int p) => (SeasonData.Rounds[round].Sessions[index].kind == SessionKind.SprintQualifying ? "SQ" : "Q") + (p + 1);

        void StartPart()
        {
            lapDone = false;
            foreach (var e in running) e.time = e.you ? 99 : Field.RivalPace(e.id, round, index, part + 1);
            running.Sort((a, b) => a.time.CompareTo(b.time));
        }

        /// <summary>Called by the drive when your lap is finished.</summary>
        public void LapDone(float value)
        {
            pace = value;
            pendingReveal = true;
        }

        public override void Enter()
        {
            title.text = SeasonData.Rounds[round].Sessions[index].name;
            Refresh(false);
            if (!pendingReveal) return;
            pendingReveal = false;
            // Show the old order first, then let your row climb to its new place.
            Tween.Run(this, .55f, EaseType.Linear, t => { }, Reveal);
        }

        void Reveal()
        {
            lapDone = true;
            foreach (var e in running) if (e.you) e.time = pace;
            running.Sort((a, b) => a.time.CompareTo(b.time));
            Refresh(true);
            bool safe = running.FindIndex(e => e.you) < Survivors[part] || part == 2;
            LapJudged?.Invoke(safe);
            if (part == 2 || !safe) Finish();
        }

        int Rank => running.FindIndex(e => e.you) + 1;

        void Finish()
        {
            finished = true;
            GameState.FinishSession(round, Rank);
            Refresh(true);
        }

        void Primary()
        {
            if (Manager.Busy) return;
            if (finished) { Manager.Go(Manager.weekend, false); return; }
            if (lapDone)
            {
                int keep = Survivors[part];
                knockedOut.InsertRange(0, running.GetRange(keep, running.Count - keep));
                running.RemoveRange(keep, running.Count - keep);
                part++;
                StartPart();
                Refresh(true);
                return;
            }
            Manager.StartRace(round, index);
        }

        /// <summary>For players who only want the menus: a typical lap for your car.</summary>
        void Skip()
        {
            if (Manager.Busy || lapDone || finished) return;
            var team = SeasonData.Teams[Mathf.Max(0, GameState.Team)];
            pace = .001f + (team.finish2026 - 1) * .00095f + UnityEngine.Random.value * .005f;
            Reveal();
        }

        void Refresh(bool animate)
        {
            int cut = Survivors[part];
            string venue = SeasonData.Rounds[round].name;
            subtitle.text = venue + "  ·  " + (part == 2 ? "Fastest lap takes pole" : "Slowest 6 are knocked out");
            for (int i = 0; i < parts.Length; i++)
            {
                bool now = i == part;
                parts[i].color = now ? Palette.Teal : i < part ? Palette.Sand : Palette.White;
                partLabels[i].text = PartName(i);
                partLabels[i].color = now ? Palette.White : i < part ? Palette.SandInk : Palette.Ink;
            }

            float baseLap = Field.BaseLap(round) * (1 - part * .002f);
            int slot = 0;
            foreach (var e in running)
            {
                bool danger = part < 2 && slot >= cut && lapDone;
                string value = e.you && !lapDone ? "No time" : slot == 0 || !lapDone && slot == 0 ? Field.Time(baseLap * (1 + e.time)) : "+" + ((e.time - running[0].time) * baseLap).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
                Row(e, slot, value, e.you ? TimingRow.Style.You : danger ? TimingRow.Style.Out : TimingRow.Style.Normal, animate);
                slot++;
            }
            foreach (var e in knockedOut) { Row(e, slot, "Out", e.you ? TimingRow.Style.You : TimingRow.Style.Out, animate); slot++; }

            cutLine.gameObject.SetActive(part < 2);
            if (part < 2)
            {
                Vector2 at = Slot(cut) + new Vector2(0, 3);
                if (animate) { Vector2 from = cutLine.anchoredPosition; Tween.Run(cutLine, .4f, EaseType.InOutCubic, t => cutLine.anchoredPosition = Vector2.Lerp(from, at, t)); }
                else cutLine.anchoredPosition = at;
            }

            bool safe = Rank > 0 && Rank <= cut;
            skip.gameObject.SetActive(!lapDone && !finished);
            primary.SetText(finished ? "Back to weekend" : lapDone ? "Go to " + PartName(part + 1) : "Drive your lap");
            note.text = finished ? (Rank == 1 ? "Pole position!" : part == 2 ? "You start P" + Rank : "Knocked out in " + PartName(part) + ". You start P" + Rank)
                : lapDone ? (safe ? "You are through in P" + Rank : "") : "You need P" + (part == 2 ? 1 : cut) + (part == 2 ? " for pole" : " or better");
        }

        Vector2 Slot(int i)
        {
            float width = board.rect.width;
            return new Vector2(i < 11 ? 0 : width * .5f + 8, -(i % 11) * RowHeight);
        }

        void Row(Field.Entry e, int slot, string value, TimingRow.Style style, bool animate)
        {
            if (!rows.TryGetValue(e.id, out var row))
            {
                row = Instantiate(rowPrefab, board);
                row.name = e.name;
                var r = (RectTransform)row.transform;
                r.anchorMin = new Vector2(0, 1);
                r.anchorMax = new Vector2(.5f, 1);
                r.pivot = new Vector2(0, 1);
                r.sizeDelta = new Vector2(-8, RowHeight - 5);
                rows.Add(e.id, row);
                animate = false;
            }
            row.Set(e, slot + 1, value, style);
            var rt = (RectTransform)row.transform;
            Vector2 to = Slot(slot);
            if (e.you) rt.SetAsLastSibling();
            cutLine.SetAsLastSibling();
            if (!animate) { rt.anchoredPosition = to; return; }
            Vector2 from = rt.anchoredPosition;
            if ((from - to).sqrMagnitude < 1) return;
            // Your row takes a little longer than the others, so the eye can follow it.
            Tween.Run(rt, e.you ? .7f : .45f, EaseType.InOutCubic, t => rt.anchoredPosition = Vector2.Lerp(from, to, t));
        }

        /// <summary>Lays the rows out again when the screen is resized, for example on a foldable phone.</summary>
        void OnRectTransformDimensionsChange()
        {
            if (running != null && isActiveAndEnabled) Refresh(false);
        }

        public override void Back() => Manager.Go(Manager.weekend, false);
    }
}
