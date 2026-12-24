using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GrandPrix
{
    /// <summary>
    /// Shown between the menus and every drive. Loads the Race scene in the background, then builds the circuit.
    /// The bar shows both parts of that work and never runs ahead of it. The race starts only when it reaches 100%.
    /// </summary>
    public class LoadingScreen : GameScreen
    {
        public const string RaceScene = "Race";

        public Text title, subtitle, status, percent, tip;
        public RectTransform fill;
        public TrackMap map;

        /// <summary>Opening the scene file fills the first part of the bar, building the circuit fills the rest.</summary>
        const float SceneShare = .4f;
        /// <summary>The bar moves at most this fast, so it can be read even when loading is very quick.</summary>
        const float BarSpeed = .85f;

        static readonly string[] Tips =
        {
            "Stay on the green line. It is the fastest way round.",
            "Leaving the track costs speed. Steer into the corner early.",
            "Soft tyres are quick but wear out. Hard tyres last."
        };

        static readonly string[] RaceTips =
        {
            "You must stop once and change to a different tyre.",
            "Stop the marker in the middle for a fast pit stop."
        };

        int round, index;
        float done, shown;

        protected override void Setup() { }

        public void Prepare(int roundIndex, int sessionIndex)
        {
            round = roundIndex;
            index = sessionIndex;
        }

        public override void Enter()
        {
            title.text = SeasonData.Rounds[round].name;
            subtitle.text = SeasonData.Rounds[round].Sessions[index].name;
            var tips = SeasonData.Rounds[round].Sessions[index].kind == SessionKind.Race ? RaceTips : Tips;
            tip.text = tips[(round + index) % tips.Length];
            done = shown = 0;
            Refresh();
            StartCoroutine(Load());
        }

        IEnumerator Load()
        {
            var track = new Track(round);
            map.Show(track);
            while (Manager.Busy) yield return null;

            var load = SceneManager.LoadSceneAsync(RaceScene, LoadSceneMode.Additive);
            if (load == null) { Fail(); yield break; }
            // Unity reports 0 to 0.9 while it reads the scene, then waits for permission to switch it on.
            load.allowSceneActivation = false;
            while (load.progress < .9f)
            {
                done = load.progress / .9f * SceneShare;
                yield return null;
            }
            load.allowSceneActivation = true;
            while (!load.isDone) yield return null;
            done = SceneShare;

            var race = RaceSession.Instance;
            if (!race) { Fail(); yield break; }
            Manager.SetRace(race);
            yield return race.Prepare(round, index, track, p => done = SceneShare + (1 - SceneShare) * p);
            done = 1;

            while (shown < 1) yield return null;
            yield return new WaitForSecondsRealtime(.25f);
            Manager.Go(Manager.drive, true);
        }

        void Fail()
        {
            Debug.LogError("The Race scene is missing from the Build Settings scene list.");
            Manager.Toast("The track could not be loaded");
            Manager.Go(Manager.weekend, false);
        }

        void Update()
        {
            shown = Mathf.MoveTowards(shown, done, BarSpeed * Time.unscaledDeltaTime);
            Refresh();
        }

        void Refresh()
        {
            fill.anchorMax = new Vector2(Mathf.Max(.05f, shown), 1);
            percent.text = Mathf.FloorToInt(shown * 100 + .001f) + "%";
            status.text = shown >= 1 ? "Ready" : shown < SceneShare ? "Loading the race" : "Building the circuit";
            map.SetProgress(shown * Track.Length * .999f);
        }

        /// <summary>There is nothing to go back to until loading is finished. Pause is available as soon as you drive.</summary>
        public override void Back() { }
    }
}
