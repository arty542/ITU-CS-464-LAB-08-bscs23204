using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GrandPrix
{
    /// <summary>
    /// Moves between screens. The kind of motion tells the player what kind of move it is:
    /// forward slides in from the right, back from the left, a race kerb wipes across between
    /// the menus and the track, and Pause drops down over the frozen race.
    /// </summary>
    public class ScreenManager : MonoBehaviour
    {
        [Header("Screens")]
        public TitleScreen title;
        public PaddockScreen paddock;
        public SeasonScreen season;
        public WeekendScreen weekend;
        public QualifyingScreen qualifying;
        public GarageScreen garage;
        public PitScreen pit;
        public PauseScreen pause;
        public ResultsScreen results;
        public SettingsScreen settings;
        [Header("Between the menus and the Race scene")]
        public LoadingScreen loading;
        public DriveScreen drive;
        [Header("Shared")]
        public CarStage stage;
        [Tooltip("Clears the screen behind the menus. The Race scene has its own camera.")]
        public Camera menuCamera;
        public GameObject[] menuBackdrop;
        public RectTransform curtain;
        public CanvasGroup toast;
        public Text toastText;

        const float SlideTime = .4f, WipeTime = .32f;

        /// <summary>From, to, and whether the move goes forward. Sound and music listen to this.</summary>
        public event Action<GameScreen, GameScreen, bool> ScreenChanged;
        public event Action<bool> PauseChanged;
        /// <summary>Escape, or the Android back button.</summary>
        public event Action<GameScreen> BackKeyPressed;

        public GameScreen Current { get; private set; }
        public bool Busy { get; private set; }
        /// <summary>The race that is loaded now, or null in the menus.</summary>
        public RaceSession Race { get; private set; }

        TweenHandle toastMotion;
        float toastUntil;
        bool paused;

        void Awake()
        {
            Tween.Reduced = GameState.ReducedMotion;
            foreach (var screen in new GameScreen[] { title, paddock, season, weekend, qualifying, garage, pit, pause, results, settings, loading, drive })
            {
                screen.gameObject.SetActive(true);
                screen.Init(this);
                screen.gameObject.SetActive(false);
            }
            toast.alpha = 0;
            toast.blocksRaycasts = false;
            curtain.gameObject.SetActive(false);
            SetTrack(false);
        }

        void Start()
        {
            stage.SetTyre(GameState.Tyre);
            Current = title;
            title.gameObject.SetActive(true);
            title.Enter();
        }

        void SetTrack(bool on)
        {
            if (Race) Race.gameObject.SetActive(on);
            menuCamera.enabled = !on;
            stage.gameObject.SetActive(!on);
            foreach (var part in menuBackdrop) part.SetActive(!on);
        }

        /// <summary>Every drive starts here: menus, loading screen, race.</summary>
        public void StartRace(int round, int session)
        {
            if (Busy) return;
            loading.Prepare(round, session);
            Go(loading, true);
        }

        /// <summary>Called by the loading screen when the Race scene has arrived. It stays hidden until the kerb wipes across.</summary>
        public void SetRace(RaceSession race)
        {
            Race = race;
            race.gameObject.SetActive(false);
        }

        /// <summary>The race waits in memory during a pit stop and while you change settings from Pause.</summary>
        bool KeepsRace(GameScreen next) => next.ShowsTrack || next == pit || next == settings && next.CameFrom == pause;

        bool IsPaused(GameScreen next) => next == pause || next == settings && next.CameFrom == pause;

        void UnloadRace()
        {
            if (!Race) return;
            SceneManager.UnloadSceneAsync(Race.gameObject.scene);
            Race = null;
        }

        public void Go(GameScreen next, bool forward)
        {
            if (Busy || next == Current) return;
            Busy = true;
            if (forward) next.CameFrom = Current;
            var old = Current;
            old.Group.blocksRaycasts = false;
            next.Group.blocksRaycasts = false;
            ScreenChanged?.Invoke(old, next, forward);
            if (old.ShowsTrack != next.ShowsTrack) Wipe(old, next, forward);
            else if (next.ShowsTrack) Drop(old, next);
            else Slide(old, next, forward);
        }

        void Arrive(GameScreen next)
        {
            Current = next;
            // Stops everything in the race that moves on game time. Menus and tweens use unscaled time.
            bool stop = IsPaused(next);
            Time.timeScale = stop ? 0 : 1;
            if (stop != paused) { paused = stop; PauseChanged?.Invoke(stop); }
            next.Group.alpha = 1;
            next.Rect.anchoredPosition = Vector2.zero;
            next.gameObject.SetActive(true);
            next.Enter();
        }

        void Leave(GameScreen old)
        {
            old.gameObject.SetActive(false);
            old.Rect.anchoredPosition = Vector2.zero;
            old.Group.alpha = 1;
            old.Group.blocksRaycasts = true;
        }

        void Done(GameScreen next)
        {
            next.Group.blocksRaycasts = true;
            Busy = false;
        }

        void Slide(GameScreen old, GameScreen next, bool forward)
        {
            float width = ((RectTransform)transform).rect.width, side = forward ? 1 : -1;
            Arrive(next);
            next.transform.SetSiblingIndex(toast.transform.GetSiblingIndex() - 1);
            Tween.Run(this, SlideTime, EaseType.OutCubic, t =>
            {
                next.Rect.anchoredPosition = new Vector2(side * width * (1 - t), 0);
                // The old screen leaves more slowly and fades, so the eye follows the new one.
                old.Rect.anchoredPosition = new Vector2(-side * width * .35f * t, 0);
                old.Group.alpha = 1 - t;
            }, () => { Leave(old); Done(next); });
        }

        /// <summary>Menus to track and back. OutCubic closes the kerb quickly, InQuad pulls it away like a car setting off.</summary>
        void Wipe(GameScreen old, GameScreen next, bool forward)
        {
            float width = ((RectTransform)curtain.parent).rect.width * 1.1f, side = forward ? 1 : -1;
            curtain.gameObject.SetActive(true);
            Tween.Run(this, WipeTime, EaseType.OutCubic, t => curtain.anchoredPosition = new Vector2(side * width * (1 - t), 0), () =>
            {
                Leave(old);
                SetTrack(next.ShowsTrack);
                if (!KeepsRace(next)) UnloadRace();
                Arrive(next);
                Tween.Run(this, WipeTime, EaseType.InQuad, t => curtain.anchoredPosition = new Vector2(-side * width * t, 0), () =>
                {
                    curtain.gameObject.SetActive(false);
                    Done(next);
                }, .08f);
            });
        }

        void Drop(GameScreen old, GameScreen next)
        {
            bool pausing = next == pause;
            float height = ((RectTransform)transform).rect.height;
            var mover = pausing ? next : old;
            Arrive(next);
            if (pausing) Leave(old);
            else old.transform.SetSiblingIndex(toast.transform.GetSiblingIndex() - 1);
            Tween.Run(this, pausing ? .42f : .25f, pausing ? EaseType.OutBack : EaseType.InQuad, t =>
                pause.SetDrop(pausing ? t : 1 - t, height), () => { if (!pausing) Leave(old); Done(next); });
        }

        public void Toast(string message)
        {
            toastText.text = message;
            toastUntil = Time.unscaledTime + 2.6f;
            toastMotion?.Kill();
            var rt = (RectTransform)toast.transform;
            float from = toast.alpha;
            toastMotion = Tween.Run(this, .28f, EaseType.OutBack, t =>
            {
                toast.alpha = Mathf.Lerp(from, 1, t);
                rt.localScale = Vector3.one * Mathf.LerpUnclamped(.85f, 1, t);
            }, () => toastMotion = null);
        }

        void Update()
        {
            if (toast.alpha > 0 && toastMotion == null && Time.unscaledTime > toastUntil) toast.alpha = Mathf.MoveTowards(toast.alpha, 0, Time.unscaledDeltaTime * 5);
            if (Busy || !Current || Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
            BackKeyPressed?.Invoke(Current);
            // The Back button on the screen goes down with the key. It comes up again when the screen has left.
            foreach (var button in Current.GetComponentsInChildren<ToyButton>())
                if (button.cue == ToyButton.Cue.Back || button.cue == ToyButton.Cue.Close) button.HoldKey(true);
            Current.Back();
        }
    }
}
