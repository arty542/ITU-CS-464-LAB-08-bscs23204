using UnityEngine;

namespace GrandPrix
{
    /// <summary>Keeps buttons and text away from notches and rounded corners. Backgrounds stay full-bleed.</summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeArea : MonoBehaviour
    {
        Rect lastArea;
        Vector2Int lastScreen;

        void OnEnable() => Apply();
        void Update() => Apply();

        void Apply()
        {
            var size = new Vector2Int(Screen.width, Screen.height);
            if (Screen.safeArea == lastArea && size == lastScreen || size.x <= 0 || size.y <= 0) return;
            lastArea = Screen.safeArea;
            lastScreen = size;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(lastArea.xMin / size.x, lastArea.yMin / size.y);
            rt.anchorMax = new Vector2(lastArea.xMax / size.x, lastArea.yMax / size.y);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
