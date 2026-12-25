using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace GrandPrix
{
    /// <summary>
    /// The 22-car grid. Rivals are named by team and car number. Their pace comes from the real 2026
    /// constructors' order plus a repeatable random part, so a finished round always gives the same standings.
    /// </summary>
    public static class Field
    {
        public class Entry
        {
            public int id;            // team * 2 + car, or You
            public int team;
            public string name;
            public Color color;
            public float time;        // seconds, or pace score in races
            public bool you;
            public int points;
        }

        public const int You = 22, Size = 22;
        public static readonly string[] Names = { "Mercedes", "Ferrari", "Red Bull", "McLaren", "Racing Bulls", "Alpine", "Haas", "Audi", "Williams", "Aston Martin", "Cadillac" };
        static readonly Color[] Colors =
        {
            Palette.Hex("9FABB3"), Palette.Hex("D81E1E"), Palette.Hex("1C2E6E"), Palette.Hex("FF7A00"), Palette.Hex("6C8CD5"), Palette.Hex("F0609E"),
            Palette.Hex("E6E6E6"), Palette.Hex("6E757B"), Palette.Hex("1868DB"), Palette.Hex("0E6B57"), Palette.Hex("1B1D21"),
        };
        static readonly int[] RacePoints = { 25, 18, 15, 12, 10, 8, 6, 4, 2, 1 };
        static readonly int[] SprintPoints = { 8, 7, 6, 5, 4, 3, 2, 1 };

        /// <summary>Position of a playable team in the 11-team grid.</summary>
        public static int GridTeam(int playable) => SeasonData.Teams[playable].finish2026 - 1;

        static float Rand(int a, int b, int c, int d)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (int v in new[] { a, b, c, d }) { h ^= (uint)v + 0x9E3779B9; h *= 16777619; h ^= h >> 13; }
                h *= 0x5bd1e995; h ^= h >> 15;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        /// <summary>A lap time to aim for on this circuit. Game values, not real lap records.</summary>
        public static float BaseLap(int round) => 72 + Rand(round, 5, 1, 9) * 24;

        /// <summary>How far off perfect pace a rival is, as a fraction.</summary>
        public static float RivalPace(int id, int round, int session, int part)
        {
            float team = id / 2 / 10f;
            return .0005f + team * .0105f + Rand(id, round, session, part) * .006f + (id % 2) * .0008f;
        }

        /// <summary>Turns the driven time into a fraction off perfect pace. Small driving errors cost tenths, not minutes.</summary>
        public static float PlayerPace(float driven, float par) => (driven / par - 1) * .12f;

        public static List<Entry> Rivals(int playerTeam)
        {
            var list = new List<Entry>();
            int replaced = GridTeam(playerTeam) * 2;
            for (int id = 0; id < Size; id++)
                if (id != replaced) list.Add(new Entry { id = id, team = id / 2, name = Names[id / 2] + " " + (id % 2 + 1), color = Colors[id / 2] });
            return list;
        }

        public static Entry Player(int playerTeam) => new Entry { id = You, team = GridTeam(playerTeam), name = "You", color = Colors[GridTeam(playerTeam)], you = true };

        /// <summary>Finishing order of a completed session: rivals by pace, with you in the place you earned.</summary>
        public static List<Entry> Order(int round, int session, int playerTeam, int position)
        {
            var list = Rivals(playerTeam);
            foreach (var e in list) e.time = RivalPace(e.id, round, session, 0);
            list.Sort((a, b) => a.time.CompareTo(b.time));
            list.Insert(Mathf.Clamp(position - 1, 0, list.Count), Player(playerTeam));
            return list;
        }

        public static int Points(SessionKind kind, int position)
        {
            var table = kind == SessionKind.Race ? RacePoints : kind == SessionKind.Sprint ? SprintPoints : null;
            return table != null && position >= 1 && position <= table.Length ? table[position - 1] : 0;
        }

        /// <summary>Championship table from every finished race and sprint. "skipLast" leaves out the newest result, to show movement.</summary>
        public static List<Entry> Standings(int skipRound = -1, int skipSession = -1)
        {
            var total = new int[Size + 1];
            for (int r = 0; r < SeasonData.Rounds.Count; r++)
            {
                int progress = GameState.Progress(r);
                var sessions = SeasonData.Rounds[r].Sessions;
                for (int s = 0; s < progress; s++)
                {
                    if (r == skipRound && s == skipSession || Points(sessions[s].kind, 1) == 0) continue;
                    var order = Order(r, s, GameState.TeamIn(r), GameState.Result(r, s));
                    for (int i = 0; i < order.Count; i++) total[order[i].id] += Points(sessions[s].kind, i + 1);
                }
            }
            int team = Mathf.Max(0, GameState.Team);
            var table = Rivals(team);
            table.Add(Player(team));
            foreach (var e in table) e.points = total[e.id];
            table.Sort((a, b) => b.points != a.points ? b.points.CompareTo(a.points) : a.you ? -1 : b.you ? 1 : a.id.CompareTo(b.id));
            return table;
        }

        public static int PlayerRank(List<Entry> table) => table.FindIndex(e => e.you) + 1;

        public static string Time(float seconds)
        {
            int min = (int)(seconds / 60);
            return min + ":" + (seconds - min * 60).ToString("00.000", CultureInfo.InvariantCulture);
        }
    }
}
