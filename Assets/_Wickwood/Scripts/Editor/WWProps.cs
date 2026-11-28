// Wickwood editor toolkit - vegetation and prop prefabs.
using UnityEditor;
using UnityEngine;
using G = Wickwood.EditorTools.WWMeshGen;

namespace Wickwood.EditorTools
{
    public static class WWProps
    {
        static string VegM => WWPaths.Models + "/Vegetation";
        static string PropM => WWPaths.Models + "/Props";
        static string VegP => WWPaths.Prefabs + "/Vegetation/";
        static string PropP => WWPaths.Prefabs + "/Props/";

        static GameObject Save(GameObject go, string path) => WWAssets.SavePrefab(go, path);

        /// Builds a prefab with a high-detail LOD0 and a light LOD1 for distance viewing.
        static void BuildLod(string name, System.Func<int, WWModel> make, System.Action<GameObject> colliders, float lod0 = 0.16f)
        {
            var root = new GameObject(name);
            var l0 = make(0).Build(name + "_LOD0", VegM); l0.transform.SetParent(root.transform, false);
            var l1 = make(1).Build(name + "_LOD1", VegM); l1.transform.SetParent(root.transform, false);
            var lg = root.AddComponent<LODGroup>();
            lg.SetLODs(new[] { new LOD(lod0, new Renderer[] { l0.GetComponent<Renderer>() }), new LOD(0.003f, new Renderer[] { l1.GetComponent<Renderer>() }) });
            lg.fadeMode = LODFadeMode.None;
            lg.RecalculateBounds();
            colliders?.Invoke(root);
            Save(root, VegP + name + ".prefab");
        }

        public static void BuildAll()
        {
            var treeMat = WWMat.Get("M_Palette_Tree"); var plantMat = WWMat.Get("M_Palette_Plant");
            WWModel.DefaultPalette = treeMat;
            // Rounded green trees (different silhouettes and tones)
            Tree("Tree_Round_A", 11, "leaf_green", "leaf_green2", 3.2f, 2.5f, 2, 0);
            Tree("Tree_Round_B", 23, "leaf_green2", "leaf_olive", 3.8f, 2.8f, 3, 0);
            Tree("Tree_Round_C", 37, "leaf_deep", "leaf_green", 2.8f, 2.2f, 1, 0);
            Tree("Tree_Round_D", 41, "leaf_olive", "leaf_green2", 4.2f, 3.0f, 4, 0);
            Tree("Tree_Tall_A", 53, "leaf_green", "leaf_deep", 5.2f, 2.3f, 2, 1);
            // Pink blossom trees
            Tree("Tree_Blossom_A", 61, "blossom_pink", "blossom_rose", 3.0f, 2.4f, 3, 0);
            Tree("Tree_Blossom_B", 73, "blossom_rose", "blossom_light", 3.6f, 2.7f, 4, 0);
            Tree("Tree_Blossom_C", 89, "blossom_light", "blossom_pink", 2.6f, 2.0f, 2, 0);
            // Pines
            Pine("Tree_Pine_A", 3, 4, 1.7f);
            Pine("Tree_Pine_B", 5, 5, 1.4f);
            // Bushes, flowers, grass and mushrooms sway more
            WWModel.DefaultPalette = plantMat;
            Bush("Bush_A", 101, "leaf_green2", "leaf_green", 1.0f, 3, null);
            Bush("Bush_B", 113, "leaf_deep", "leaf_olive", 1.3f, 4, null);
            Bush("Bush_Pink", 127, "blossom_pink", "blossom_rose", 0.9f, 3, null);
            Bush("Bush_Berry", 131, "leaf_deep", "leaf_green", 1.0f, 3, "flower_red");
            Bush("Bush_Flowering", 139, "leaf_green", "leaf_green2", 1.1f, 3, "flower_yellow");
            // Flowers
            Daisy("Flower_Daisy_White", 201, "white");
            Daisy("Flower_Daisy_Pink", 203, "flower_pink");
            Tulip("Flower_Tulip_Red", 211, "flower_red");
            Tulip("Flower_Tulip_Yellow", 213, "flower_yellow");
            Tulip("Flower_Tulip_Purple", 217, "flower_purple");
            Cluster("Flower_Cluster_Blue", 221, "flower_blue");
            Cluster("Flower_Cluster_Orange", 223, "flower_orange");
            Cluster("Flower_Cluster_Pink", 227, "flower_pink");
            // Grass tufts (also used as terrain detail meshes)
            Tuft("Grass_Tuft_A", 301, "grass_blade", 0.32f);
            Tuft("Grass_Tuft_B", 307, "grass_blade2", 0.4f);
            Tuft("Grass_Tuft_Dry", 311, "grass_dry", 0.3f);
            // Small flowers as terrain detail meshes
            DetailFlower("Detail_Flower_Red", 401, "flower_red");
            DetailFlower("Detail_Flower_Yellow", 403, "flower_yellow");
            DetailFlower("Detail_Flower_White", 405, "white");
            DetailFlower("Detail_Flower_Purple", 407, "flower_purple");
            DetailFlower("Detail_Flower_Pink", 409, "flower_pink");
            // Mushrooms and rocks
            Mushroom("Mushroom_Red", 501, "mush_red", true);
            Mushroom("Mushroom_Brown", 503, "mush_brown", false);
            WWModel.DefaultPalette = null; // everything below is static scenery
            Rock("Rock_A", 601, "stone", 1.0f);
            Rock("Rock_B", 607, "stone_dark", 0.8f);
            Rock("Rock_C", 613, "stone_warm", 1.2f);
            SteppingStone("Stepping_Stone", 701);
            LilyPad("Lily_Pad", 801, false);
            LilyPad("Lily_Pad_Flower", 803, true);
            Reeds("Reeds", 811);
            // Village props
            Lantern();
            Fence();
            Bench();
            Barrel();
            Crate();
            Planter("Planter_Tomato", "flower_red");
            Planter("Planter_Flowers", "flower_yellow");
            Pot("Flowerpot_Small", "flower_pink");
            Pot("Flowerpot_Purple", "flower_purple");
            Sign("Signpost");
            WWModel.DefaultPalette = null;
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ vegetation
        static void Tree(string name, int seed, string c1, string c2, float h, float crown, int extra, int shape)
        {
            float lean0 = ((float)new System.Random(seed).NextDouble() - 0.5f) * 0.5f;
            float tr0 = 0.18f + crown * 0.05f;
            BuildLod(name, q => TreeModel(seed, c1, c2, h, crown, extra, shape, q), go =>
            {
                var cap = go.AddComponent<CapsuleCollider>();
                cap.center = new Vector3(lean0 * 0.5f, h * 0.5f, 0); cap.height = h; cap.radius = tr0 * 1.4f;
            });
        }

        static WWModel TreeModel(int seed, string c1, string c2, float h, float crown, int extra, int shape, int q)
        {
            var r = new System.Random(seed); float R() => (float)r.NextDouble();
            int sub = q == 0 ? 3 : 1, sides = q == 0 ? 10 : 5;
            G.Lumps = 9;
            var md = new WWModel();
            float lean = (R() - 0.5f) * 0.5f;
            var ctrl = new[] { Vector3.zero, new Vector3(lean * 0.25f, h * 0.35f, (R() - 0.5f) * 0.25f), new Vector3(lean * 0.8f, h * 0.75f, (R() - 0.5f) * 0.25f), new Vector3(lean, h + crown * 0.3f, 0) };
            var path = G.Curve(ctrl, 4);
            float tr = 0.18f + crown * 0.05f;
            md.Add(G.Tube(path, G.Taper(path.Length, tr, tr * 0.5f), sides, false, true), Vector3.zero, Vector3.zero, Vector3.one, "trunk");
            md.Add(G.Cylinder(tr * 1.9f, tr * 1.05f, 0.45f, sides, false), new Vector3(0, -0.08f, 0), Vector3.zero, Vector3.one, "trunk_dark");
            // two branch stubs
            for (int b = 0; b < 2; b++)
            {
                float a = R() * Mathf.PI * 2f;
                Vector3 s0 = new Vector3(lean * 0.7f, h * 0.7f, 0);
                Vector3 s1 = s0 + new Vector3(Mathf.Cos(a) * crown * 0.45f, crown * 0.35f, Mathf.Sin(a) * crown * 0.45f);
                md.Add(G.Tube(new[] { s0, Vector3.Lerp(s0, s1, 0.5f) + Vector3.up * 0.1f, s1 }, new[] { tr * 0.5f, tr * 0.38f, tr * 0.25f }, q == 0 ? 7 : 4, false, true), Vector3.zero, Vector3.zero, Vector3.one, "trunk");
            }
            Vector3 top = new Vector3(lean, h, 0);
            float sy = shape == 1 ? 1.35f : 0.92f;
            md.Add(G.Puffy(seed, sub, 0.13f, 1.3f, 0.5f), top + Vector3.up * crown * 0.55f, new Vector3(0, R() * 360, 0), new Vector3(crown, crown * sy, crown), c1);
            for (int i = 0; i < extra; i++)
            {
                float a = (i / (float)extra + R() * 0.2f) * Mathf.PI * 2f;
                Vector3 off = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * crown * (0.6f + R() * 0.2f);
                float s = crown * (0.48f + R() * 0.2f);
                float y = crown * (0.15f + R() * 0.55f) * (shape == 1 ? 1.4f : 1f);
                md.Add(G.Puffy(seed * 7 + i, sub, 0.14f, 1.5f, 0.45f), top + off + Vector3.up * y, new Vector3(0, R() * 360, 0), new Vector3(s, s * 0.9f, s), i % 2 == 0 ? c2 : c1);
            }
            G.Lumps = 0;
            return md;
        }

        static void Pine(string name, int seed, int tiers, float baseR)
        {
            BuildLod(name, q => PineModel(seed, tiers, baseR, q), go =>
            {
                var cap = go.AddComponent<CapsuleCollider>(); cap.center = new Vector3(0, 1.5f, 0); cap.height = 3f; cap.radius = 0.3f;
            });
        }

        static WWModel PineModel(int seed, int tiers, float baseR, int q)
        {
            var r = new System.Random(seed); float R() => (float)r.NextDouble();
            var md = new WWModel();
            md.Add(G.Cylinder(0.22f, 0.12f, 2.0f, q == 0 ? 8 : 5, false), Vector3.zero, Vector3.zero, Vector3.one, "trunk_dark");
            for (int k = 0; k < tiers; k++)
            {
                float t = k / (float)(tiers - 1);
                float rad = Mathf.Lerp(baseR, baseR * 0.35f, t);
                float hh = Mathf.Lerp(1.6f, 1.1f, t);
                var prof = new[] { new Vector2(0, 0), new Vector2(rad * 0.8f, 0), new Vector2(rad * 0.8f, 0), new Vector2(rad, 0.15f), new Vector2(rad * 0.55f, hh * 0.45f), new Vector2(0, hh) };
                md.Add(G.Lathe(prof, q == 0 ? 14 : 7), new Vector3(0, 0.9f + k * hh * 0.62f, 0), new Vector3(0, R() * 30, 0), Vector3.one, k % 2 == 0 ? "pine" : "leaf_deep");
            }
            return md;
        }

        static void Bush(string name, int seed, string c1, string c2, float size, int blobs, string dots)
        {
            BuildLod(name, q => BushModel(seed, c1, c2, size, blobs, dots, q), null, 0.08f);
        }

        static WWModel BushModel(int seed, string c1, string c2, float size, int blobs, string dots, int q)
        {
            var r = new System.Random(seed); float R() => (float)r.NextDouble();
            G.Lumps = 6;
            var md = new WWModel();
            for (int i = 0; i < blobs; i++)
            {
                float a = i / (float)blobs * Mathf.PI * 2f + R();
                float d = i == 0 ? 0 : size * 0.55f;
                float s = size * (i == 0 ? 0.8f : 0.55f + R() * 0.15f);
                md.Add(G.Puffy(seed + i, q == 0 ? 2 : 1, 0.15f, 1.6f, 0.4f), new Vector3(Mathf.Cos(a) * d, s * 0.55f, Mathf.Sin(a) * d), new Vector3(0, R() * 360, 0), new Vector3(s, s * 0.85f, s), i % 2 == 0 ? c1 : c2);
            }
            if (dots != null)
            {
                var dot = G.Icosphere(1);
                for (int i = 0; i < 14; i++)
                {
                    float th = R() * Mathf.PI * 2f, ph = Mathf.Lerp(0.15f, 1f, R());
                    Vector3 dir = new Vector3(Mathf.Cos(th) * Mathf.Sqrt(1 - ph * ph), ph, Mathf.Sin(th) * Mathf.Sqrt(1 - ph * ph));
                    Vector3 p = dir * size * 0.82f + Vector3.up * size * 0.4f;
                    md.Add(dot, p, Vector3.zero, Vector3.one * 0.09f * size, dots);
                }
            }
            G.Lumps = 0;
            return md;
        }

        static void Stem(WWModel md, float h, float bend, int seed)
        {
            var path = G.Curve(new[] { Vector3.zero, new Vector3(bend * 0.3f, h * 0.5f, 0), new Vector3(bend, h, 0) }, 3);
            md.Add(G.Tube(path, G.Taper(path.Length, 0.022f, 0.016f), 6, false, false), Vector3.zero, Vector3.zero, Vector3.one, "stem");
            var leaf = G.Blob(seed, 1, 0.05f, 1f);
            md.Add(leaf, new Vector3(0.06f, h * 0.25f, 0), new Vector3(0, 0, -35), new Vector3(0.09f, 0.025f, 0.04f) * 1.4f, "stem_light");
            md.Add(leaf, new Vector3(-0.05f, h * 0.4f, 0.02f), new Vector3(0, 30, 35), new Vector3(0.08f, 0.022f, 0.035f) * 1.4f, "stem_light");
        }

        static void Daisy(string name, int seed, string petal)
        {
            var md = new WWModel();
            float h = 0.42f;
            Stem(md, h, 0.04f, seed);
            Vector3 head = new Vector3(0.04f, h, 0);
            var pm = G.Blob(seed, 1, 0.05f, 1f);
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * 360f;
                var rot = Quaternion.Euler(-20, 0, 0) * Quaternion.Euler(0, a, 0);
                Vector3 off = rot * new Vector3(0, 0, 0.075f);
                md.Add(pm, Matrix4x4.TRS(head + off, rot * Quaternion.Euler(10, 0, 0), new Vector3(0.032f, 0.016f, 0.055f)), petal, false);
            }
            md.Add(G.Icosphere(2), head + Vector3.up * 0.01f, Vector3.zero, new Vector3(0.035f, 0.02f, 0.035f), "flower_yellow");
            Save(md.Build(name, VegM), VegP + name + ".prefab");
        }

        static void Tulip(string name, int seed, string col)
        {
            var md = new WWModel();
            float h = 0.45f;
            Stem(md, h, 0.02f, seed);
            var cup = G.Lathe(new[] { new Vector2(0, 0), new Vector2(0.04f, 0.01f), new Vector2(0.06f, 0.05f), new Vector2(0.055f, 0.1f), new Vector2(0.04f, 0.12f) }, 10);
            md.Add(cup, new Vector3(0.02f, h - 0.01f, 0), Vector3.zero, Vector3.one, col);
            Save(md.Build(name, VegM), VegP + name + ".prefab");
        }

        static void Cluster(string name, int seed, string col)
        {
            var r = new System.Random(seed); float R() => (float)r.NextDouble();
            var md = new WWModel();
            var ball = G.Blob(seed, 2, 0.15f, 3f);
            for (int i = 0; i < 5; i++)
            {
                float a = R() * Mathf.PI * 2, d = R() * 0.08f, h = 0.25f + R() * 0.2f;
                Vector3 b = new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
                md.Add(G.Tube(new[] { b, b + new Vector3(0.02f, h, 0) }, new[] { 0.014f, 0.01f }, 5, false, false), Vector3.zero, Vector3.zero, Vector3.one, "stem");
                md.Add(ball, b + new Vector3(0.02f, h, 0), Vector3.zero, Vector3.one * (0.045f + R() * 0.02f), col);
            }
            md.Add(G.Blob(seed + 9, 2, 0.2f, 2f, 0.3f), new Vector3(0, 0.05f, 0), Vector3.zero, new Vector3(0.16f, 0.09f, 0.16f), "stem_light");
            Save(md.Build(name, VegM), VegP + name + ".prefab");
        }

        static void Tuft(string name, int seed, string col, float h)
        {
            var md = new WWModel();
            md.Add(G.GrassTuft(seed, 8, h), Vector3.zero, Vector3.zero, Vector3.one, col);
            Save(md.Build(name, VegM), VegP + name + ".prefab");
        }

        static void DetailFlower(string name, int seed, string col)
        {
            var r = new System.Random(seed); float R() => (float)r.NextDouble();
            var md = new WWModel();
            var head = G.Icosphere(1);
            for (int i = 0; i < 3; i++)
            {
                float a = R() * Mathf.PI * 2, d = R() * 0.07f, h = 0.16f + R() * 0.12f;
                Vector3 b = new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
                md.Add(G.Tube(new[] { b, b + new Vector3(0.01f, h, 0) }, new[] { 0.01f, 0.008f }, 4, false, false), Vector3.zero, Vector3.zero, Vector3.one, "stem");
                md.Add(head, b + new Vector3(0.01f, h, 0), Vector3.zero, new Vector3(0.05f, 0.03f, 0.05f), col, false);
            }
            Save(md.Build(name, VegM), VegP + name + ".prefab");
        }

        static void Mushroom(string name, int seed, string cap, bool spots)
        {
            var md = new WWModel();
            md.Add(G.Lathe(new[] { new Vector2(0, 0), new Vector2(0.07f, 0), new Vector2(0.07f, 0), new Vector2(0.06f, 0.12f), new Vector2(0.05f, 0.2f), new Vector2(0, 0.2f) }, 10), Vector3.zero, Vector3.zero, Vector3.one, "cream");
            var capM = G.Lathe(new[] { new Vector2(0, 0.17f), new Vector2(0.16f, 0.16f), new Vector2(0.16f, 0.16f), new Vector2(0.17f, 0.19f), new Vector2(0.13f, 0.27f), new Vector2(0.06f, 0.31f), new Vector2(0, 0.32f) }, 14);
            md.Add(capM, Vector3.zero, Vector3.zero, Vector3.one, cap);
            if (spots)
            {
                var dot = G.Icosphere(1);
                var r = new System.Random(seed);
                for (int i = 0; i < 6; i++)
                {
                    float a = (float)r.NextDouble() * Mathf.PI * 2; float d = 0.06f + (float)r.NextDouble() * 0.06f;
                    float y = Mathf.Lerp(0.31f, 0.22f, d / 0.13f);
                    md.Add(dot, new Vector3(Mathf.Cos(a) * d, y, Mathf.Sin(a) * d), Vector3.zero, new Vector3(0.025f, 0.012f, 0.025f), "white", false);
                }
            }
            Save(md.Build(name, VegM), VegP + name + ".prefab");
        }

        static void Rock(string name, int seed, string col, float s)
        {
            var md = new WWModel();
            md.Add(G.Blob(seed, 2, 0.28f, 1.2f, 0.25f), new Vector3(0, 0.18f * s, 0), Vector3.zero, new Vector3(0.75f, 0.45f, 0.6f) * s, col);
            var go = md.Build(name, VegM, ColliderKind.Mesh);
            go.GetComponent<MeshCollider>().convex = true;
            Save(go, VegP + name + ".prefab");
        }

        static void SteppingStone(string name, int seed)
        {
            var md = new WWModel();
            md.Add(G.Blob(seed, 2, 0.12f, 1.5f, 0.2f), Vector3.zero, Vector3.zero, new Vector3(0.45f, 0.08f, 0.4f), "stone_warm");
            Save(md.Build(name, VegM), VegP + name + ".prefab");
        }

        static void LilyPad(string name, int seed, bool flower)
        {
            var md = new WWModel();
            md.Add(G.Disc(0.4f, 20, 35f), Vector3.zero, Vector3.zero, Vector3.one, "lily", false);
            if (flower)
            {
                var pm = G.Blob(seed, 1, 0.05f, 1f);
                for (int i = 0; i < 7; i++)
                {
                    var rot = Quaternion.Euler(0, i / 7f * 360f, 0) * Quaternion.Euler(-35, 0, 0);
                    md.Add(pm, Matrix4x4.TRS(new Vector3(0.05f, 0.04f, 0.02f) + rot * new Vector3(0, 0, 0.06f), rot, new Vector3(0.035f, 0.015f, 0.07f)), "flower_pink", false);
                }
                md.Add(G.Icosphere(1), new Vector3(0.05f, 0.06f, 0.02f), Vector3.zero, Vector3.one * 0.03f, "flower_yellow", false);
            }
            Save(md.Build(name, VegM), VegP + name + ".prefab");
        }

        static void Reeds(string name, int seed)
        {
            var r = new System.Random(seed); float R() => (float)r.NextDouble();
            var md = new WWModel { palette = WWMat.Get("M_Palette_Plant") };
            for (int i = 0; i < 7; i++)
            {
                float a = R() * Mathf.PI * 2, d = R() * 0.25f, h = 0.8f + R() * 0.6f;
                Vector3 b = new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
                Vector3 tip = b + new Vector3((R() - 0.5f) * 0.2f, h, (R() - 0.5f) * 0.2f);
                md.Add(G.Tube(new[] { b, Vector3.Lerp(b, tip, 0.5f), tip }, new[] { 0.02f, 0.015f, 0.006f }, 5, false, false), Vector3.zero, Vector3.zero, Vector3.one, "stem");
                if (i % 2 == 0) md.Add(G.Cylinder(0.035f, 0.035f, 0.18f, 6), Vector3.Lerp(b, tip, 0.78f), Vector3.zero, Vector3.one, "trunk");
            }
            Save(md.Build(name, VegM), VegP + name + ".prefab");
        }

        // ------------------------------------------------------------------ props
        static void Lantern()
        {
            var md = new WWModel();
            md.Add(G.Box(new Vector3(0.14f, 2.1f, 0.14f), 0.03f), new Vector3(0, 1.05f, 0), Vector3.zero, Vector3.one, "wood_dark");
            md.Add(G.Box(new Vector3(0.3f, 0.06f, 0.3f), 0.02f), new Vector3(0, 2.12f, 0), Vector3.zero, Vector3.one, "wood_dark");
            // lantern body: frame + glowing core
            md.Add(G.Box(new Vector3(0.34f, 0.04f, 0.34f), 0.015f), new Vector3(0, 2.17f, 0), Vector3.zero, Vector3.one, "glow_frame");
            md.AddMat(G.Box(new Vector3(0.3f, 0.36f, 0.3f), 0.04f), new Vector3(0, 2.37f, 0), Vector3.zero, Vector3.one, WWMat.Get("M_LanternGlow"));
            var post = G.Box(new Vector3(0.04f, 0.4f, 0.04f));
            for (int i = 0; i < 4; i++)
                md.Add(post, new Vector3((i % 2 == 0 ? -1 : 1) * 0.16f, 2.37f, (i < 2 ? -1 : 1) * 0.16f), Vector3.zero, Vector3.one, "glow_frame");
            md.Add(G.Cone(0.3f, 0.2f, 4), new Vector3(0, 2.56f, 0), new Vector3(0, 45, 0), Vector3.one, "wood_dark");
            var go = md.Build("Lantern_Post", PropM);
            var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 1.1f, 0); bc.size = new Vector3(0.25f, 2.2f, 0.25f);
            var lg = new GameObject("Light"); lg.transform.SetParent(go.transform, false); lg.transform.localPosition = new Vector3(0, 2.37f, 0);
            var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.74f, 0.42f); l.range = 6f; l.intensity = 2.2f; l.shadows = LightShadows.None;
            Save(go, PropP + "Lantern_Post.prefab");
        }

        static void Fence()
        {
            var md = new WWModel();
            var postM = G.Box(new Vector3(0.12f, 0.9f, 0.12f), 0.025f);
            md.Add(postM, new Vector3(-1f, 0.45f, 0), Vector3.zero, Vector3.one, "wood_light");
            md.Add(postM, new Vector3(1f, 0.45f, 0), Vector3.zero, Vector3.one, "wood_light");
            md.Add(G.Cone(0.09f, 0.12f, 4), new Vector3(-1f, 0.9f, 0), new Vector3(0, 45, 0), Vector3.one, "wood_light");
            md.Add(G.Cone(0.09f, 0.12f, 4), new Vector3(1f, 0.9f, 0), new Vector3(0, 45, 0), Vector3.one, "wood_light");
            var rail = G.Box(new Vector3(2.0f, 0.09f, 0.05f), 0.02f);
            md.Add(rail, new Vector3(0, 0.35f, 0.05f), new Vector3(0, 0, 1), Vector3.one, "wood");
            md.Add(rail, new Vector3(0, 0.68f, 0.05f), new Vector3(0, 0, -1), Vector3.one, "wood");
            var go = md.Build("Fence_Segment", PropM);
            var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.45f, 0); bc.size = new Vector3(2.1f, 0.9f, 0.15f);
            Save(go, PropP + "Fence_Segment.prefab");
        }

        static void Bench()
        {
            var md = new WWModel();
            var plank = G.Box(new Vector3(1.6f, 0.06f, 0.16f), 0.02f);
            for (int i = 0; i < 3; i++) md.Add(plank, new Vector3(0, 0.45f, -0.18f + i * 0.18f), Vector3.zero, Vector3.one, "wood_light");
            for (int i = 0; i < 2; i++) md.Add(plank, new Vector3(0, 0.62f + i * 0.2f, 0.3f), new Vector3(-12, 0, 0), Vector3.one, "wood_light");
            var leg = G.Box(new Vector3(0.1f, 0.45f, 0.5f), 0.02f);
            md.Add(leg, new Vector3(-0.65f, 0.22f, 0), Vector3.zero, Vector3.one, "wood_dark");
            md.Add(leg, new Vector3(0.65f, 0.22f, 0), Vector3.zero, Vector3.one, "wood_dark");
            md.Add(G.Box(new Vector3(0.08f, 0.55f, 0.08f)), new Vector3(-0.65f, 0.7f, 0.3f), new Vector3(-12, 0, 0), Vector3.one, "wood_dark");
            md.Add(G.Box(new Vector3(0.08f, 0.55f, 0.08f)), new Vector3(0.65f, 0.7f, 0.3f), new Vector3(-12, 0, 0), Vector3.one, "wood_dark");
            var go = md.Build("Bench", PropM, ColliderKind.Box);
            Save(go, PropP + "Bench.prefab");
        }

        static void Barrel()
        {
            var md = new WWModel();
            md.Add(G.Lathe(new[] { new Vector2(0, 0), new Vector2(0.3f, 0), new Vector2(0.3f, 0), new Vector2(0.36f, 0.4f), new Vector2(0.3f, 0.8f), new Vector2(0.3f, 0.8f), new Vector2(0, 0.78f) }, 16), Vector3.zero, Vector3.zero, Vector3.one, "wood");
            var band = G.Torus(0.33f, 0.018f, 20, 5);
            md.Add(band, new Vector3(0, 0.16f, 0), new Vector3(90, 0, 0), new Vector3(1.04f, 1.04f, 1f), "metal");
            md.Add(band, new Vector3(0, 0.64f, 0), new Vector3(90, 0, 0), new Vector3(1.04f, 1.04f, 1f), "metal");
            var go = md.Build("Barrel", PropM, ColliderKind.Box);
            Save(go, PropP + "Barrel.prefab");
        }

        static void Crate()
        {
            var md = new WWModel();
            md.AddMat(G.Box(new Vector3(0.6f, 0.5f, 0.6f)), new Vector3(0, 0.25f, 0), Vector3.zero, Vector3.one, WWMat.Get("M_Wood_Light"));
            var trim = G.Box(new Vector3(0.64f, 0.06f, 0.64f), 0.015f);
            md.Add(trim, new Vector3(0, 0.03f, 0), Vector3.zero, Vector3.one, "wood_dark");
            md.Add(trim, new Vector3(0, 0.47f, 0), Vector3.zero, Vector3.one, "wood_dark");
            var go = md.Build("Crate", PropM, ColliderKind.Box);
            Save(go, PropP + "Crate.prefab");
        }

        static void Planter(string name, string fruit)
        {
            var md = new WWModel();
            md.AddMat(G.Box(new Vector3(2.4f, 0.4f, 0.8f)), new Vector3(0, 0.2f, 0), Vector3.zero, Vector3.one, WWMat.Get("M_Wood"));
            md.Add(G.Box(new Vector3(2.3f, 0.05f, 0.7f)), new Vector3(0, 0.39f, 0), Vector3.zero, Vector3.one, "soil", false);
            var r = new System.Random(name.GetHashCode());
            for (int i = 0; i < 4; i++)
            {
                float x = -0.85f + i * 0.57f;
                md.Add(G.Blob(i + 900, 2, 0.18f, 2f, 0.3f), new Vector3(x, 0.62f, 0), new Vector3(0, i * 40, 0), new Vector3(0.3f, 0.3f, 0.28f), "leaf_green");
                var fr = G.Icosphere(1);
                for (int k = 0; k < 4; k++)
                    md.Add(fr, new Vector3(x + ((float)r.NextDouble() - 0.5f) * 0.4f, 0.55f + (float)r.NextDouble() * 0.3f, ((float)r.NextDouble() - 0.5f) * 0.4f), Vector3.zero, Vector3.one * 0.07f, fruit);
            }
            var go = md.Build(name, PropM, ColliderKind.Box);
            Save(go, PropP + name + ".prefab");
        }

        static void Pot(string name, string flower)
        {
            var md = new WWModel();
            md.Add(G.Lathe(new[] { new Vector2(0, 0), new Vector2(0.16f, 0), new Vector2(0.16f, 0), new Vector2(0.2f, 0.26f), new Vector2(0.24f, 0.27f), new Vector2(0.24f, 0.33f), new Vector2(0.2f, 0.34f), new Vector2(0.2f, 0.34f), new Vector2(0, 0.32f) }, 14), Vector3.zero, Vector3.zero, Vector3.one, "terracotta");
            md.Add(G.Blob(name.Length, 2, 0.2f, 2f, 0.3f), new Vector3(0, 0.42f, 0), Vector3.zero, new Vector3(0.24f, 0.2f, 0.24f), "leaf_green");
            var ball = G.Icosphere(1);
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2;
                md.Add(ball, new Vector3(Mathf.Cos(a) * 0.17f, 0.5f + (i % 2) * 0.06f, Mathf.Sin(a) * 0.17f), Vector3.zero, Vector3.one * 0.07f, flower);
            }
            var go = md.Build(name, PropM, ColliderKind.Box);
            Save(go, PropP + name + ".prefab");
        }

        static void Sign(string name)
        {
            var md = new WWModel();
            var post = G.Box(new Vector3(0.1f, 1.5f, 0.1f), 0.02f);
            md.Add(post, new Vector3(-0.5f, 0.75f, 0), Vector3.zero, Vector3.one, "wood_dark");
            md.Add(post, new Vector3(0.5f, 0.75f, 0), Vector3.zero, Vector3.one, "wood_dark");
            md.Add(G.Box(new Vector3(1.25f, 0.8f, 0.06f), 0.02f), new Vector3(0, 1.1f, 0), Vector3.zero, Vector3.one, "wood");
            md.Add(G.Box(new Vector3(1.1f, 0.66f, 0.02f)), new Vector3(0, 1.1f, -0.035f), Vector3.zero, Vector3.one, "sign_board", false);
            // little roof
            var roof = G.Box(new Vector3(1.5f, 0.05f, 0.45f), 0.015f);
            md.Add(roof, new Vector3(0, 1.62f, -0.12f), new Vector3(-25, 0, 0), Vector3.one, "roof_green");
            md.Add(roof, new Vector3(0, 1.62f, 0.12f), new Vector3(25, 0, 0), Vector3.one, "roof_green");
            var go = md.Build(name, PropM, ColliderKind.Box);
            Save(go, PropP + name + ".prefab");
        }
    }
}
