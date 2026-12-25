using UnityEngine;

namespace GrandPrix
{
    /// <summary>
    /// The one place to find the three players. It lives in the menu scene, which stays loaded during a race,
    /// so no button and no car needs an AudioSource of its own.
    /// </summary>
    public class GameAudio : MonoBehaviour
    {
        public static GameAudio Instance { get; private set; }

        public MusicPlayer music;
        [Tooltip("Race sounds. They stop while the game is paused.")]
        public OneShotPlayer effects;
        [Tooltip("Menu sounds. They also work in the pause menu.")]
        public OneShotPlayer ui;

        void Awake() => Instance = this;
    }
}
