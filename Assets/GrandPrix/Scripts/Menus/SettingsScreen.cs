using UnityEngine;
using UnityEngine.UI;

namespace GrandPrix
{
    /// <summary>Sound, comfort options and the credits.</summary>
    public class SettingsScreen : GameScreen
    {
        public ToyButton back, motion, vibration, reset;
        public Slider music, sound;
        public Text musicValue, soundValue;

        float resetArmedUntil;

        protected override void Setup()
        {
            back.Clicked += Back;
            music.SetValueWithoutNotify(GameState.Music);
            sound.SetValueWithoutNotify(GameState.Sound);
            music.onValueChanged.AddListener(v => { GameState.Music = v; Refresh(); });
            sound.onValueChanged.AddListener(v => { GameState.Sound = v; Refresh(); });
            motion.Clicked += () => { GameState.ReducedMotion = !GameState.ReducedMotion; Tween.Reduced = GameState.ReducedMotion; Pop(motion); Refresh(); };
            vibration.Clicked += () => { GameState.Vibration = !GameState.Vibration; Pop(vibration); Refresh(); };
            reset.Clicked += Reset;
        }

        public override void Enter()
        {
            resetArmedUntil = 0;
            // Restarting the season makes no sense in the middle of a race.
            reset.gameObject.SetActive(CameFrom != Manager.pause);
            Refresh();
        }

        void Refresh()
        {
            musicValue.text = Mathf.RoundToInt(GameState.Music * 100) + "%";
            soundValue.text = Mathf.RoundToInt(GameState.Sound * 100) + "%";
            Switch(motion, GameState.ReducedMotion);
            Switch(vibration, GameState.Vibration);
            reset.SetText(Time.unscaledTime < resetArmedUntil ? "Tap again to erase" : "Restart season");
            if (GameAudio.Instance) GameAudio.Instance.ApplyVolumes();
        }

        /// <summary>On is a filled button with a tick and the word On, so it does not depend on colour.</summary>
        static void Switch(ToyButton button, bool on)
        {
            button.SetText(on ? "On" : "Off");
            button.SetLook(on ? ToyButton.Look.Selected : ToyButton.Look.Secondary);
            button.icon.gameObject.SetActive(on);
        }

        static void Pop(ToyButton button)
        {
            var content = button.content;
            Tween.Run(content, .25f, EaseType.OutBack, t => content.localScale = Vector3.one * Mathf.LerpUnclamped(.85f, 1, t));
        }

        void Reset()
        {
            if (Time.unscaledTime >= resetArmedUntil)
            {
                // Erasing a season always takes two taps.
                resetArmedUntil = Time.unscaledTime + 4;
                Refresh();
                Invoke(nameof(Refresh), 4.05f);
                return;
            }
            resetArmedUntil = 0;
            GameState.ResetAll();
            Refresh();
            Manager.Toast("Season restarted");
            Manager.Go(Manager.title, false);
        }

        void OnDisable() => CancelInvoke();

        public override void Back() => Manager.Go(CameFrom ? CameFrom : Manager.paddock, false);
    }
}
