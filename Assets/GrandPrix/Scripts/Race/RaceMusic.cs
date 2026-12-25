using UnityEngine;

namespace GrandPrix
{
    /// <summary>
    /// Changes the music with the race: silence on the grid, the race theme from "Go!", a faster version after
    /// the final lap jingle, and an ending that fits your result.
    /// </summary>
    public class RaceMusic : MonoBehaviour
    {
        public RaceSession race;
        public AudioClip theme;
        [Header("Final lap")]
        public AudioClip finalLapJingle;
        public AudioClip finalLap;
        [Header("Podium, points, no points")]
        public AudioClip bestJingle;
        public AudioClip best, goodJingle, good, badJingle, bad;

        static MusicPlayer Player => GameAudio.Instance ? GameAudio.Instance.music : null;

        void OnEnable()
        {
            race.LinedUp += Quiet;
            race.Started += Begin;
            race.LapStarted += Lap;
            race.Finished += End;
            // Not while the scene is still loading, and not when you come back from the pit stop.
            if (race.Laps > 0 && race.Distance <= 0) Quiet();
        }

        void OnDisable()
        {
            race.LinedUp -= Quiet;
            race.Started -= Begin;
            race.LapStarted -= Lap;
            race.Finished -= End;
        }

        void Quiet() { if (Player) Player.FadeOut(.8f); }
        void Begin() { if (Player) Player.CrossfadeTo(theme, .6f); }

        void Lap(int now, int laps)
        {
            if (Player && race.IsRace && now == laps) Player.CrossfadeTo(finalLap, .35f, finalLapJingle);
        }

        void End(RaceResult result)
        {
            // Practice and qualifying go straight back to the menus and their music.
            if (!Player || !race.IsRace) return;
            if (result.place <= 3) Player.CrossfadeTo(best, .35f, bestJingle);
            else if (Field.Points(result.kind, result.place) > 0) Player.CrossfadeTo(good, .35f, goodJingle);
            else Player.CrossfadeTo(bad, .35f, badJingle);
        }
    }
}
