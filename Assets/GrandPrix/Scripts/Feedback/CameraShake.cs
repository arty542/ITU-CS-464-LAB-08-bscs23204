using UnityEngine;

namespace GrandPrix
{
    /// <summary>
    /// Shakes the camera when a wheel leaves the track. It sits on its own object between the camera rig and
    /// the camera, so the shake never fights with the code that follows the car.
    /// </summary>
    public class CameraShake : MonoBehaviour
    {
        public RaceSession race;
        public float offTrack = .75f;
        public float recovery = 1.6f;
        [Tooltip("Largest move in metres and largest tilt in degrees.")]
        public float move = .6f, tilt = 3;

        const float Speed = 24;

        float trauma;

        void OnEnable()
        {
            race.WentOffTrack += Bump;
            race.LinedUp += Settle;
        }

        void OnDisable()
        {
            race.WentOffTrack -= Bump;
            race.LinedUp -= Settle;
            Settle();
        }

        void Bump() { if (!GameState.ReducedMotion) trauma = Mathf.Clamp01(trauma + offTrack); }

        void Settle()
        {
            trauma = 0;
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        void Update()
        {
            if (trauma <= 0) return;
            trauma = Mathf.MoveTowards(trauma, 0, recovery * Time.deltaTime);
            // Squared, so a small bump is hardly visible and a big one is clear. Smooth noise instead of random jumps.
            float power = trauma * trauma, t = Time.time * Speed;
            transform.localPosition = new Vector3(Noise(0, t), Noise(1, t)) * (move * power);
            transform.localRotation = Quaternion.Euler(0, 0, Noise(2, t) * tilt * power);
        }

        static float Noise(int row, float t) => Mathf.PerlinNoise(row * 31.7f + .5f, t) * 2 - 1;
    }
}
