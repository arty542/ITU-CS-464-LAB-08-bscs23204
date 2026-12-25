using System.Collections;
using UnityEngine;

namespace GrandPrix
{
    /// <summary>
    /// Plays short sounds. It takes turns between a few sources, so sounds can overlap and each one
    /// can have its own pitch. A small change in pitch and volume keeps repeated sounds from feeling mechanical.
    /// </summary>
    public class OneShotPlayer : MonoBehaviour
    {
        public AudioSource[] voices;
        [Range(0, 2), Tooltip("Largest change in pitch, in semitones up or down.")]
        public float pitchRange = .5f;
        [Range(0, 1)] public float minVolume = .9f;
        public bool playsWhilePaused;

        int next;

        public void Play(AudioClip clip, bool vary = true) => Play(clip, vary, playsWhilePaused);

        /// <summary>Lets you hear a race sound from Settings, even in the middle of a paused race.</summary>
        public void TryOut(AudioClip clip) => Play(clip, false, true);

        public void PlayAfter(AudioClip clip, float seconds) => StartCoroutine(Later(clip, seconds));

        void Play(AudioClip clip, bool vary, bool duringPause)
        {
            if (!clip) return;
            var voice = voices[next];
            next = (next + 1) % voices.Length;
            voice.ignoreListenerPause = duringPause;
            // Twelve semitones double the frequency.
            voice.pitch = vary ? Mathf.Pow(2, Random.Range(-pitchRange, pitchRange) / 12) : 1;
            voice.PlayOneShot(clip, vary ? Random.Range(minVolume, 1) : 1);
        }

        IEnumerator Later(AudioClip clip, float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            Play(clip);
        }
    }
}
