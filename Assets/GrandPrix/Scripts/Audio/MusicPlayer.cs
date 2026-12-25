using System.Collections;
using UnityEngine;

namespace GrandPrix
{
    /// <summary>
    /// Plays one looping track at a time and crossfades to the next one. There are two of everything, because
    /// during a crossfade the old track is still getting quieter while the new one gets louder.
    /// A track can start with a short jingle, for example the final lap call.
    /// </summary>
    public class MusicPlayer : MonoBehaviour
    {
        [Tooltip("Two sources for the looping tracks.")]
        public AudioSource[] loops;
        [Tooltip("Two sources for the jingles that can come before a loop.")]
        public AudioSource[] jingles;

        /// <summary>The track that is playing or fading in, or null for silence.</summary>
        public AudioClip Current { get; private set; }

        readonly float[] levels = new float[2];
        int active;
        bool loopWaits;
        Coroutine fading;

        void Awake()
        {
            // Music keeps playing in the pause menu. The Paused snapshot makes it sound far away.
            for (int i = 0; i < 2; i++) loops[i].ignoreListenerPause = jingles[i].ignoreListenerPause = true;
        }

        public void FadeOut(float seconds) => CrossfadeTo(null, seconds);

        public void CrossfadeTo(AudioClip track, float seconds = 1.2f, AudioClip jingle = null)
        {
            if (track == Current) return;
            Current = track;
            int old = active;
            active = 1 - active;
            Halt(active);
            // A jingle has to be heard from its first note, so it starts at full volume.
            SetLevel(active, jingle ? 1 : 0);
            loopWaits = jingle;
            if (jingle) { jingles[active].clip = jingle; jingles[active].Play(); }
            if (track) { loops[active].clip = track; if (!jingle) loops[active].Play(); }
            if (fading != null) StopCoroutine(fading);
            fading = StartCoroutine(Fade(old, active, seconds, jingle));
        }

        /// <summary>Equal power: cosine down and sine up, so the total loudness stays the same in the middle.</summary>
        IEnumerator Fade(int old, int now, float seconds, bool jingle)
        {
            float start = levels[old];
            for (float t = 0; t < 1; t += Mathf.Min(Time.unscaledDeltaTime, .05f) / seconds)
            {
                SetLevel(old, start * Mathf.Cos(t * Mathf.PI / 2));
                if (!jingle) SetLevel(now, Mathf.Sin(t * Mathf.PI / 2));
                yield return null;
            }
            Halt(old);
            SetLevel(now, 1);
            fading = null;
        }

        void Update()
        {
            if (!loopWaits) return;
            var jingle = jingles[active];
            if (jingle.isPlaying && jingle.time < jingle.clip.length - .03f) return;
            loopWaits = false;
            loops[active].Play();
        }

        void SetLevel(int i, float value) => levels[i] = loops[i].volume = jingles[i].volume = value;

        void Halt(int i)
        {
            loops[i].Stop();
            jingles[i].Stop();
            SetLevel(i, 0);
        }
    }
}
