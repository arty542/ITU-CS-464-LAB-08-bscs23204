using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace GrandPrix
{
    public class Team
    {
        public string name;
        public int finish2026;              // real constructors' position, 2026
        public Color body, cover, trim, accent;
        public float speed, grip, pitCrew;  // game balance values, not real data
        public bool Underdog => finish2026 > 6;
    }

    public enum SessionKind { Practice, SprintQualifying, Sprint, Qualifying, Race }

    public struct Session
    {
        public SessionKind kind;
        public string name;       // row label
        public string action;     // main button label
        public int dayOffset;     // days after the weekend starts
    }

    public class Round
    {
        public string name, venue;
        public DateTime start;
        public bool sprint;
        public Session[] Sessions => sprint ? SeasonData.SprintWeekend : SeasonData.StandardWeekend;

        public string Dates
        {
            get
            {
                var end = start.AddDays(2);
                var c = CultureInfo.InvariantCulture;
                return start.Month == end.Month
                    ? start.Day + "–" + end.ToString("d MMM", c)
                    : start.ToString("d MMM", c) + " – " + end.ToString("d MMM", c);
            }
        }

        public string Day(int session) => start.AddDays(Sessions[session].dayOffset).ToString("ddd", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// The 2026 championship as it was actually run: 23 rounds, 6 sprint weekends.
    /// Sources are listed in the README credits.
    /// </summary>
    public static class SeasonData
    {
        public const int Year = 2026;

        // Flat colours inspired by each team. No logos, sponsors or real livery artwork.
        public static readonly Team[] Teams =
        {
            T("Mercedes",     1,  "9FABB3", "9FABB3", "1B1D21", "00A19B", .95f, .92f, .86f),
            T("Ferrari",      2,  "D81E1E", "D81E1E", "1B1D21", "FFFFFF", .91f, .88f, .80f),
            T("Red Bull",     3,  "1C2E6E", "1C2E6E", "D81E3A", "FFC72C", .89f, .84f, .95f),
            T("McLaren",      4,  "FF7A00", "FF7A00", "24272C", "24272C", .85f, .93f, .89f),
            T("Aston Martin", 10, "0E6B57", "0E6B57", "083F34", "C8E84C", .52f, .58f, .66f),
            T("Cadillac",     11, "F1F1EE", "1B1D21", "1B1D21", "B9BEC4", .46f, .48f, .60f),
        };

        static Team T(string name, int finish, string body, string cover, string trim, string accent, float speed, float grip, float pit) => new Team
        {
            name = name, finish2026 = finish, body = Palette.Hex(body), cover = Palette.Hex(cover), trim = Palette.Hex(trim),
            accent = Palette.Hex(accent), speed = speed, grip = grip, pitCrew = pit
        };

        public static readonly Session[] StandardWeekend =
        {
            S(SessionKind.Practice, "Practice 1", "Start practice 1", 0), S(SessionKind.Practice, "Practice 2", "Start practice 2", 0), S(SessionKind.Practice, "Practice 3", "Start practice 3", 1),
            S(SessionKind.Qualifying, "Qualifying", "Go to qualifying", 1), S(SessionKind.Race, "Grand Prix", "Start the race", 2),
        };

        public static readonly Session[] SprintWeekend =
        {
            S(SessionKind.Practice, "Practice", "Start practice", 0), S(SessionKind.SprintQualifying, "Sprint qualifying", "Go to sprint quali", 0), S(SessionKind.Sprint, "Sprint race", "Start the sprint", 1),
            S(SessionKind.Qualifying, "Qualifying", "Go to qualifying", 1), S(SessionKind.Race, "Grand Prix", "Start the race", 2),
        };

        static Session S(SessionKind kind, string name, string action, int day) => new Session { kind = kind, name = name, action = action, dayOffset = day };

        public static readonly List<Round> Rounds = new List<Round>
        {
            R("Australia", "Albert Park", 3, 6),
            R("China", "Shanghai", 3, 13, true),
            R("Japan", "Suzuka", 3, 27),
            R("Miami", "Miami International Autodrome", 5, 1, true),
            R("Canada", "Montréal", 5, 22, true),
            R("Monaco", "Monte Carlo", 6, 5),
            R("Barcelona", "Barcelona-Catalunya", 6, 12),
            R("Austria", "Red Bull Ring", 6, 26),
            R("Great Britain", "Silverstone", 7, 3, true),
            R("Belgium", "Spa-Francorchamps", 7, 17),
            R("Hungary", "Hungaroring", 7, 24),
            R("Netherlands", "Zandvoort", 8, 21, true),
            R("Italy", "Monza", 9, 4),
            R("Spain", "Madrid", 9, 11),
            R("Azerbaijan", "Baku", 9, 24),
            R("Bahrain GP", "Sepang, Malaysia", 10, 2),
            R("Singapore", "Marina Bay", 10, 9, true),
            R("United States", "Austin", 10, 23),
            R("Mexico City", "Hermanos Rodríguez", 10, 30),
            R("São Paulo", "Interlagos", 11, 6),
            R("Las Vegas", "Las Vegas Strip", 11, 19),
            R("Qatar", "Lusail", 11, 27),
            R("Abu Dhabi", "Yas Marina", 12, 4),
        };

        static Round R(string name, string venue, int month, int day, bool sprint = false) =>
            new Round { name = name, venue = venue, start = new DateTime(Year, month, day), sprint = sprint };

        public static string Ordinal(int n)
        {
            int teens = n % 100;
            if (teens >= 11 && teens <= 13) return n + "th";
            switch (n % 10) { case 1: return n + "st"; case 2: return n + "nd"; case 3: return n + "rd"; default: return n + "th"; }
        }
    }
}
