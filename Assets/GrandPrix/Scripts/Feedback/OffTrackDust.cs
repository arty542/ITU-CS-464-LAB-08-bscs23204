using UnityEngine;

namespace GrandPrix
{
    /// <summary>Throws up sand behind the car for as long as it is off the track.</summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class OffTrackDust : MonoBehaviour
    {
        public RaceSession race;

        ParticleSystem dust;

        void OnEnable()
        {
            dust = GetComponent<ParticleSystem>();
            race.WentOffTrack += Begin;
            race.CameBackOnTrack += End;
            race.LinedUp += Clear;
            race.Finished += Finish;
        }

        void OnDisable()
        {
            race.WentOffTrack -= Begin;
            race.CameBackOnTrack -= End;
            race.LinedUp -= Clear;
            race.Finished -= Finish;
        }

        void Begin() => dust.Play();
        void End() => dust.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        void Clear() => dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        void Finish(RaceResult result) => End();

        void LateUpdate()
        {
            var car = race.world.Player;
            if (!car) return;
            // At the back wheels. The sand itself stays behind, because the particles live in world space.
            transform.SetPositionAndRotation(car.position - car.forward * 1.6f + Vector3.up * .15f, car.rotation);
        }
    }
}
