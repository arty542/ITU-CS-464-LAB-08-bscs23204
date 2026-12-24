using UnityEngine;
using UnityEngine.EventSystems;

namespace GrandPrix
{
    /// <summary>Reports true for as long as a finger is on the button. Used for steering.</summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool Held { get; private set; }
        public void OnPointerDown(PointerEventData e) => Held = true;
        public void OnPointerUp(PointerEventData e) => Held = false;
        public void OnPointerExit(PointerEventData e) => Held = false;
        void OnDisable() => Held = false;
    }
}
