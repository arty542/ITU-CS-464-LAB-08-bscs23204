using UnityEngine;

namespace GrandPrix
{
    /// <summary>Wheel guns and the car dropping off the jack, when you stop the marker in the pit box.</summary>
    public class PitSounds : MonoBehaviour
    {
        public PitScreen pit;
        public AudioClip wheelGuns;

        void OnEnable() => pit.Stopped += Play;
        void OnDisable() => pit.Stopped -= Play;

        void Play(bool perfect) => GameAudio.Instance.effects.Play(wheelGuns);
    }
}
