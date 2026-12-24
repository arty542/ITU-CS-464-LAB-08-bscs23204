using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GrandPrix
{
    /// <summary>
    /// The short race that connects the menus. The car accelerates by itself; you steer to stay on the racing line.
    /// Practice and qualifying are one flying lap, a sprint is two laps, a Grand Prix is three laps with one pit stop.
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

        /// <summary>Used by automated checks: steers along the racing line.</summary>
        public static bool Autopilot;

        public override bool ShowsTrack => true;
        public int Laps { get; private set; }
        public int CurrentLap => Mathf.Min(Laps, (int)(distance / Track.Length) + 1);
        public int Tyre { get; private set; }

        TrackWorld World => Manager.world;
        Team Car => SeasonData.Teams[Mathf.Max(0, GameState.Team)];

        SessionKind kind;
        int round, index, grid, rank, warned;
        float distance, side, sideSpeed, speed, elapsed, par, wear, pitLoss, countdown, offTrack, rankTimer, messageUntil;
        const float PitExitSpeed = 14;
        bool active, pitted, resuming;
        List<Field.Entry> rivals, order;

        protected override void Setup()
        {
            pause.Clicked += Back;
            pitButton.Clicked += Box;
        }

        /// <summary>Call before moving to this screen.</summary>
        public void Prepare(int roundIndex, int sessionIndex)
        {
            round = roundIndex;
            index = sessionIndex;
            kind = SeasonData.Rounds[round].Sessions[index].kind;
            Laps = kind == SessionKind.Race ? 3 : kind == SessionKind.Sprint ? 2 : 1;
            Tyre = GameState.Tyre;
            distance = side = sideSpeed = speed = elapsed = wear = pitLoss = offTrack = 0;
            pitted = resuming = false;
            warned = 0;
            int team = Mathf.Max(0, GameState.Team);
            rivals = Field.Rivals(team);
            foreach (var e in rivals) e.points = Field.Size;
            grid = 1;
            if (IsRace)
            {
                // Grid positions come from the qualifying session that set them.
                int from = kind == SessionKind.Race ? 3 : 1;
                grid = Mathf.Max(1, GameState.Result(round, from));
                var line = Field.Order(round, from, team, grid);
                foreach (var e in rivals) e.points = line.FindIndex(x => x.id == e.id) + 1;
            }
            rank = grid;
            World.Prepare(round, Car, Tyre);
            par = World.Track.Par(Laps, !IsRace);
            countdown = IsRace ? 3.2f : 1.2f;
            if (!IsRace) speed = World.Track.TargetSpeed(0, Track.TopSpeed(Car.speed), Car.grip, 0);
            order = LiveOrder(0);
        }

        bool IsRace => kind == SessionKind.Race || kind == SessionKind.Sprint;

        public override void Enter()
        {
            active = true;
            map.Show(World.Track);
            positionPanel.SetActive(IsRace);
            session.text = SeasonData.Rounds[round].name + "  ·  " + SeasonData.Rounds[round].Sessions[index].name;
            messageGroup.alpha = 0;
            messageUntil = 0;
            if (resuming) { resuming = false; Say("Go, go, go!", 1.2f); }
            RefreshHud();
            World.Move(distance, side, 0, speed, 1);
            if (GameAudio.Instance) GameAudio.Instance.Engine(true, .6f);
        }

        void OnDisable()
        {
            active = false;
            if (GameAudio.Instance) GameAudio.Instance.Engine(false);
        }

        void Update()
        {
            if (!active) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            if (Time.unscaledTime > messageUntil) messageGroup.alpha = Mathf.MoveTowards(messageGroup.alpha, 0, dt * 5);
            if (Manager.Busy) { World.Move(distance, side, 0, speed, dt); return; }

            if (countdown > 0)
            {
                int before = Mathf.CeilToInt(countdown);
                countdown -= dt;
                int now = Mathf.CeilToInt(countdown);
                if (IsRace && now != before && now > 0) { Say(now.ToString(), .7f); GameAudio.Beep(); }
                if (countdown > 0)
                {
                    if (!IsRace && messageGroup.alpha == 0) Say("Flying lap", 1f);
                    World.Move(distance, side, 0, 0, dt);
                    if (IsRace) World.ShowRivals(order, rank, distance, side, dt);
                    return;
                }
                Say(IsRace ? "Go!" : "Push!", .8f);
                GameAudio.Good();
            }
            Drive(dt);
        }

        void Drive(float dt)
        {
            var track = World.Track;
            float steer = (right.Held ? 1 : 0) - (left.Held ? 1 : 0);
            var keys = Keyboard.current;
            if (keys != null)
            {
                if (keys.rightArrowKey.isPressed || keys.dKey.isPressed) steer += 1;
                if (keys.leftArrowKey.isPressed || keys.aKey.isPressed) steer -= 1;
            }
            if (Autopilot) steer = Mathf.Clamp((track.Line(distance + 10) - side) * .7f, -1, 1);
            steer = Mathf.Clamp(steer, -1, 1);

            float grip = Mathf.Clamp01(Car.grip - wear * .25f);
            float line = track.Line(distance), curve = track.Curve(distance);
            bool off = Mathf.Abs(side) > Track.HalfWidth + .4f;
            float compound = Tyre == 0 ? 1.02f : Tyre == 1 ? 1.01f : 1;
            float top = Track.TopSpeed(Car.speed) * compound * (1 - .05f * Mathf.Pow(wear, 1.5f));
            float target = track.TargetSpeed(distance, top, grip, Mathf.Abs(side - line) / Track.HalfWidth) * (off ? .55f : 1);
            speed = Mathf.MoveTowards(speed, target, (speed < target ? 24 : 60) * dt);

            // Corners push the car outwards, so you have to steer into them.
            float push = -curve * speed * speed * .075f * (1.3f - .4f * grip);
            sideSpeed = Mathf.Lerp(sideSpeed, steer * 11.5f + push, 1 - Mathf.Exp(-9 * dt));
            side = Mathf.Clamp(side + sideSpeed * dt, -11, 11);

            float before = distance;
            distance += speed * dt;
            elapsed += dt;
            float perLap = Tyre == 0 ? .5f : Tyre == 1 ? .33f : .22f;
            wear = Mathf.Clamp01(wear + speed * dt / Track.Length * perLap);

            if (off)
            {
                if (offTrack == 0) { Say("Off track", .9f); GameAudio.Low(); GameAudio.Vibrate(); }
                offTrack = .6f;
            }
            else offTrack = Mathf.MoveTowards(offTrack, 0, dt);

            World.Move(distance, side, steer, speed, dt);
            if (GameAudio.Instance) GameAudio.Instance.Engine(true, .7f + speed / 60);

            int lapBefore = (int)(before / Track.Length), lapNow = (int)(distance / Track.Length);
            if (distance >= Track.Length * Laps) { Finish(); return; }
            if (lapNow != lapBefore)
            {
                if (lapNow == Laps - 1 && IsRace) Say("Final lap", 1.2f);
                GameAudio.Beep();
            }
            if (kind == SessionKind.Race && !pitted)
            {
                if (warned == 0 && distance > Track.Length * .9f) { warned = 1; Say("Pit window open", 1.4f); }
                // One stop is required, so the team calls you in if you have not stopped by the last lap.
                if (distance > Track.Length * 2 - 4) { Box(); return; }
            }
            rankTimer -= dt;
            if (IsRace && rankTimer <= 0)
            {
                rankTimer = .35f;
                int old = rank;
                order = LiveOrder(Progress);
                rank = order.FindIndex(e => e.you) + 1;
                if (rank != old)
                {
                    // The number jumps when you gain or lose a place.
                    var rt = position.rectTransform;
                    Tween.Run(rt, .3f, EaseType.OutBack, t => rt.localScale = Vector3.one * Mathf.LerpUnclamped(1.35f, 1, t));
                }
            }
            if (IsRace) World.ShowRivals(order, rank, distance, side, dt);
            RefreshHud();
        }

        float Progress => distance / (Track.Length * Laps);

        /// <summary>How far behind a perfect drive you are, as a share of the whole session. Lower is better.</summary>
        float Pace(float progress) => (elapsed - World.Track.ParAt(progress * Track.Length * Laps)) / par * .12f;

        List<Field.Entry> LiveOrder(float progress)
        {
            var list = new List<Field.Entry>(rivals);
            foreach (var e in rivals) e.time = Field.RivalPace(e.id, round, index, 0) * progress + e.points * .0004f * (1 - progress);
            var you = Field.Player(Mathf.Max(0, GameState.Team));
            you.time = Pace(progress) + pitLoss + grid * (.0004f * (1 - progress) + .00012f * progress) - .00001f;
            list.Add(you);
            list.Sort((a, b) => a.time.CompareTo(b.time));
            return list;
        }

        void RefreshHud()
        {
            position.text = "P" + rank;
            lap.text = "Lap " + CurrentLap + " of " + Laps;
            time.text = Field.Time(ShownTime(Mathf.Clamp01(Progress)));
            tyreFill.anchorMax = new Vector2(Mathf.Max(.06f, 1 - wear), 1);
            tyreText.text = Palette.TyreNames[Tyre] + " " + Mathf.RoundToInt((1 - wear) * 100) + "%";
            map.SetProgress(distance);
            bool canPit = kind == SessionKind.Race && !pitted;
            pitButton.gameObject.SetActive(kind == SessionKind.Race);
            var look = canPit && distance > Track.Length * .9f ? ToyButton.Look.Primary : ToyButton.Look.Disabled;
            if (pitButton.CurrentLook != look) pitButton.SetLook(look);
            pitButton.SetText(pitted ? "Pitted" : "Pit stop");
        }

        float ShownTime(float progress) => Field.BaseLap(round) * Laps * (progress + Pace(progress) + pitLoss);

        void Say(string text, float seconds)
        {
            message.text = text;
            messageUntil = Time.unscaledTime + seconds;
            messageGroup.alpha = 1;
            var rt = message.rectTransform;
            Tween.Run(rt, .25f, EaseType.OutBack, t => rt.localScale = Vector3.one * Mathf.LerpUnclamped(.7f, 1, t));
        }

        // ---------- Leaving the track ----------

        void Box()
        {
            if (Manager.Busy || pitted || kind != SessionKind.Race || distance < Track.Length * .9f) return;
            pitted = true;
            Manager.pit.Prepare(Tyre, rank);
            Manager.Go(Manager.pit, true);
        }

        /// <summary>Called by the pit stop: new tyres, and the time lost there.</summary>
        public void LeavePit(int newTyre, float seconds)
        {
            Tyre = newTyre;
            wear = 0;
            pitLoss += Mathf.Max(0, seconds - 2) * .0013f;
            // Everyone stops once, so the time spent pulling away from the pits is not held against you.
            float top = Track.TopSpeed(Car.speed);
            elapsed -= (top - PitExitSpeed) * (top - PitExitSpeed) / (48 * top);
            speed = PitExitSpeed;
            side = sideSpeed = 0;
            resuming = true;
            World.SetTyre(newTyre);
        }

        public void Restart()
        {
            Prepare(round, index);
        }

        public string Info => SeasonData.Rounds[round].name + "  ·  " + SeasonData.Rounds[round].Sessions[index].name + (Laps > 1 ? "  ·  Lap " + CurrentLap + " of " + Laps : "");

        void Finish()
        {
            active = false;
            if (GameAudio.Instance) GameAudio.Instance.Engine(false);
            GameAudio.Good();
            float pace = Pace(1);
            string name = SeasonData.Rounds[round].Sessions[index].name;
            if (IsRace)
            {
                order = LiveOrder(1);
                rank = order.FindIndex(e => e.you) + 1;
                GameState.FinishSession(round, rank);
                Manager.results.Prepare(round, index, rank, grid, ShownTime(1));
                Manager.Go(Manager.results, true);
            }
            else if (kind == SessionKind.Practice)
            {
                int place = 1;
                foreach (var e in rivals) if (Field.RivalPace(e.id, round, index, 0) < pace) place++;
                GameState.FinishSession(round, place);
                Manager.Toast(name + ": P" + place + " with " + Field.Time(ShownTime(1)));
                Manager.Go(Manager.weekend, false);
            }
            else
            {
                Manager.qualifying.LapDone(pace);
                Manager.Go(Manager.qualifying, false);
            }
        }

        public override void Back()
        {
            if (active && countdown <= 0) Manager.Go(Manager.pause, true);
        }
    }
}
