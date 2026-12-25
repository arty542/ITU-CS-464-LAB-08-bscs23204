using System;
using UnityEngine;
using UnityEngine.Audio;

namespace GrandPrix
{
    /// <summary>All sounds are generated in code. No recordings are used.</summary>
    public class GameAudio : MonoBehaviour
    {
        public static GameAudio Instance { get; private set; }

        public AudioMixerGroup musicGroup, sfxGroup, uiGroup;

        const int Rate = 22050;
        AudioSource music, effects, buttons, engine;
        AudioClip click, tick, good, low;

        void Awake()
        {
            Instance = this;
            music = Source(true, musicGroup);
            effects = Source(false, sfxGroup);
            buttons = Source(false, uiGroup);
            engine = Source(true, sfxGroup);
            engine.volume = .22f;
            click = Clip("Click", .09f, t => Mathf.Sin(t * 5200) * Mathf.Exp(-t * 60) * .5f);
            tick = Clip("Beep", .16f, t => Mathf.Sin(t * 2 * Mathf.PI * 660) * Mathf.Exp(-t * 16) * .4f);
            good = Clip("Good", .5f, t => (Mathf.Sin(t * 2 * Mathf.PI * (t < .12f ? 660 : t < .24f ? 880 : 1100))) * Mathf.Exp(-t * 6) * .35f);
            low = Clip("Low", .3f, t => Mathf.Sin(t * 2 * Mathf.PI * 180) * Mathf.Exp(-t * 11) * .5f);
            engine.clip = Clip("Engine", 1, t => { float p = t * 110 % 1; return (p * 2 - 1) * .22f + Mathf.Sin(t * 2 * Mathf.PI * 220) * .12f; });
            float[] notes = { 261.6f, 329.6f, 392f, 329.6f, 293.7f, 349.2f, 440f, 349.2f };
            music.clip = Clip("Paddock tune", 8, t =>
            {
                float beat = t % .25f, bass = t % 1f;
                float lead = Mathf.Sin(2 * Mathf.PI * notes[(int)(t * 4) % 8] * (t < 4 ? 1 : 1.122f) * t) * Mathf.Exp(-beat * 14) * .16f;
                float low2 = Mathf.Sin(2 * Mathf.PI * (t < 4 ? 130.8f : 146.8f) * t) * Mathf.Exp(-bass * 3) * .16f;
                return lead + low2;
            });
            music.Play();
        }

        AudioSource Source(bool loop, AudioMixerGroup group)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.outputAudioMixerGroup = group;
            return s;
        }

        static AudioClip Clip(string name, float length, Func<float, float> wave)
        {
            var data = new float[(int)(Rate * length)];
            for (int i = 0; i < data.Length; i++) data[i] = wave((float)i / Rate);
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void Engine(bool on, float pitch = 1)
        {
            if (on && !engine.isPlaying) engine.Play();
            if (!on && engine.isPlaying) engine.Stop();
            engine.pitch = pitch;
        }

        static void Play(Func<GameAudio, AudioClip> pick) { if (Instance) Instance.effects.PlayOneShot(pick(Instance)); }
        public static void Click() { if (Instance) Instance.buttons.PlayOneShot(Instance.click); }
        public static void Beep() => Play(a => a.tick);
        public static void Good() => Play(a => a.good);
        public static void Low() => Play(a => a.low);

        public static void Vibrate()
        {
#if UNITY_ANDROID || UNITY_IOS
            if (GameState.Vibration) Handheld.Vibrate();
#endif
        }
    }
}
