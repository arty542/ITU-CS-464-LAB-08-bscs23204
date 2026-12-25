using UnityEngine;

namespace GrandPrix
{
    /// <summary>A short buzz on phones, unless the player switched it off in Settings.</summary>
    public static class Haptics
    {
        public static void Buzz()
        {
#if UNITY_ANDROID || UNITY_IOS
            if (GameState.Vibration) Handheld.Vibrate();
#endif
        }
    }
}
