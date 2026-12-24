using UnityEngine;
using UnityEngine.UI;

namespace GrandPrix
{
    /// <summary>One Grand Prix in the season calendar.</summary>
    public class RoundCard : MonoBehaviour
    {
        public ToyButton button;
        public Text number, title, detail;
        public GameObject sprint;
        public ToyIcon tick;
    }
}
