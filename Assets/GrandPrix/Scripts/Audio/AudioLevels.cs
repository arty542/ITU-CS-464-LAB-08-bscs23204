using UnityEngine;
using UnityEngine.Audio;

namespace GrandPrix
{
    /// <summary>The four volume groups in the Audio Mixer. Music, SFX and UI all run into Master.</summary>
    public enum VolumeGroup { Master, Music, Sfx, Ui }

    /// <summary>
    /// Saves the four volumes and sends them to the mixer. A slider goes from 0 to 1, but we hear loudness
    /// in decibels, so the value is converted with a logarithm: 1 is 0 dB, half is -6 dB, 0 is -80 dB (silent).
    /// </summary>
    public class AudioLevels : MonoBehaviour
    {
        public const float SilentDecibels = -80, SmallestValue = .0001f;

        public static AudioLevels Instance { get; private set; }

        public AudioMixer mixer;

        // The names of the exposed mixer parameters, also used as the saved keys.
        static readonly string[] Parameters = { "MasterVolume", "MusicVolume", "SfxVolume", "UiVolume" };
        static readonly float[] Defaults = { 1, .6f, .85f, .85f };

        void Awake() => Instance = this;

        /// <summary>In Start, because the mixer ignores values that are set in Awake.</summary>
        void Start()
        {
            foreach (VolumeGroup group in System.Enum.GetValues(typeof(VolumeGroup))) Apply(group);
        }

        public static float Get(VolumeGroup group) => Mathf.Clamp01(PlayerPrefs.GetFloat("GP." + Parameters[(int)group], Defaults[(int)group]));

        public void Set(VolumeGroup group, float value)
        {
            PlayerPrefs.SetFloat("GP." + Parameters[(int)group], Mathf.Clamp01(value));
            Apply(group);
        }

        /// <summary>The logarithm of 0 does not exist, so the bottom of the slider is a fixed mute.</summary>
        public static float ToDecibels(float value) => value <= SmallestValue ? SilentDecibels : Mathf.Log10(value) * 20;

        void Apply(VolumeGroup group) => mixer.SetFloat(Parameters[(int)group], ToDecibels(Get(group)));

        /// <summary>Phones can close a game in the background without warning.</summary>
        void OnApplicationPause(bool paused) { if (paused) PlayerPrefs.Save(); }
    }
}
