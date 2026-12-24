using System.Collections.Generic;
using UnityEngine;

namespace GrandPrix
{
    /// <summary>Builds the 3D circuit for a round and moves the cars and the camera on it.</summary>
    public class TrackWorld : MonoBehaviour
    {
        public GameObject carPrefab;
        public Camera view;
        public CarStage stage;

        public Track Track { get; private set; }

        readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
        readonly Dictionary<int, Rival> rivals = new Dictionary<int, Rival>();
        GameObject scenery;
        Transform player;
        CarPaint playerPaint;
        int builtRound = -1;
        float lean, cameraSide;

        class Rival { public Transform car; public CarPaint paint; public float gap, side; }

        public void Show(bool on)
        {
            gameObject.SetActive(on);
            // The main camera only films the track. In menus it just clears the screen.
            view.cullingMask = on ? 1 : 0;
            view.fieldOfView = 58;
            view.farClipPlane = 420;
        }

        public void Prepare(int round, Team team, int tyre)
        {
            if (builtRound != round)
            {
                builtRound = round;
                Track = new Track(round);
                if (scenery) Destroy(scenery);
                BuildScenery(round);
            }
            if (!player)
            {
                player = NewCar("Player car", out playerPaint);
            }
            playerPaint.Set(team);
            playerPaint.SetTyre(tyre);
            foreach (var r in rivals.Values) Destroy(r.car.gameObject);
            rivals.Clear();
            lean = 0;
            cameraSide = 0;
        }

        public void SetTyre(int tyre) => playerPaint.SetTyre(tyre);

        Transform NewCar(string name, out CarPaint paint)
        {
            var go = Instantiate(carPrefab, transform);
            go.name = name;
            go.transform.localScale = Vector3.one * 1.15f;
            paint = go.AddComponent<CarPaint>();
            paint.Init(stage.paint);
            return go.transform;
        }

        public void Move(float distance, float side, float steer, float speed, float dt)
        {
            Vector3 at = Track.Position(distance, side), forward = Track.Forward(distance);
            lean = Mathf.Lerp(lean, steer, 1 - Mathf.Exp(-10 * dt));
            player.localPosition = at + Vector3.up * .02f;
            player.localRotation = Quaternion.LookRotation(forward) * Quaternion.Euler(0, lean * 9, -lean * 2.5f);

            cameraSide = Mathf.Lerp(cameraSide, side * .72f, 1 - Mathf.Exp(-6 * dt));
            // Halfway between following the road and following the car, so the car stays clear of the steering buttons in corners.
            Vector3 centre = Track.Position(distance, cameraSide);
            Vector3 eye = Vector3.Lerp(Track.Position(distance - 9.5f, cameraSide), centre - forward * 9.5f, .5f) + Vector3.up * 5.4f;
            Vector3 look = Vector3.Lerp(Track.Position(distance + 13, cameraSide * .8f), centre + forward * 13, .5f) + Vector3.up * .4f;
            view.transform.position = transform.TransformPoint(eye);
            view.transform.rotation = Quaternion.LookRotation(transform.TransformDirection(look - eye));
        }

        /// <summary>
        /// Shows the cars around you. A car one place ahead sits about 14 metres up the road,
        /// so gaining a place looks like driving past it.
        /// </summary>
        public void ShowRivals(List<Field.Entry> order, int rank, float distance, float side, float dt)
        {
            var seen = new HashSet<int>();
            for (int i = Mathf.Max(0, rank - 3); i < Mathf.Min(order.Count, rank + 1); i++)
            {
                var e = order[i];
                if (e.you) continue;
                float wanted = (rank - 1 - i) * 14;
                seen.Add(e.id);
                if (!rivals.TryGetValue(e.id, out var r))
                {
                    r = new Rival { gap = wanted + (wanted > 0 ? 45 : -30), side = e.id % 3 - 1 };
                    r.car = NewCar(e.name, out r.paint);
                    r.paint.Set(e.color, e.color, Palette.Rubber, Palette.White);
                    r.paint.SetTyre(e.id % 3);
                    rivals.Add(e.id, r);
                }
                r.gap = Mathf.MoveTowards(r.gap, wanted, dt * (6 + Mathf.Abs(wanted - r.gap)));
            }
            var gone = new List<int>();
            foreach (var pair in rivals)
            {
                var r = pair.Value;
                if (!seen.Contains(pair.Key))
                {
                    r.gap += dt * (r.gap >= 0 ? 26 : -26);
                    if (Mathf.Abs(r.gap) > 75) { gone.Add(pair.Key); continue; }
                }
                float s = distance + r.gap, target = Track.Line(s) * .5f + r.side * 2.6f;
                if (Mathf.Abs(r.gap) < 9)
                {
                    // Leave room: never drive through the player.
                    float away = target >= side ? 1 : -1;
                    if (Mathf.Abs(side + away * 3.6f) > 6.2f) away = -away;
                    target = side + away * 3.6f;
                }
                r.side = Mathf.Lerp(r.side, (target - Track.Line(s) * .5f) / 2.6f, 1 - Mathf.Exp(-3 * dt));
                float lateral = Track.Line(s) * .5f + r.side * 2.6f;
                r.car.localPosition = Track.Position(s, lateral) + Vector3.up * .02f;
                r.car.localRotation = Quaternion.LookRotation(Track.Forward(s));
            }
            foreach (int id in gone) { Destroy(rivals[id].car.gameObject); rivals.Remove(id); }
        }

        // ---------- Scenery ----------

        Material Mat(Color color)
        {
            if (materials.TryGetValue(color, out var m)) return m;
            m = new Material(stage.paint[0]);
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", .15f);
            materials[color] = m;
            return m;
        }

        void BuildScenery(int round)
        {
            scenery = new GameObject("Circuit");
            scenery.transform.SetParent(transform, false);
            Color sand = Palette.Hex("EBD9B6"), road = Palette.Hex("4A4644");

            Box("Ground", new Vector3(0, -.6f, 0), new Vector3(900, 1, 900), sand);
            Strip("Road", -Track.HalfWidth, Track.HalfWidth, .02f, road, i => true);
            Strip("Edge left", -Track.HalfWidth + .25f, -Track.HalfWidth + .7f, .04f, Palette.White, i => true);
            Strip("Edge right", Track.HalfWidth - .7f, Track.HalfWidth - .25f, .04f, Palette.White, i => true);
            for (int side = -1; side <= 1; side += 2)
            {
                float a = side < 0 ? -Track.HalfWidth - 1.5f : Track.HalfWidth, b = a + 1.5f;
                Strip("Kerb red", a, b, .05f, Palette.Crimson, i => i / 4 % 2 == 0);
                Strip("Kerb white", a, b, .05f, Palette.White, i => i / 4 % 2 == 1);
            }
            Ribbon("Racing line", .55f, .05f, Palette.Hex("7FD1C4"), i => i % 5 < 3);

            // Start line and gantry.
            for (int c = 0; c < 14; c++)
                for (int row = 0; row < 2; row++)
                    Place("Start line", 1.5f + row, -6.5f + c, .035f, new Vector3(1, .04f, 1), (c + row) % 2 == 0 ? Palette.White : Palette.Ink);
            Place("Gantry left", 3, -10, 3.5f, new Vector3(.7f, 7, .7f), Palette.Ink);
            Place("Gantry right", 3, 10, 3.5f, new Vector3(.7f, 7, .7f), Palette.Ink);
            Place("Gantry beam", 3, 0, 7.2f, new Vector3(21, 1.8f, .9f), Palette.Crimson);

            var random = new System.Random(round * 31 + 5);
            int made = 0;
            for (int attempt = 0; attempt < 700 && made < 120; attempt++)
            {
                float s = (float)random.NextDouble() * Track.Length, side = (random.Next(2) == 0 ? -1 : 1) * (13 + (float)random.NextDouble() * 38);
                Vector3 at = Track.Position(s, side);
                bool clear = true;
                for (int i = 0; i < Track.Count && clear; i += 4) clear = (Track.Points[i] - at).sqrMagnitude > 12 * 12;
                if (!clear) continue;
                made++;
                if (made % 9 == 0) Stand(at, Track.Forward(s), side);
                else Tree(at, 1 + (float)random.NextDouble() * .9f, random.Next(3));
            }
        }

        void Tree(Vector3 at, float size, int kind)
        {
            Color leaf = kind == 0 ? Palette.Hex("0B6E6D") : kind == 1 ? Palette.Hex("128A7E") : Palette.Hex("F2B441");
            Shape("Trunk", PrimitiveType.Cylinder, at + Vector3.up * size * .6f, new Vector3(.5f, .6f, .5f) * size, Palette.Tan);
            Shape("Leaves", PrimitiveType.Sphere, at + Vector3.up * size * 2.3f, new Vector3(2.5f, 2.8f, 2.5f) * size, leaf);
        }

        void Stand(Vector3 at, Vector3 forward, float side)
        {
            var turn = Quaternion.LookRotation(forward);
            float away = Mathf.Sign(side);
            for (int step = 0; step < 3; step++)
            {
                var go = Shape("Grandstand", PrimitiveType.Cube, at + turn * new Vector3(away * step * 1.8f, .8f + step * .8f, 0), new Vector3(1.8f, 1.6f + step * 1.6f, 13), step % 2 == 0 ? Palette.Crimson : Palette.White);
                go.transform.localRotation = turn;
            }
        }

        void Place(string name, float distance, float side, float height, Vector3 size, Color color)
        {
            var go = Shape(name, PrimitiveType.Cube, Track.Position(distance, side) + Vector3.up * height, size, color);
            go.transform.localRotation = Quaternion.LookRotation(Track.Forward(distance));
        }

        void Box(string name, Vector3 at, Vector3 size, Color color) => Shape(name, PrimitiveType.Cube, at, size, color);

        GameObject Shape(string name, PrimitiveType type, Vector3 at, Vector3 size, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(scenery.transform, false);
            go.transform.localPosition = at;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = Mat(color);
            return go;
        }

        void Strip(string name, float from, float to, float height, Color color, System.Func<int, bool> use) => Surface(name, height, color, use, i => from, i => to);
        void Ribbon(string name, float width, float height, Color color, System.Func<int, bool> use) => Surface(name, height, color, use, i => Track.Lines[i] - width / 2, i => Track.Lines[i] + width / 2);

        void Surface(string name, float height, Color color, System.Func<int, bool> use, System.Func<int, float> from, System.Func<int, float> to)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i < Track.Count; i++)
            {
                if (!use(i)) continue;
                int j = (i + 1) % Track.Count, start = v.Count;
                v.Add(Track.Points[i] + Track.Rights[i] * from(i) + Vector3.up * height);
                v.Add(Track.Points[i] + Track.Rights[i] * to(i) + Vector3.up * height);
                v.Add(Track.Points[j] + Track.Rights[j] * from(j) + Vector3.up * height);
                v.Add(Track.Points[j] + Track.Rights[j] * to(j) + Vector3.up * height);
                for (int k = 0; k < 4; k++) n.Add(Vector3.up);
                t.AddRange(new[] { start, start + 2, start + 1, start + 1, start + 2, start + 3 });
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(scenery.transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = Mat(color);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
