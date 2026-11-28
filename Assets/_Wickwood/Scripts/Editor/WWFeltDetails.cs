// Wickwood - needle-felted miniature details: felt animal friends, a log seat, fallen leaves, pinecones, mossy stones.
using UnityEditor;
using UnityEngine;
using G = Wickwood.EditorTools.WWMeshGen;

namespace Wickwood.EditorTools
{
    public static class WWFeltDetails
    {
        static string M => WWPaths.Models + "/Felt";
        static string P => WWPaths.Prefabs + "/Felt/";
        static Material Animal => WWMat.Get("M_Palette_Animal");
        static Material Static => WWMat.Get("M_Palette");

        public static void BuildAll()
        {
            Bear("Felt_Bear_Tan", "bear_tan", "flower_yellow", 1);
            Bear("Felt_Bear_Brown", "bear_brown", "flower_blue", 2);
            Fox();
            Bunny();
            Log();
            for (int i = 0; i < 4; i++) Leaves(i);
            Pinecone();
            MossyStone("Mossy_Stone_A", 1, 1f);
            MossyStone("Mossy_Stone_B", 2, 0.7f);
            AssetDatabase.SaveAssets();
        }

        static Matrix4x4 T(Vector3 p, Vector3 e, Vector3 s) => Matrix4x4.TRS(p, Quaternion.Euler(e), s);

        // ---------------------------------------------------------------- teddy bear (sitting, faces -Z)
        static void Bear(string name, string fur, string scarf, int seed)
        {
            var md = new WWModel { palette = Animal };
            var ball = G.Blob(seed, 3, 0.03f, 2f);
            md.Add(ball, new Vector3(0, 0.34f, 0), Vector3.zero, new Vector3(0.30f, 0.34f, 0.27f), fur);           // body
            md.Add(G.Icosphere(3), new Vector3(0, 0.32f, -0.2f), Vector3.zero, new Vector3(0.19f, 0.23f, 0.09f), "bear_belly");
            md.Add(ball, new Vector3(0, 0.80f, -0.02f), Vector3.zero, new Vector3(0.25f, 0.23f, 0.23f), fur);      // head
            md.Add(G.Icosphere(3), new Vector3(0, 0.74f, -0.2f), Vector3.zero, new Vector3(0.11f, 0.08f, 0.08f), "bear_belly"); // muzzle
            var dot = G.Icosphere(2);
            md.Add(dot, new Vector3(0, 0.77f, -0.28f), Vector3.zero, new Vector3(0.035f, 0.025f, 0.025f), "ink", false);   // nose
            md.Add(dot, new Vector3(-0.08f, 0.85f, -0.2f), Vector3.zero, new Vector3(0.022f, 0.028f, 0.015f), "ink", false);
            md.Add(dot, new Vector3(0.08f, 0.85f, -0.2f), Vector3.zero, new Vector3(0.022f, 0.028f, 0.015f), "ink", false);
            md.Add(dot, new Vector3(-0.15f, 0.76f, -0.17f), Vector3.zero, new Vector3(0.04f, 0.025f, 0.015f), "cheek", false);
            md.Add(dot, new Vector3(0.15f, 0.76f, -0.17f), Vector3.zero, new Vector3(0.04f, 0.025f, 0.015f), "cheek", false);
            foreach (float sx in new[] { -1f, 1f })
            {
                md.Add(ball, new Vector3(sx * 0.17f, 1.0f, 0f), Vector3.zero, new Vector3(0.08f, 0.08f, 0.05f), fur);          // ear
                md.Add(dot, new Vector3(sx * 0.17f, 0.99f, -0.04f), Vector3.zero, new Vector3(0.045f, 0.045f, 0.02f), "bear_belly", false);
                md.Add(G.Tube(G.Curve(new[] { new Vector3(sx * 0.22f, 0.52f, -0.05f), new Vector3(sx * 0.25f, 0.38f, -0.15f), new Vector3(sx * 0.16f, 0.3f, -0.24f) }, 3), new[] { 0.08f, 0.075f, 0.07f, 0.07f, 0.07f, 0.07f, 0.065f }, 8, true, true), Vector3.zero, Vector3.zero, Vector3.one, fur); // arm
                md.Add(ball, new Vector3(sx * 0.14f, 0.1f, -0.22f), new Vector3(0, 0, 0), new Vector3(0.1f, 0.09f, 0.15f), fur); // leg
                md.Add(dot, new Vector3(sx * 0.14f, 0.1f, -0.36f), Vector3.zero, new Vector3(0.06f, 0.06f, 0.02f), "bear_belly", false); // paw pad
            }
            // knitted scarf with a hanging end
            md.Add(G.Torus(0.17f, 0.05f, 20, 8), new Vector3(0, 0.6f, -0.02f), new Vector3(90, 0, 0), new Vector3(1f, 1f, 1f), scarf);
            md.Add(G.Tube(new[] { new Vector3(0.1f, 0.58f, -0.17f), new Vector3(0.14f, 0.46f, -0.22f), new Vector3(0.15f, 0.36f, -0.23f) }, new[] { 0.045f, 0.042f, 0.04f }, 6), Vector3.zero, Vector3.zero, Vector3.one, scarf);
            Save(md.Build(name, M), name);
        }

        static void Fox()
        {
            var md = new WWModel { palette = Animal };
            var ball = G.Blob(9, 3, 0.03f, 2f);
            md.Add(ball, new Vector3(0, 0.3f, 0.02f), Vector3.zero, new Vector3(0.2f, 0.3f, 0.22f), "fox_orange");
            md.Add(G.Icosphere(3), new Vector3(0, 0.32f, -0.15f), Vector3.zero, new Vector3(0.12f, 0.2f, 0.08f), "white");
            md.Add(ball, new Vector3(0, 0.66f, -0.02f), Vector3.zero, new Vector3(0.19f, 0.17f, 0.17f), "fox_orange");
            md.Add(G.Cone(0.09f, 0.18f, 10), new Vector3(0, 0.62f, -0.12f), new Vector3(-90, 0, 0), new Vector3(1f, 1f, 0.8f), "white");
            var dot = G.Icosphere(2);
            md.Add(dot, new Vector3(0, 0.62f, -0.31f), Vector3.zero, Vector3.one * 0.025f, "ink", false);
            md.Add(dot, new Vector3(-0.07f, 0.71f, -0.15f), Vector3.zero, new Vector3(0.018f, 0.024f, 0.012f), "ink", false);
            md.Add(dot, new Vector3(0.07f, 0.71f, -0.15f), Vector3.zero, new Vector3(0.018f, 0.024f, 0.012f), "ink", false);
            foreach (float sx in new[] { -1f, 1f })
            {
                md.Add(G.Cone(0.07f, 0.17f, 8), new Vector3(sx * 0.1f, 0.78f, 0f), new Vector3(0, 0, -sx * 12), new Vector3(1, 1, 0.55f), "fox_orange");
                md.Add(G.Cone(0.04f, 0.1f, 6), new Vector3(sx * 0.1f, 0.8f, -0.025f), new Vector3(0, 0, -sx * 12), new Vector3(1, 1, 0.4f), "white", false);
                md.Add(ball, new Vector3(sx * 0.09f, 0.07f, -0.14f), Vector3.zero, new Vector3(0.06f, 0.07f, 0.09f), "trunk_dark");
            }
            var tail = G.Curve(new[] { new Vector3(0, 0.12f, 0.18f), new Vector3(0.15f, 0.2f, 0.35f), new Vector3(0.3f, 0.45f, 0.38f), new Vector3(0.35f, 0.68f, 0.3f) }, 4);
            var tr = new float[tail.Length]; for (int i = 0; i < tr.Length; i++) { float t = i / (float)(tr.Length - 1); tr[i] = Mathf.Lerp(0.06f, 0.13f, Mathf.Sin(t * Mathf.PI * 0.8f)); }
            md.Add(G.Tube(tail, tr, 10, true, false), Vector3.zero, Vector3.zero, Vector3.one, "fox_orange");
            md.Add(G.Icosphere(3), tail[tail.Length - 1], Vector3.zero, new Vector3(0.1f, 0.12f, 0.1f), "white");
            Save(md.Build("Felt_Fox", M), "Felt_Fox");
        }

        static void Bunny()
        {
            var md = new WWModel { palette = Animal };
            var ball = G.Blob(21, 3, 0.03f, 2f);
            md.Add(ball, new Vector3(0, 0.24f, 0), Vector3.zero, new Vector3(0.2f, 0.24f, 0.2f), "cream");
            md.Add(ball, new Vector3(0, 0.56f, -0.02f), Vector3.zero, new Vector3(0.17f, 0.16f, 0.16f), "cream");
            var dot = G.Icosphere(2);
            md.Add(dot, new Vector3(0, 0.53f, -0.17f), Vector3.zero, Vector3.one * 0.022f, "nose_pink", false);
            foreach (float sx in new[] { -1f, 1f })
            {
                md.Add(dot, new Vector3(sx * 0.07f, 0.6f, -0.14f), Vector3.zero, new Vector3(0.018f, 0.024f, 0.012f), "ink", false);
                md.Add(dot, new Vector3(sx * 0.11f, 0.52f, -0.12f), Vector3.zero, new Vector3(0.035f, 0.02f, 0.012f), "cheek", false);
                md.Add(ball, new Vector3(sx * 0.07f, 0.84f, 0.02f), new Vector3(0, 0, sx * -8), new Vector3(0.055f, 0.17f, 0.04f), "cream");
                md.Add(dot, new Vector3(sx * 0.07f, 0.84f, -0.015f), new Vector3(0, 0, sx * -8), new Vector3(0.03f, 0.12f, 0.01f), "nose_pink", false);
                md.Add(ball, new Vector3(sx * 0.1f, 0.06f, -0.12f), Vector3.zero, new Vector3(0.06f, 0.05f, 0.1f), "cream");
            }
            md.Add(G.Icosphere(2), new Vector3(0, 0.18f, 0.2f), Vector3.zero, Vector3.one * 0.07f, "white");
            Save(md.Build("Felt_Bunny", M), "Felt_Bunny");
        }

        static void Log()
        {
            var md = new WWModel { palette = Animal };
            md.Add(G.Cylinder(0.32f, 0.32f, 2.2f, 18, false), new Vector3(-1.1f, 0.3f, 0), new Vector3(0, 0, -90), Vector3.one, "trunk");
            foreach (float x in new[] { -1.1f, 1.1f })
            {
                md.Add(G.Disc(0.32f, 18), new Vector3(x, 0.3f, 0), new Vector3(0, 0, x < 0 ? 90 : -90), Vector3.one, "wood_light", false);
                for (int r = 1; r < 4; r++) md.Add(G.Torus(r * 0.075f, 0.008f, 18, 3), new Vector3(x + (x < 0 ? -0.005f : 0.005f), 0.3f, 0), new Vector3(0, 90, 0), Vector3.one, "wood", false);
            }
            md.Add(G.Tube(new[] { new Vector3(0.3f, 0.5f, -0.1f), new Vector3(0.4f, 0.75f, -0.2f), new Vector3(0.5f, 0.85f, -0.15f) }, new[] { 0.07f, 0.05f, 0.03f }, 6), Vector3.zero, Vector3.zero, Vector3.one, "trunk");
            md.Add(G.Blob(4, 2, 0.15f, 2f), new Vector3(0.5f, 0.88f, -0.15f), Vector3.zero, new Vector3(0.12f, 0.06f, 0.08f), "leaf_green2");
            for (int i = 0; i < 4; i++) md.Add(G.Blob(30 + i, 2, 0.2f, 2f), new Vector3(-0.8f + i * 0.5f, 0.6f, 0.08f), Vector3.zero, new Vector3(0.18f, 0.06f, 0.14f), "moss");
            md.Add(G.Icosphere(2), new Vector3(-0.6f, 0.08f, -0.36f), Vector3.zero, Vector3.one * 0.06f, "flower_pink");
            md.Add(G.Icosphere(2), new Vector3(0.7f, 0.08f, -0.38f), Vector3.zero, Vector3.one * 0.05f, "flower_yellow");
            var go = md.Build("Felt_Log", M);
            var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.3f, 0); bc.size = new Vector3(2.2f, 0.6f, 0.62f);
            Save(go, "Felt_Log");
        }

        static void Leaves(int v)
        {
            string[][] sets = { new[] { "leaf_autumn", "leaf_gold", "leaf_brown" }, new[] { "leaf_gold", "blossom_rose", "leaf_autumn" }, new[] { "leaf_brown", "leaf_autumn", "leaf_olive" }, new[] { "blossom_pink", "blossom_light", "leaf_gold" } };
            var r = new System.Random(300 + v); float R() => (float)r.NextDouble();
            var md = new WWModel { palette = Static };
            var leaf = G.Blob(70 + v, 2, 0.06f, 1.5f);
            for (int i = 0; i < 3 + v % 2; i++)
            {
                float a = R() * 360f; var p = new Vector3((R() - 0.5f) * 0.35f, 0.012f + i * 0.004f, (R() - 0.5f) * 0.35f);
                md.Add(leaf, p, new Vector3(R() * 10 - 5, a, R() * 10 - 5), new Vector3(0.06f, 0.012f, 0.1f), sets[v][i % 3], false);
                md.Add(G.Box(new Vector3(0.006f, 0.004f, 0.16f)), p + Vector3.up * 0.01f, new Vector3(0, a, 0), Vector3.one, "leaf_brown", false);
            }
            Save(md.Build("Leaves_Fallen_" + "ABCD"[v], M), "Leaves_Fallen_" + "ABCD"[v]);
        }

        static void Pinecone()
        {
            var md = new WWModel { palette = Static };
            var scale = G.Blob(5, 1, 0.05f, 1f);
            for (int ring = 0; ring < 6; ring++)
            {
                float y = 0.04f + ring * 0.035f, rad = Mathf.Sin((ring + 1) / 7f * Mathf.PI) * 0.055f + 0.01f;
                for (int k = 0; k < 7; k++)
                {
                    float a = (k + ring * 0.5f) / 7f * 360f;
                    md.Add(scale, Quaternion.Euler(0, a, 0) * new Vector3(0, y, rad), new Vector3(-35, a, 0), new Vector3(0.028f, 0.012f, 0.032f), ring % 2 == 0 ? "pinecone" : "leaf_brown");
                }
            }
            md.Add(G.Cylinder(0.035f, 0.02f, 0.24f, 8), Vector3.zero, Vector3.zero, Vector3.one, "pinecone");
            var go = md.Build("Pinecone", M);
            go.transform.localRotation = Quaternion.identity;
            var root = new GameObject("Pinecone"); go.transform.SetParent(root.transform, false); go.transform.localEulerAngles = new Vector3(0, 0, 80); go.transform.localPosition = new Vector3(0.1f, 0.06f, 0);
            Save(root, "Pinecone");
        }

        static void MossyStone(string name, int seed, float s)
        {
            var md = new WWModel { palette = Animal };
            md.Add(G.Blob(900 + seed, 3, 0.22f, 1.3f, 0.3f), new Vector3(0, 0.16f * s, 0), Vector3.zero, new Vector3(0.42f, 0.28f, 0.36f) * s, "stone");
            G.Lumps = 6;
            md.Add(G.Blob(910 + seed, 2, 0.15f, 2f, 0.4f), new Vector3(0.04f, 0.33f * s, 0), Vector3.zero, new Vector3(0.32f, 0.12f, 0.27f) * s, "moss");
            G.Lumps = 0;
            md.Add(G.Icosphere(1), new Vector3(0.12f, 0.42f * s, -0.08f), Vector3.zero, Vector3.one * 0.035f * s, "flower_yellow", false);
            Save(md.Build(name, M), name);
        }

        static void Save(GameObject go, string name) => WWAssets.SavePrefab(go, P + name + ".prefab");

        /// The "felt friends" scene from the reference: two teddy bears on a log, with a fox and a bunny nearby.
        public static GameObject FriendsGroup(Transform parent, Vector3 pos, float yaw, bool interactive)
        {
            var root = new GameObject("Felt_Friends"); root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            GameObject N(string n, Vector3 p, float ry, float sc = 1f)
            {
                var pf = WWAssets.LoadPrefab("Felt/" + n); var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, root.transform);
                g.transform.localPosition = p; g.transform.localEulerAngles = new Vector3(0, ry, 0); g.transform.localScale = Vector3.one * sc; return g;
            }
            N("Felt_Log", Vector3.zero, 0, 1f);
            N("Felt_Bear_Tan", new Vector3(-0.38f, 0.52f, 0.02f), 12f, 1.15f);
            N("Felt_Bear_Brown", new Vector3(0.38f, 0.52f, 0.02f), -10f, 1.15f);
            N("Felt_Fox", new Vector3(1.75f, 0f, 0.35f), -35f, 1.2f);
            N("Felt_Bunny", new Vector3(-1.65f, 0f, -0.35f), 25f, 1.05f);
            N("Mossy_Stone_B", new Vector3(1.4f, 0f, -0.7f), 40f, 1f);
            if (interactive)
            {
                var it = root.AddComponent<Wickwood.WWInteractable>();
                it.prompt = "Say hello"; it.radius = 2.6f; it.kind = Wickwood.WWInteractable.Kind.Message;
                it.message = "\"Hello! We're Bramble and Barley. Will you help us find a Sunseed for Big Sun?\"";
            }
            return root;
        }
    }
}
