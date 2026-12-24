using System;
using UnityEngine;

namespace GrandPrix
{
    /// <summary>
    /// An invented toy circuit for each round: a smooth closed loop made from the round number,
    /// so every round has its own shape and it is the same every time you visit.
    /// </summary>
    public class Track
    {
        public const int Count = 480;
        public const float Length = 640, HalfWidth = 7;

        public readonly Vector3[] Points = new Vector3[Count];
        public readonly Vector3[] Rights = new Vector3[Count];
        public readonly float[] Curves = new float[Count];   // positive = right-hand corner
        public readonly float[] Lines = new float[Count];    // racing line, metres right of centre
        const float Step = Length / Count;

        public Track(int round)
        {
            var random = new System.Random(round * 7919 + 17);
            int corners = 9 + random.Next(4);
            var control = new Vector3[corners];
            for (int i = 0; i < corners; i++)
            {
                float a = (i + (float)random.NextDouble() * .45f) * Mathf.PI * 2 / corners;
                float r = 58 + (float)random.NextDouble() * 62;
                control[i] = new Vector3(Mathf.Cos(a) * r * 1.25f, 0, -Mathf.Sin(a) * r);
            }
            var p = new Vector3[Count];
            for (int i = 0; i < Count; i++)
            {
                float t = (float)i / Count * corners;
                int k = (int)t;
                float f = t - k;
                Vector3 a = control[(k + corners - 1) % corners], b = control[k % corners], c = control[(k + 1) % corners], d = control[(k + 2) % corners];
                p[i] = .5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f * f * f);
            }
            // Smooth until no corner is too tight for the road, keeping the lap the same length.
            for (int pass = 0; pass < 400; pass++)
            {
                p = Even(p);
                if (pass > 2 && Sharpest(p) < .046f) break;
                for (int n = 0; n < 6; n++)
                {
                    var q = new Vector3[Count];
                    for (int i = 0; i < Count; i++) q[i] = (p[Wrap(i - 1)] + p[i] * 2 + p[Wrap(i + 1)]) * .25f;
                    p = q;
                }
            }
            p = Even(p);
            for (int i = 0; i < Count; i++)
            {
                Points[i] = p[i];
                Vector3 tangent = (p[Wrap(i + 1)] - p[Wrap(i - 1)]).normalized;
                Rights[i] = Vector3.Cross(Vector3.up, tangent);
            }
            for (int i = 0; i < Count; i++) Curves[i] = Bend(p, i);
            Average(Curves, 4);
            for (int i = 0; i < Count; i++) Lines[i] = Mathf.Clamp(Curves[i] / .036f, -1, 1) * 4.6f;
            Average(Lines, 9);
            Average(Lines, 9);
        }

        static int Wrap(int i) => (i % Count + Count) % Count;

        static float Bend(Vector3[] p, int i)
        {
            Vector3 a = p[i] - p[Wrap(i - 1)], b = p[Wrap(i + 1)] - p[i];
            return Vector3.SignedAngle(a, b, Vector3.up) * Mathf.Deg2Rad / Step;
        }

        static float Sharpest(Vector3[] p)
        {
            float max = 0;
            for (int i = 0; i < Count; i++) max = Mathf.Max(max, Mathf.Abs(Bend(p, i)));
            return max;
        }

        static void Average(float[] v, int radius)
        {
            var q = new float[Count];
            for (int i = 0; i < Count; i++) { float s = 0; for (int k = -radius; k <= radius; k++) s += v[Wrap(i + k)]; q[i] = s / (radius * 2 + 1); }
            Array.Copy(q, v, Count);
        }

        /// <summary>Same shape, points equally spaced, scaled to the fixed lap length and centred.</summary>
        static Vector3[] Even(Vector3[] p)
        {
            float total = 0;
            for (int i = 0; i < Count; i++) total += Vector3.Distance(p[i], p[Wrap(i + 1)]);
            var q = new Vector3[Count];
            float step = total / Count, walked = 0, next = 0;
            int k = 0;
            for (int i = 0; i < Count && k < Count; i++)
            {
                float d = Vector3.Distance(p[i], p[Wrap(i + 1)]);
                while (k < Count && next <= walked + d + 1e-4f)
                {
                    q[k++] = Vector3.Lerp(p[i], p[Wrap(i + 1)], d > 0 ? (next - walked) / d : 0);
                    next += step;
                }
                walked += d;
            }
            while (k < Count) { q[k] = q[k - 1]; k++; }
            Vector3 c = Vector3.zero;
            foreach (var v in q) c += v / Count;
            for (int i = 0; i < Count; i++) q[i] = (q[i] - c) * (Length / total);
            return q;
        }

        static float At(float[] v, float distance)
        {
            float t = Mathf.Repeat(distance, Length) / Step;
            int i = (int)t % Count;
            return Mathf.Lerp(v[i], v[Wrap(i + 1)], t - (int)t);
        }

        public float Curve(float distance) => At(Curves, distance);
        public float Line(float distance) => At(Lines, distance);

        public Vector3 Position(float distance, float side)
        {
            float t = Mathf.Repeat(distance, Length) / Step;
            int i = (int)t % Count, j = Wrap(i + 1);
            float f = t - (int)t;
            return Vector3.Lerp(Points[i], Points[j], f) + Vector3.Lerp(Rights[i], Rights[j], f) * side;
        }

        public Vector3 Forward(float distance)
        {
            float t = Mathf.Repeat(distance, Length) / Step;
            int i = (int)t % Count;
            return Vector3.Cross(Vector3.Lerp(Rights[i], Rights[Wrap(i + 1)], t - (int)t), Vector3.up).normalized;
        }

        /// <summary>Speed the car can hold here. "offLine" is 0 on the racing line and 1 a road-half away from it.</summary>
        public float TargetSpeed(float distance, float top, float grip, float offLine)
        {
            float bend = Mathf.Clamp01(Mathf.Abs(Curve(distance + 6)) / .046f);
            return top * (1 - .40f * bend * (1.2f - .45f * grip)) * (1 - .13f * Mathf.Clamp01(offLine));
        }

        /// <summary>The time a perfect lap takes in the best car on medium tyres.</summary>
        public float Par(int laps, bool flyingStart)
        {
            const float dt = .02f, grip = .93f;
            float top = TopSpeed(.95f) * 1.01f, s = 0, t = 0, v = flyingStart ? TargetSpeed(0, top, grip, 0) : 0;
            parTimes = new float[(int)Length * laps + 1];
            int metre = 0;
            while (s < Length * laps && t < 600)
            {
                while (metre < parTimes.Length && metre <= s) parTimes[metre++] = t;
                float target = TargetSpeed(s, top, grip, 0);
                v = Mathf.MoveTowards(v, target, (v < target ? 24 : 60) * dt);
                s += v * dt;
                t += dt;
            }
            while (metre < parTimes.Length) parTimes[metre++] = t;
            return t;
        }

        float[] parTimes;

        /// <summary>When that perfect lap passes this point, so you are compared fairly even while pulling away from the grid.</summary>
        public float ParAt(float distance)
        {
            float d = Mathf.Clamp(distance, 0, parTimes.Length - 1);
            int i = Mathf.Min((int)d, parTimes.Length - 2);
            return Mathf.Lerp(parTimes[i], parTimes[i + 1], d - i);
        }

        public static float TopSpeed(float teamSpeed) => 54 * (.92f + .085f * teamSpeed);
    }
}
