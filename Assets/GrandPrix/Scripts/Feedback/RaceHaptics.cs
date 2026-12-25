using UnityEngine;

namespace GrandPrix
{
    /// <summary>The phone buzzes when a wheel leaves the track.</summary>
    public class RaceHaptics : MonoBehaviour
    {
        public RaceSession race;

        void OnEnable() => race.WentOffTrack += Haptics.Buzz;
        void OnDisable() => race.WentOffTrack -= Haptics.Buzz;
    }
}
