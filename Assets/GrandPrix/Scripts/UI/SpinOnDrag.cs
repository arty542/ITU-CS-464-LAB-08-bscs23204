using UnityEngine;
using UnityEngine.EventSystems;

namespace GrandPrix
{
    /// <summary>Swipe the car to turn it round, like picking up a toy.</summary>
    public class SpinOnDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public CarStage stage;
        Canvas canvas;

        public void OnBeginDrag(PointerEventData e) => canvas = GetComponentInParent<Canvas>();
        public void OnDrag(PointerEventData e) => stage.Drag(e.delta.x / (canvas ? canvas.scaleFactor : 1));
        public void OnEndDrag(PointerEventData e) => stage.EndDrag();
    }
}
