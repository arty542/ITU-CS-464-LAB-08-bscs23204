using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Section = GrandPrix.EditorTools.ToyMeshes.Section;

namespace GrandPrix.EditorTools
{
    /// <summary>Builds the toy car and its stand from generated meshes, and saves them as normal project assets.</summary>
    public static class ToyCarBuilder
    {
        const string Root = "Assets/GrandPrix";
        const string MeshPath = Root + "/Models/ToyCar.asset";
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

        public static Material[] Paint { get; private set; }

        /// <summary>Call first: makes the folders and clears the old generated meshes.</summary>
        public static void Begin()
        {
            Folder("Models");
            Folder("Materials");
            AssetDatabase.DeleteAsset(MeshPath);
            materials.Clear();
        }

        public static Transform Build(Transform parent)
        {
            var body = Mat("Body", Palette.Hex("D81E1E"), .72f);
            var cover = Mat("Cover", Palette.Hex("D81E1E"), .72f);
            var trim = Mat("Trim", Palette.Hex("1B1D21"), .6f);
            var accent = Mat("Accent", Color.white, .6f);
            var compound = Mat("Compound", Palette.Medium, .3f);
            var rubber = Mat("Rubber", Palette.Rubber, .25f);
            var rim = Mat("Rim", Palette.Hex("C9CED3"), .65f);
            var dark = Mat("Dark plastic", Palette.Hex("1E2024"), .45f);
            var helmet = Mat("Helmet", Palette.Hex("F7F4EC"), .75f);
            Paint = new[] { body, cover, trim, accent, compound };

            var car = new GameObject("Toy Car").transform;
            car.SetParent(parent, false);

            Part(car, "Body", ToyMeshes.Loft("Body", 2.7f,
                new Section(-1.62f, .52f, .10f, .08f), new Section(-1.5f, .52f, .24f, .17f), new Section(-1.05f, .53f, .38f, .28f), new Section(-.5f, .55f, .47f, .32f),
                new Section(.05f, .55f, .47f, .31f), new Section(.55f, .51f, .39f, .27f), new Section(1.05f, .45f, .29f, .21f), new Section(1.5f, .39f, .22f, .15f),
                new Section(1.8f, .35f, .16f, .10f), new Section(1.9f, .34f, .06f, .04f)), body);

            Part(car, "Stripe", ToyMeshes.Loft("Stripe", 3.5f,
                new Section(.62f, .50f, .085f, .275f), new Section(.8f, .483f, .09f, .262f), new Section(1.05f, .45f, .09f, .226f), new Section(1.5f, .39f, .085f, .166f),
                new Section(1.78f, .353f, .07f, .118f)), accent);

            Part(car, "Engine cover", ToyMeshes.Loft("Engine cover", 2.2f,
                new Section(-1.6f, .66f, .03f, .05f), new Section(-1.35f, .72f, .08f, .15f), new Section(-.9f, .82f, .17f, .27f), new Section(-.5f, .93f, .22f, .32f),
                new Section(-.3f, .98f, .22f, .29f), new Section(-.22f, 1f, .17f, .22f)), cover);
            Ellipsoid(car, "Air intake", new Vector3(0, 1.04f, -.235f), new Vector3(.25f, .28f, .08f), dark);

            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? " L" : " R";
                Part(car, "Sidepod" + tag, ToyMeshes.Loft("Sidepod" + tag, 2.8f,
                    new Section(-1.2f, .40f, .05f, .05f, side * .34f), new Section(-1.0f, .42f, .16f, .15f, side * .40f), new Section(-.6f, .45f, .25f, .24f, side * .50f),
                    new Section(-.15f, .47f, .28f, .26f, side * .54f), new Section(.12f, .47f, .26f, .24f, side * .54f), new Section(.2f, .47f, .2f, .18f, side * .54f)), cover);
                Ellipsoid(car, "Radiator" + tag, new Vector3(side * .54f, .47f, .195f), new Vector3(.32f, .27f, .06f), dark);

                Part(car, "Front endplate" + tag, ToyMeshes.RoundedBox("Front endplate" + tag, new Vector3(.09f, .30f, .56f), .04f), accent, new Vector3(side * .93f, .30f, 1.72f));
                Part(car, "Rear endplate" + tag, ToyMeshes.RoundedBox("Rear endplate" + tag, new Vector3(.09f, .52f, .60f), .04f), trim, new Vector3(side * .70f, 1.02f, -1.62f));
                Part(car, "Wing support" + tag, ToyMeshes.RoundedBox("Wing support" + tag, new Vector3(.07f, .55f, .16f), .03f), dark, new Vector3(side * .16f, .84f, -1.56f));
                Part(car, "Mirror arm" + tag, ToyMeshes.Tube("Mirror arm" + tag, .022f, new Vector3(side * .36f, .78f, .36f), new Vector3(side * .52f, .87f, .37f)), dark);
                Part(car, "Mirror" + tag, ToyMeshes.RoundedBox("Mirror" + tag, new Vector3(.19f, .10f, .09f), .04f), body, new Vector3(side * .58f, .90f, .37f));

                Wheel(car, "Front wheel" + tag, side, 1.08f, .45f, .42f, rubber, compound, rim, accent);
                Wheel(car, "Rear wheel" + tag, side, -1.12f, .49f, .52f, rubber, compound, rim, accent);
                foreach (float z in new[] { 1.08f, -1.12f })
                    for (int k = -1; k <= 1; k += 2)
                        Part(car, "Suspension" + tag + (z > 0 ? " F" : " R") + (k > 0 ? "1" : "2"), ToyMeshes.Tube("Suspension" + tag + z + k, .03f,
                            new Vector3(side * .2f, .5f, z + k * .2f), new Vector3(side * .82f, .47f, z + k * .05f)), dark);
            }

            Part(car, "Floor", ToyMeshes.RoundedBox("Floor", new Vector3(1.5f, .09f, 2.3f), .04f), dark, new Vector3(0, .2f, -.12f));
            Part(car, "Front wing", ToyMeshes.RoundedBox("Front wing", new Vector3(1.86f, .08f, .44f), .038f), trim, new Vector3(0, .21f, 1.76f));
            Part(car, "Front flap", ToyMeshes.RoundedBox("Front flap", new Vector3(1.78f, .07f, .2f), .034f), body, new Vector3(0, .31f, 1.6f), new Vector3(-14, 0, 0));
            Part(car, "Rear wing", ToyMeshes.RoundedBox("Rear wing", new Vector3(1.4f, .09f, .42f), .042f), body, new Vector3(0, 1.17f, -1.66f), new Vector3(-6, 0, 0));
            Part(car, "Rear flap", ToyMeshes.RoundedBox("Rear flap", new Vector3(1.4f, .08f, .2f), .038f), trim, new Vector3(0, 1.27f, -1.84f), new Vector3(-24, 0, 0));

            Ellipsoid(car, "Cockpit", new Vector3(0, .83f, .2f), new Vector3(.56f, .16f, .86f), dark);
            Ellipsoid(car, "Helmet", new Vector3(0, .99f, .1f), new Vector3(.44f, .44f, .47f), helmet);
            Ellipsoid(car, "Visor", new Vector3(0, 1.0f, .19f), new Vector3(.40f, .16f, .34f), dark);
            Ellipsoid(car, "Helmet stripe", new Vector3(0, 1.0f, .085f), new Vector3(.12f, .445f, .475f), accent);
            Part(car, "Halo", ToyMeshes.Tube("Halo", .045f,
                new Vector3(-.33f, .82f, -.2f), new Vector3(-.36f, 1.07f, -.06f), new Vector3(-.33f, 1.17f, .22f), new Vector3(-.19f, 1.17f, .5f), new Vector3(0, 1.16f, .58f),
                new Vector3(.19f, 1.17f, .5f), new Vector3(.33f, 1.17f, .22f), new Vector3(.36f, 1.07f, -.06f), new Vector3(.33f, .82f, -.2f)), dark);
            Part(car, "Halo pillar", ToyMeshes.Tube("Halo pillar", .04f, new Vector3(0, 1.16f, .58f), new Vector3(0, .98f, .7f), new Vector3(0, .74f, .8f)), dark);
            return car;
        }

        public static void BuildStand(Transform parent)
        {
            var top = Mat("Stand top", Palette.White, .35f);
            var side = Mat("Stand side", Palette.Tan, .3f);
            var ink = Mat("Stand line", Palette.Ink, .2f);
            Part(parent, "Stand base", ToyMeshes.Lathe("Stand base", ToyMeshes.RoundedDisc(2.24f, .24f, .10f)), side, new Vector3(0, -.30f, 0));
            Part(parent, "Stand groove", ToyMeshes.Lathe("Stand groove", ToyMeshes.RoundedDisc(2.17f, .10f, .03f)), ink, new Vector3(0, -.18f, 0));
            Part(parent, "Stand top", ToyMeshes.Lathe("Stand top", ToyMeshes.RoundedDisc(2.2f, .16f, .07f)), top, new Vector3(0, -.09f, 0));
        }

        static void Wheel(Transform car, string name, int side, float z, float radius, float width, Material rubber, Material compound, Material rim, Material accent)
        {
            var wheel = new GameObject(name).transform;
            wheel.SetParent(car, false);
            wheel.localPosition = new Vector3(side * .88f, radius, z);
            // Lathe meshes spin around Y, so turn that axis to point out of the car.
            wheel.localRotation = Quaternion.Euler(0, 0, side > 0 ? -90 : 90);
            float face = width * .5f;
            Part(wheel, "Tyre", ToyMeshes.Lathe(name + " tyre", ToyMeshes.RoundedDisc(radius, width, .11f)), rubber);
            Part(wheel, "Compound ring", ToyMeshes.Torus(name + " ring", radius * .74f, .032f, .6f), compound, new Vector3(0, face, 0));
            Part(wheel, "Rim", ToyMeshes.Lathe(name + " rim", ToyMeshes.RoundedDisc(radius * .55f, .05f, .02f)), rim, new Vector3(0, face, 0));
            Part(wheel, "Hub", ToyMeshes.Lathe(name + " hub", ToyMeshes.RoundedDisc(radius * .2f, .09f, .03f)), accent, new Vector3(0, face + .01f, 0));
        }

        static void Ellipsoid(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
        }

        static void Part(Transform parent, string name, Mesh mesh, Material material, Vector3 position = default, Vector3 euler = default)
        {
            if (AssetDatabase.LoadMainAssetAtPath(MeshPath) == null) AssetDatabase.CreateAsset(mesh, MeshPath);
            else AssetDatabase.AddObjectToAsset(mesh, MeshPath);
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localEulerAngles = euler;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        static Material Mat(string name, Color color, float smoothness)
        {
            if (materials.TryGetValue(name, out var cached)) return cached;
            string path = Root + "/Materials/Toy " + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Metallic", 0);
            m.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(m);
            materials[name] = m;
            return m;
        }

        static void Folder(string name)
        {
            if (!AssetDatabase.IsValidFolder(Root + "/" + name)) AssetDatabase.CreateFolder(Root, name);
        }
    }
}
