using UnityEngine;

namespace GrandPrix
{
    /// <summary>Palette C, "Kerb stripe". Every UI colour comes from here, by role.</summary>
    public static class Palette
    {
        public static readonly Color Cream = Hex("FBE9CB");      // page background
        public static readonly Color White = Hex("FFFFFF");      // panels
        public static readonly Color Ink = Hex("2A1E1A");        // text and outlines
        public static readonly Color Crimson = Hex("BF1B36");    // the one main action per screen
        public static readonly Color CrimsonDark = Hex("7A0D20");
        public static readonly Color Teal = Hex("064A49");       // current / selected
        public static readonly Color TealDark = Hex("032B2B");
        public static readonly Color Tan = Hex("D9B98A");        // sides of white toy parts
        public static readonly Color Sand = Hex("E8D5B4");       // disabled and empty tracks
        public static readonly Color SandInk = Hex("5A4B3E");    // text on Sand

        // Tyre colours follow the real F1 convention and are never used for anything else.
        public static readonly Color Soft = Hex("FF3B30");
        public static readonly Color Medium = Hex("FFD60A");
        public static readonly Color Hard = Hex("FFFFFF");
        public static readonly Color Rubber = Hex("17191D");

        public static Color Tyre(int compound) => compound == 0 ? Soft : compound == 1 ? Medium : Hard;
        public static readonly string[] TyreNames = { "Soft", "Medium", "Hard" };

        public static Color Hex(string s)
        {
            ColorUtility.TryParseHtmlString("#" + s, out var c);
            return c;
        }
    }
}
