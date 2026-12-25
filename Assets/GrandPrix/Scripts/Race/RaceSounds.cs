using UnityEngine;

namespace GrandPrix
{
    /// <summary>Plays a sound for each thing the race announces, and the engine, which follows your speed.</summary>
    public class RaceSounds : MonoBehaviour
    {
        public RaceSession race;
        [Tooltip("The only looping race sound. It is routed to the SFX group.")]
        public AudioSource engine;
        public AudioClip countdown, go, newLap, placeGained, placeLost, offTrack;

        const float IdlePitch = .62f, TopPitch = 1.5f, TopSpeed = 56, EngineVolume = .3f, PlacePause = .8f;

        float nextPlaceSound;

        void OnEnable()
        {
            race.CountdownTicked += Countdown;
            race.Started += Go;
            race.LapStarted += Lap;
            race.PlaceChanged += Place;
            race.WentOffTrack += OffTrack;
            engine.volume = 0;
            engine.pitch = IdlePitch;
            engine.Play();
        }

        void OnDisable()
        {
            race.CountdownTicked -= Countdown;
            race.Started -= Go;
            race.LapStarted -= Lap;
            race.PlaceChanged -= Place;
            race.WentOffTrack -= OffTrack;
        }

        static void Play(AudioClip clip, bool vary) { if (GameAudio.Instance) GameAudio.Instance.effects.Play(clip, vary); }

        // The countdown is a signal, so it always sounds the same. Sounds that repeat change a little.
        void Countdown(int number) => Play(countdown, false);
        void Go() => Play(go, false);
        void OffTrack() => Play(offTrack, true);

        /// <summary>The final lap has its own jingle in the music.</summary>
        void Lap(int now, int laps) { if (now < laps) Play(newLap, true); }

        void Place(int from, int to)
        {
            // Two cars side by side can swap places several times in a second.
            if (Time.time < nextPlaceSound) return;
            nextPlaceSound = Time.time + PlacePause;
            Play(to < from ? placeGained : placeLost, true);
        }

        void Update()
        {
            float pitch = Mathf.Lerp(IdlePitch, TopPitch, race.Speed / TopSpeed);
            engine.pitch = Mathf.Lerp(engine.pitch, pitch, 1 - Mathf.Exp(-8 * Time.deltaTime));
            engine.volume = Mathf.MoveTowards(engine.volume, race.Running ? EngineVolume : 0, Time.deltaTime * 2);
        }
    }
}
