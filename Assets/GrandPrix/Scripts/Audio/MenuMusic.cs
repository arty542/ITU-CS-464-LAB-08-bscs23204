using UnityEngine;

namespace GrandPrix
{
    /// <summary>Brings the menu music back whenever you arrive in the menus. The race looks after its own music (RaceMusic).</summary>
    public class MenuMusic : MonoBehaviour
    {
        public ScreenManager manager;
        public MusicPlayer player;
        public AudioClip theme;

        void OnEnable() => manager.ScreenChanged += Change;
        void OnDisable() => manager.ScreenChanged -= Change;

        void Start() => player.CrossfadeTo(theme, 1.5f);

        void Change(GameScreen from, GameScreen to, bool forward)
        {
            // Loading, the pit stop, the results and Settings opened from Pause keep the music that is already playing.
            bool keep = to.ShowsTrack || to == manager.loading || to == manager.pit || to == manager.results
                || to == manager.settings && from == manager.pause;
            if (!keep) player.CrossfadeTo(theme, 1.2f);
        }
    }
}
