using System;
using System.Collections;
using UnityEngine;

namespace GrandPrix
{
    public enum EaseType { Linear, InQuad, OutQuad, OutCubic, InOutCubic, OutBack, OutBounce }

    public static class Ease
    {
        public static float Evaluate(EaseType type, float t)
        {
            t = Mathf.Clamp01(t);
            switch (type)
            {
                case EaseType.InQuad: return t * t;
                case EaseType.OutQuad: return 1 - (1 - t) * (1 - t);
                case EaseType.OutCubic: return 1 - Mathf.Pow(1 - t, 3);
                case EaseType.InOutCubic: return t < .5f ? 4 * t * t * t : 1 - Mathf.Pow(-2 * t + 2, 3) / 2;
                case EaseType.OutBack:
                {
                    const float c = 1.70158f;
                    float u = t - 1;
                    return 1 + (c + 1) * u * u * u + c * u * u;
                }
                case EaseType.OutBounce:
                {
                    const float n = 7.5625f, d = 2.75f;
                    if (t < 1 / d) return n * t * t;
                    if (t < 2 / d) { t -= 1.5f / d; return n * t * t + .75f; }
                    if (t < 2.5f / d) { t -= 2.25f / d; return n * t * t + .9375f; }
                    t -= 2.625f / d;
                    return n * t * t + .984375f;
                }
                default: return t;
            }
        }
    }

    public sealed class TweenHandle
    {
        internal Coroutine routine;
        internal MonoBehaviour runner;

        public void Kill()
        {
            if (routine != null && runner) runner.StopCoroutine(routine);
            routine = null;
        }
    }

    /// <summary>
    /// Small tween helper. Runs on unscaled time so menus still animate while the race is paused.
    /// "owner" is the object being animated: if it is destroyed, the tween stops.
    /// </summary>
    public static class Tween
    {
        class Runner : MonoBehaviour { }

        /// <summary>Accessibility: when true, every tween jumps straight to its end state.</summary>
        public static bool Reduced;

        static Runner runner;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { runner = null; Reduced = false; }

        static Runner Instance
        {
            get
            {
                if (runner) return runner;
                var go = new GameObject("Tween Runner") { hideFlags = HideFlags.HideAndDontSave };
                UnityEngine.Object.DontDestroyOnLoad(go);
                runner = go.AddComponent<Runner>();
                return runner;
            }
        }

        public static TweenHandle Run(UnityEngine.Object owner, float duration, EaseType ease, Action<float> step, Action done = null, float delay = 0)
        {
            var handle = new TweenHandle { runner = Instance };
            if (Reduced) { duration = 0; delay = 0; }
            handle.routine = Instance.StartCoroutine(Play(owner, duration, ease, step, done, delay, handle));
            return handle;
        }

        static IEnumerator Play(UnityEngine.Object owner, float duration, EaseType ease, Action<float> step, Action done, float delay, TweenHandle handle)
        {
            if (owner) step(Ease.Evaluate(ease, 0));
            for (float wait = 0; wait < delay; wait += Time.unscaledDeltaTime) yield return null;
            // A long first frame (scene load) must not swallow the whole tween.
            for (float t = 0; t < duration; t += Mathf.Min(Time.unscaledDeltaTime, .05f))
            {
                if (!owner) yield break;
                step(Ease.Evaluate(ease, t / duration));
                yield return null;
            }
            if (!owner) yield break;
            step(Ease.Evaluate(ease, 1));
            handle.routine = null;
            done?.Invoke();
        }
    }
}
