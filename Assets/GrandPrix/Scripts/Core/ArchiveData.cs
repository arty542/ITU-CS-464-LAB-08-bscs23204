using System;
using System.Collections.Generic;

namespace GrandPrix
{
    /// <summary>Seasons you can look at but not play: 2025 results and the published 2027 calendar.</summary>
    public static class ArchiveData
    {
        public class Item
        {
            public string name, detail, winner;
            public DateTime race;
            public bool sprint, unconfirmed;
        }

        // Real race winners. Source: Wikipedia, 2025 Formula One World Championship.
        public static readonly List<Item> Season2025 = new List<Item>
        {
            W("Australia", 3, 16, "Norris"), W("China", 3, 23, "Piastri", true), W("Japan", 4, 6, "Verstappen"), W("Bahrain", 4, 13, "Piastri"),
            W("Saudi Arabia", 4, 20, "Piastri"), W("Miami", 5, 4, "Piastri", true), W("Imola", 5, 18, "Verstappen"), W("Monaco", 5, 25, "Norris"),
            W("Spain", 6, 1, "Piastri"), W("Canada", 6, 15, "Russell"), W("Austria", 6, 29, "Norris"), W("Great Britain", 7, 6, "Norris"),
            W("Belgium", 7, 27, "Piastri", true), W("Hungary", 8, 3, "Norris"), W("Netherlands", 8, 31, "Piastri"), W("Italy", 9, 7, "Verstappen"),
            W("Azerbaijan", 9, 21, "Verstappen"), W("Singapore", 10, 5, "Russell"), W("United States", 10, 19, "Verstappen", true), W("Mexico City", 10, 26, "Norris"),
            W("São Paulo", 11, 9, "Norris", true), W("Las Vegas", 11, 22, "Verstappen"), W("Qatar", 11, 30, "Verstappen", true), W("Abu Dhabi", 12, 7, "Verstappen"),
        };

        // Published calendar. Source: PlanetF1, September 2026. Unconfirmed rounds are marked there with an asterisk.
        public static readonly List<Item> Season2027 = new List<Item>
        {
            C("Bahrain", 3, 14, true, true), C("Saudi Arabia", 3, 21, false, true), C("Australia", 4, 4, true), C("Japan", 4, 11, true),
            C("China", 4, 18), C("Miami", 5, 2), C("Canada", 5, 23, true), C("Monaco", 6, 6, true),
            C("Portugal", 6, 20), C("Great Britain", 7, 4, true), C("Austria", 7, 11), C("Belgium", 7, 25),
            C("Hungary", 8, 1), C("Italy", 9, 5, true), C("Spain", 9, 12), C("Azerbaijan", 9, 26),
            C("Türkiye", 10, 3), C("Singapore", 10, 10), C("United States", 10, 24), C("Mexico City", 10, 31),
            C("São Paulo", 11, 7, true), C("Las Vegas", 11, 20), C("Qatar", 12, 5, true, true), C("Abu Dhabi", 12, 12, true, true),
        };

        static Item W(string name, int month, int day, string winner, bool sprint = false) => new Item { name = name, race = new DateTime(2025, month, day), winner = winner, detail = "Won by " + winner, sprint = sprint };
        static Item C(string name, int month, int day, bool sprint = false, bool unconfirmed = false) => new Item { name = name, race = new DateTime(2027, month, day), sprint = sprint, unconfirmed = unconfirmed, detail = unconfirmed ? "To be confirmed" : "Coming soon" };
    }
}
