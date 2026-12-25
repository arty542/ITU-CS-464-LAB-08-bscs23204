using UnityEngine;
using UnityEngine.Audio;

namespace GrandPrix
{
    /// <summary>
    /// What you hear while the race is paused. Every race sound freezes with AudioListener.pause.
    /// Music and menu sounds ignore that pause, and the Paused snapshot takes the high notes out of the music,
    /// so it sounds as if it comes from the next room.
    /// </summary>
    public class PauseAudio : MonoBehaviour
    {
        public ScreenManager manager;
        public AudioMixer mixer;
        public float seconds = .3f;

        void OnEnable() => manager.PauseChanged += Apply;

        void OnDisable()
        {
            manager.PauseChanged -= Apply;
            AudioListener.pause = false;
        }

        void Apply(bool paused)
        {
            AudioListener.pause = paused;
            mixer.FindSnapshot(paused ? "Paused" : "Default").TransitionTo(seconds);
        }
    }
}
