using UnityEngine;
using UnityEngine.EventSystems;

namespace GrandPrix
{
    /// <summary>Reports true for as long as a finger is on the button or its key is held. Used for steering.</summary>
    [RequireComponent(typeof(ToyButton))]
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        bool finger, key;
        ToyButton button;

        public bool Held => finger || key;

        void Awake() => button = GetComponent<ToyButton>();

        /// <summary>The button on the screen goes down with the key, so both ways of steering look the same.</summary>
        public void HoldKey(bool held)
        {
            key = held;
            button.HoldKey(held);
        }

        public void OnPointerDown(PointerEventData e) => finger = true;
        public void OnPointerUp(PointerEventData e) => finger = false;
        public void OnPointerExit(PointerEventData e) => finger = false;
        void OnDisable() => finger = key = false;
    }
}
