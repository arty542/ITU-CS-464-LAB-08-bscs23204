using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GrandPrix
{
    /// <summary>
    /// The display on top of the race: steering buttons, position, lap, tyres and messages.
    /// It listens to the race. The race does not know this display exists.
    /// </summary>
    public class DriveScreen : GameScreen
    {
        public Text position, lap, time, tyreText, message, session;
        public RectTransform tyreFill;
        public CanvasGroup messageGroup;
        public HoldButton left, right;
        public ToyButton pause, pitButton;
        public GameObject positionPanel;
        public TrackMap map;

        public override bool ShowsTrack => true;

        RaceSession race;
        float messageUntil;

        protected override void Setup()
        {
            pause.Clicked += Back;
            pitButton.Clicked += () => { if (!Manager.Busy && race) race.CallPit(); };
        }

        void OnEnable()
        {
            race = RaceSession.Instance;
            if (!race) return;
            race.CountdownTicked += ShowCountdown;
            race.Started += ShowStart;
            race.LapStarted += ShowLap;
            race.PlaceChanged += ShowPlace;
            race.WentOffTrack += ShowOffTrack;
            race.PitWindowOpened += ShowPitWindow;
            race.PitCalled += GoToPit;
            race.Finished += ShowResult;
        }

        void OnDisable()
        {
            if (!race) return;
            race.CountdownTicked -= ShowCountdown;
            race.Started -= ShowStart;
            race.LapStarted -= ShowLap;
            race.PlaceChanged -= ShowPlace;
            race.WentOffTrack -= ShowOffTrack;
            race.PitWindowOpened -= ShowPitWindow;
            race.PitCalled -= GoToPit;
            race.Finished -= ShowResult;
            race.Running = false;
        }

        public override void Enter()
        {
            map.Show(race.world.Track);
            positionPanel.SetActive(race.IsRace);
            session.text = race.Title;
            messageGroup.alpha = 0;
            messageUntil = 0;
            if (race.JustPitted) { race.JustPitted = false; Say("Go, go, go!", 1.2f); }
            else if (!race.IsRace && race.Distance == 0) Say("Flying lap", 1.4f);
            race.Frozen = true;
            race.Running = true;
            Refresh();
        }

        void Update()
        {
            if (Time.unscaledTime > messageUntil) messageGroup.alpha = Mathf.MoveTowards(messageGroup.alpha, 0, Time.unscaledDeltaTime * 5);
            if (!race) return;
            race.Frozen = Manager.Busy;
            float steer = (right.Held ? 1 : 0) - (left.Held ? 1 : 0);
            var keys = Keyboard.current;
            if (keys != null)
            {
                if (keys.rightArrowKey.isPressed || keys.dKey.isPressed) steer += 1;
                if (keys.leftArrowKey.isPressed || keys.aKey.isPressed) steer -= 1;
            }
            race.Steer = Mathf.Clamp(steer, -1, 1);
            Refresh();
        }

        void Refresh()
        {
            position.text = "P" + race.Rank;
            lap.text = "Lap " + race.CurrentLap + " of " + race.Laps;
            time.text = Field.Time(race.ShownTime);
            tyreFill.anchorMax = new Vector2(Mathf.Max(.06f, race.TyreLeft), 1);
            tyreText.text = Palette.TyreNames[race.Tyre] + " " + Mathf.RoundToInt(race.TyreLeft * 100) + "%";
            map.SetProgress(race.Distance);
            pitButton.gameObject.SetActive(race.HasPitStop);
            var look = race.PitOpen ? ToyButton.Look.Primary : ToyButton.Look.Disabled;
            if (pitButton.CurrentLook != look) pitButton.SetLook(look);
            pitButton.SetText(race.HasPitted ? "Pitted" : "Pit stop");
        }

        // ---------- Answers to the race ----------

        void ShowCountdown(int number) => Say(number.ToString(), .7f);
        void ShowStart() => Say(race.IsRace ? "Go!" : "Push!", .8f);
        void ShowLap(int now, int laps) { if (now == laps && race.IsRace) Say("Final lap", 1.2f); }
        void ShowOffTrack() => Say("Off track", .9f);
        void ShowPitWindow() => Say("Pit window open", 1.4f);

        void ShowPlace(int from, int to)
        {
            // The number jumps when you gain or lose a place.
            var rt = position.rectTransform;
            Tween.Run(rt, .3f, EaseType.OutBack, t => rt.localScale = Vector3.one * Mathf.LerpUnclamped(1.35f, 1, t));
        }

        void Say(string text, float seconds)
        {
            message.text = text;
            messageUntil = Time.unscaledTime + seconds;
            messageGroup.alpha = 1;
            var rt = message.rectTransform;
            Tween.Run(rt, .25f, EaseType.OutBack, t => rt.localScale = Vector3.one * Mathf.LerpUnclamped(.7f, 1, t));
        }

        void GoToPit()
        {
            Manager.pit.Prepare(race.Tyre, race.Rank);
            Manager.Go(Manager.pit, true);
        }

        void ShowResult(RaceResult r)
        {
            if (r.kind == SessionKind.Qualifying || r.kind == SessionKind.SprintQualifying)
            {
                Manager.qualifying.LapDone(r.pace);
                Manager.Go(Manager.qualifying, false);
                return;
            }
            GameState.SaveResult(r.round, r.index, r.place);
            if (r.kind == SessionKind.Practice)
            {
                Manager.Toast(SeasonData.Rounds[r.round].Sessions[r.index].name + ": P" + r.place + " with " + Field.Time(r.time));
                Manager.Go(Manager.weekend, false);
                return;
            }
            Manager.results.Prepare(r);
            Manager.Go(Manager.results, true);
        }

        public override void Back()
        {
            if (race && race.Running) Manager.Go(Manager.pause, true);
        }
    }
}
