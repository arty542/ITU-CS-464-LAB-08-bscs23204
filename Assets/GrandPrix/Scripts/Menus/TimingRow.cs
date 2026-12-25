using UnityEngine;
using UnityEngine.UI;

namespace GrandPrix
{
    /// <summary>One line of a timing board: position, team colour, name and time or points.</summary>
    public class TimingRow : MonoBehaviour
    {
        public enum Style { Normal, You, Out }

        public ToyPanel panel;
        public Text position, label, value;
        public ToyIcon chip;

        public void Set(Field.Entry entry, int place, string text, Style style)
        {
            position.text = place > 0 ? place.ToString() : "";
            label.text = entry.name;
            value.text = text;
            chip.color = entry.color;
            panel.color = style == Style.You ? Palette.Teal : style == Style.Out ? Palette.Sand : Palette.White;
            panel.LineWidth = style == Style.You ? 4 : 0;
            position.color = label.color = value.color = style == Style.You ? Palette.White : style == Style.Out ? Palette.SandInk : Palette.Ink;
        }
    }
}
