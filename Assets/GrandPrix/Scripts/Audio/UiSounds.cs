using UnityEngine;

namespace GrandPrix
{
    /// <summary>
    /// Gives every button, screen and answer in the menus its sound. It only listens: buttons and screens
    /// announce what happened with events and know nothing about audio.
    /// </summary>
    public class UiSounds : MonoBehaviour
    {
        public ScreenManager manager;
        public OneShotPlayer player;
        [Header("Buttons")]
        public AudioClip press;
        public AudioClip select, back;
        [Header("Screens and panels")]
        public AudioClip open;
        public AudioClip close, pause, resume;
        [Header("Answers")]
        public AudioClip success;
        public AudioClip error;
        [Header("Played when the SFX slider is let go")]
        public AudioClip effectExample;

        /// <summary>The screen sound follows the button sound instead of covering it.</summary>
        const float AfterPress = .16f;
        /// <summary>The answer comes when the car drops off the jack.</summary>
        const float AfterWheels = .85f;

        void OnEnable()
        {
            ToyButton.Pressed += PlayButton;
            ToyButton.Refused += PlayRefused;
            VolumeSlider.Released += TryVolume;
            manager.ScreenChanged += PlayScreen;
            manager.BackKeyPressed += PlayBackKey;
            manager.pit.Stopped += PlayPitAnswer;
            manager.qualifying.LapJudged += PlayAnswer;
        }

        void OnDisable()
        {
            ToyButton.Pressed -= PlayButton;
            ToyButton.Refused -= PlayRefused;
            VolumeSlider.Released -= TryVolume;
            manager.ScreenChanged -= PlayScreen;
            manager.BackKeyPressed -= PlayBackKey;
            manager.pit.Stopped -= PlayPitAnswer;
            manager.qualifying.LapJudged -= PlayAnswer;
        }

        void PlayButton(ToyButton button)
        {
            switch (button.cue)
            {
                case ToyButton.Cue.Press: player.Play(press); break;
                case ToyButton.Cue.Select: player.Play(select); break;
                case ToyButton.Cue.Back: player.Play(back); break;
                case ToyButton.Cue.Close: player.Play(close); break;
            }
        }

        void PlayRefused() => player.Play(error);

        void PlayScreen(GameScreen from, GameScreen to, bool forward)
        {
            if (to == manager.pause && from == manager.drive) player.Play(pause, false);
            else if (from == manager.pause && to == manager.drive) player.Play(resume, false);
            // The race, the pit stop and the results have their own sounds.
            else if (forward && !to.ShowsTrack && to != manager.loading && to != manager.pit && to != manager.results) player.PlayAfter(open, AfterPress);
        }

        void PlayBackKey(GameScreen current)
        {
            if (current == manager.settings) player.Play(close);
            else if (!current.ShowsTrack && current != manager.loading && current != manager.pit) player.Play(back);
        }

        void PlayAnswer(bool good) => player.Play(good ? success : error, false);

        void PlayPitAnswer(bool perfect) => player.PlayAfter(perfect ? success : error, AfterWheels);

        void TryVolume(VolumeGroup group)
        {
            if (group == VolumeGroup.Sfx) GameAudio.Instance.effects.TryOut(effectExample);
            else if (group != VolumeGroup.Music) player.Play(press, false);
        }
    }
}
