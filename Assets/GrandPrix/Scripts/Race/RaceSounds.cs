using UnityEngine;

namespace GrandPrix
{
    /// <summary>Plays a sound for each thing the race announces.</summary>
    public class RaceSounds : MonoBehaviour
    {
        public RaceSession race;

        void OnEnable()
        {
            race.CountdownTicked += Countdown;
            race.Started += GameAudio.Good;
            race.LapStarted += Lap;
            race.WentOffTrack += Off;
            race.Finished += Finish;
        }

        void OnDisable()
        {
            race.CountdownTicked -= Countdown;
            race.Started -= GameAudio.Good;
            race.LapStarted -= Lap;
            race.WentOffTrack -= Off;
            race.Finished -= Finish;
            if (GameAudio.Instance) GameAudio.Instance.Engine(false);
        }

        void Countdown(int number) => GameAudio.Beep();
        void Lap(int now, int laps) => GameAudio.Beep();
        void Off() { GameAudio.Low(); GameAudio.Vibrate(); }
        void Finish(RaceResult result) => GameAudio.Good();

        void Update()
        {
            if (GameAudio.Instance) GameAudio.Instance.Engine(race.Running, race.Driving ? .7f + race.Speed / 60 : .6f);
        }
    }
}
