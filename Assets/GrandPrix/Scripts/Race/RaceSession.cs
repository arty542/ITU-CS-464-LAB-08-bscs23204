using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GrandPrix
{
    /// <summary>What happened in a finished session.</summary>
    public struct RaceResult
    {
        public int round, index, place, grid;
        public float pace, time;
        public SessionKind kind;
    }

    /// <summary>
    /// The core gameplay, in the Race scene. It moves the car, keeps the running order and says what happened
    /// with C# events. It does not know who is listening: the display, sound, camera shake, flash and dust
    /// are separate components that subscribe in OnEnable and unsubscribe in OnDisable.
    /// Practice and qualifying are one flying lap, a sprint is two laps, a Grand Prix is three laps with one pit stop.
    /// </summary>
    public class RaceSession : MonoBehaviour
    {
        public static RaceSession Instance { get; private set; }

        public TrackWorld world;

        /// <summary>Used by automated checks: steers along the racing line.</summary>
        public static bool Autopilot;

        // ---------- What this system announces ----------
        public event Action LinedUp;                     // on the grid, before the countdown
        public event Action<int> CountdownTicked;        // 3, 2, 1
        public event Action Started;
        public event Action<int, int> LapStarted;        // lap, laps
        public event Action<int, int> PlaceChanged;      // old place, new place
        public event Action WentOffTrack;
        public event Action CameBackOnTrack;
        public event Action PitWindowOpened;
        public event Action PitCalled;
        public event Action<RaceResult> Finished;

        // ---------- What the display reads ----------
        /// <summary>The display switches this on when it is ready and off when it is hidden.</summary>
        public bool Running { get; set; }
        /// <summary>True during a screen transition: the car waits, the picture stays.</summary>
        public bool Frozen { get; set; }
        public float Steer { get; set; }
        public int Laps { get; private set; }
        public int Tyre { get; private set; }
        public int Rank { get; private set; }
        public float Distance { get; private set; }
        public float Speed { get; private set; }
        public float TyreLeft => 1 - wear;
        public bool OffTrack { get; private set; }
        public bool HasPitted { get; private set; }
        /// <summary>True once after a pit stop, so the display can greet you.</summary>
        public bool JustPitted { get; set; }
        public bool Driving => Running && countdown <= 0;
        public bool IsRace => kind == SessionKind.Race || kind == SessionKind.Sprint;
        public bool HasPitStop => kind == SessionKind.Race;
        public bool PitOpen => HasPitStop && !HasPitted && Distance > Track.Length * .9f;
        public int CurrentLap => Mathf.Min(Laps, (int)(Distance / Track.Length) + 1);
        public float ShownTime => TimeAt(Mathf.Clamp01(Progress));
        public string Title => SeasonData.Rounds[round].name + "  ·  " + SeasonData.Rounds[round].Sessions[index].name;

        const float PitExitSpeed = 14;

        SessionKind kind;
        int round, index, grid;
        float side, sideSpeed, elapsed, par, wear, pitLoss, countdown, offTimer, rankTimer;
        bool warned;
        List<Field.Entry> rivals, order;

        Team Car => SeasonData.Teams[Mathf.Max(0, GameState.Team)];
        float Progress => Distance / (Track.Length * Laps);

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Builds the circuit a little every frame and reports how far it is, from 0 to 1.</summary>
        public IEnumerator Prepare(int roundIndex, int sessionIndex, Track track, Action<float> progress)
        {
            round = roundIndex;
            index = sessionIndex;
            kind = SeasonData.Rounds[round].Sessions[index].kind;
            Laps = kind == SessionKind.Race ? 3 : kind == SessionKind.Sprint ? 2 : 1;
            yield return world.Build(track, round, progress);
            Restart();
        }

        public void Restart()
        {
            Tyre = GameState.Tyre;
            Distance = Speed = side = sideSpeed = elapsed = wear = pitLoss = offTimer = rankTimer = 0;
            HasPitted = JustPitted = OffTrack = warned = false;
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
            Rank = grid;
            world.ResetCars(Car, Tyre);
            par = world.Track.Par(Laps, !IsRace);
            countdown = IsRace ? 3.2f : 1.2f;
            if (!IsRace) Speed = world.Track.TargetSpeed(0, Track.TopSpeed(Car.speed), Car.grip, 0);
            order = LiveOrder(0);
            world.Move(0, 0, 0, Speed, 1);
            LinedUp?.Invoke();
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f);
            if (!Running || dt <= 0) return;
            if (Frozen) { world.Move(Distance, side, 0, Speed, dt); return; }

            if (countdown > 0)
            {
                int before = Mathf.CeilToInt(countdown);
                countdown -= dt;
                int now = Mathf.CeilToInt(countdown);
                if (IsRace && now != before && now > 0) CountdownTicked?.Invoke(now);
                if (countdown > 0)
                {
                    world.Move(Distance, side, 0, 0, dt);
                    if (IsRace) world.ShowRivals(order, Rank, Distance, side, dt);
                    return;
                }
                Started?.Invoke();
            }
            Drive(dt);
        }

        void Drive(float dt)
        {
            var track = world.Track;
            float steer = Mathf.Clamp(Autopilot ? (track.Line(Distance + 10) - side) * .7f : Steer, -1, 1);

            float grip = Mathf.Clamp01(Car.grip - wear * .25f);
            float line = track.Line(Distance), curve = track.Curve(Distance);
            bool off = Mathf.Abs(side) > Track.HalfWidth + .4f;
            float compound = Tyre == 0 ? 1.02f : Tyre == 1 ? 1.01f : 1;
            float top = Track.TopSpeed(Car.speed) * compound * (1 - .05f * Mathf.Pow(wear, 1.5f));
            float target = track.TargetSpeed(Distance, top, grip, Mathf.Abs(side - line) / Track.HalfWidth) * (off ? .55f : 1);
            Speed = Mathf.MoveTowards(Speed, target, (Speed < target ? 24 : 60) * dt);

            // Corners push the car outwards, so you have to steer into them.
            float push = -curve * Speed * Speed * .075f * (1.3f - .4f * grip);
            sideSpeed = Mathf.Lerp(sideSpeed, steer * 11.5f + push, 1 - Mathf.Exp(-9 * dt));
            side = Mathf.Clamp(side + sideSpeed * dt, -11, 11);

            float before = Distance;
            Distance += Speed * dt;
            elapsed += dt;
            float perLap = Tyre == 0 ? .5f : Tyre == 1 ? .33f : .22f;
            wear = Mathf.Clamp01(wear + Speed * dt / Track.Length * perLap);

            // A short timer, so brushing the edge does not announce the same moment twice.
            offTimer = off ? .6f : Mathf.MoveTowards(offTimer, 0, dt);
            if (off && !OffTrack) { OffTrack = true; WentOffTrack?.Invoke(); }
            else if (OffTrack && offTimer <= 0) { OffTrack = false; CameBackOnTrack?.Invoke(); }

            world.Move(Distance, side, steer, Speed, dt);

            if (Distance >= Track.Length * Laps) { Finish(); return; }
            if ((int)(Distance / Track.Length) != (int)(before / Track.Length)) LapStarted?.Invoke(CurrentLap, Laps);

            if (HasPitStop && !HasPitted)
            {
                if (!warned && PitOpen) { warned = true; PitWindowOpened?.Invoke(); }
                // One stop is required, so the team calls you in if you have not stopped by the last lap.
                if (Distance > Track.Length * 2 - 4) { CallPit(); return; }
            }
            if (!IsRace) return;
            rankTimer -= dt;
            if (rankTimer <= 0)
            {
                rankTimer = .35f;
                int old = Rank;
                order = LiveOrder(Progress);
                Rank = order.FindIndex(e => e.you) + 1;
                if (Rank != old) PlaceChanged?.Invoke(old, Rank);
            }
            world.ShowRivals(order, Rank, Distance, side, dt);
        }

        public void CallPit()
        {
            if (!PitOpen) return;
            HasPitted = true;
            Running = false;
            PitCalled?.Invoke();
        }

        /// <summary>New tyres, and the time lost in the pit stop.</summary>
        public void LeavePit(int newTyre, float seconds)
        {
            Tyre = newTyre;
            wear = 0;
            pitLoss += Mathf.Max(0, seconds - 2) * .0013f;
            // Everyone stops once, so the time spent pulling away from the pits is not held against you.
            float top = Track.TopSpeed(Car.speed);
            elapsed -= (top - PitExitSpeed) * (top - PitExitSpeed) / (48 * top);
            Speed = PitExitSpeed;
            side = sideSpeed = 0;
            JustPitted = true;
            // The order settles while you get back up to speed. Places are counted again after that.
            rankTimer = 3;
            world.SetTyre(newTyre);
        }

        void Finish()
        {
            Running = false;
            float pace = Pace(1);
            int place = 1;
            if (IsRace)
            {
                order = LiveOrder(1);
                Rank = place = order.FindIndex(e => e.you) + 1;
            }
            else foreach (var e in rivals) if (Field.RivalPace(e.id, round, index, 0) < pace) place++;
            Finished?.Invoke(new RaceResult { round = round, index = index, kind = kind, place = place, grid = grid, pace = pace, time = TimeAt(1) });
        }

        /// <summary>How far behind a perfect drive you are, as a share of the whole session. Lower is better.</summary>
        float Pace(float progress) => (elapsed - world.Track.ParAt(progress * Track.Length * Laps)) / par * .12f;

        float TimeAt(float progress) => Field.BaseLap(round) * Laps * (progress + Pace(progress) + pitLoss);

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
    }
}
