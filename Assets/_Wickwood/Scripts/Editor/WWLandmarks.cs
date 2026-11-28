// Wickwood editor toolkit - landmark and building prefabs.
using UnityEditor;
using UnityEngine;
using G = Wickwood.EditorTools.WWMeshGen;

namespace Wickwood.EditorTools
{
    public static class WWLandmarks
    {
        static string LM => WWPaths.Models + "/Landmarks";
        static string BM => WWPaths.Models + "/Buildings";
        static string LP => WWPaths.Prefabs + "/Landmarks/";
        static string BP => WWPaths.Prefabs + "/Buildings/";

        public static void BuildAll()
        {
            BigSun();
            Threadwell();
            Shed();
            FenHouse();
            Treehouse();
            Pond();
            Beehive();
            Bee();
            FlowerGate();
            Compost();
            Greenhouse();
            ChecklistSign();
            AssetDatabase.SaveAssets();
        }

        // ---------------------------------------------------------------- helpers
        static Matrix4x4 TRS(Vector3 p, Vector3 e, Vector3 s) => Matrix4x4.TRS(p, Quaternion.Euler(e), s);

        static GameObject Child(GameObject parent, GameObject child, Vector3 pos, Vector3 euler)
        {
            child.transform.SetParent(parent.transform, false);
            child.transform.localPosition = pos; child.transform.localEulerAngles = euler;
            return child;
        }

        static GameObject Nest(GameObject parent, string prefabRel, Vector3 pos, float rotY, float scale = 1f)
        {
            var pf = WWAssets.LoadPrefab(prefabRel);
            if (pf == null) { Debug.LogWarning("[Wickwood] missing prefab " + prefabRel); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = pos; go.transform.localEulerAngles = new Vector3(0, rotY, 0); go.transform.localScale = Vector3.one * scale;
            return go;
        }

        /// Gable roof: two sloped slabs meeting at a ridge along X.
        static void GableRoof(WWModel md, Vector3 center, float width, float depth, float pitchDeg, float thick, Material mat, string ridgeCol)
        {
            float half = depth * 0.5f;
            float slab = half / Mathf.Cos(pitchDeg * Mathf.Deg2Rad);
            float rise = half * Mathf.Tan(pitchDeg * Mathf.Deg2Rad);
            var box = G.Box(new Vector3(width, thick, slab));
            md.AddMat(box, center + new Vector3(0, rise * 0.5f, -half * 0.5f), new Vector3(-pitchDeg, 0, 0), Vector3.one, mat);
            md.AddMat(box, center + new Vector3(0, rise * 0.5f, half * 0.5f), new Vector3(pitchDeg, 0, 0), Vector3.one, mat);
            md.Add(G.Cylinder(thick * 0.9f, thick * 0.9f, width + 0.1f, 8), center + new Vector3(-width * 0.5f - 0.05f, rise + thick * 0.4f, 0), new Vector3(0, 0, -90), Vector3.one, ridgeCol);
        }

        /// Triangular gable wall piece. yaw 0 = in the XY plane (front/back walls), 90 = YZ plane (side walls).
        static void Gable(WWModel md, Vector3 baseCenter, float width, float rise, float thick, Material mat, float yaw = 0f)
        {
            md.AddMat(G.TrianglePrism(width, rise, thick), baseCenter, new Vector3(0, yaw, 0), Vector3.one, mat);
        }

        static void Window(WWModel md, Vector3 pos, float yRot, float w, float h, string frame)
        {
            var q = Quaternion.Euler(0, yRot, 0);
            md.AddMat(G.Box(new Vector3(w, h, 0.05f)), Matrix4x4.TRS(pos, q, Vector3.one), WWMat.Get("M_WindowGlow"));
            var bar = G.Box(new Vector3(w + 0.12f, 0.08f, 0.1f), 0.02f);
            var side = G.Box(new Vector3(0.08f, h + 0.08f, 0.1f), 0.02f);
            md.Add(bar, Matrix4x4.TRS(pos + q * new Vector3(0, h * 0.5f, 0), q, Vector3.one), frame);
            md.Add(bar, Matrix4x4.TRS(pos + q * new Vector3(0, -h * 0.5f, 0), q, Vector3.one), frame);
            md.Add(side, Matrix4x4.TRS(pos + q * new Vector3(w * 0.5f, 0, 0), q, Vector3.one), frame);
            md.Add(side, Matrix4x4.TRS(pos + q * new Vector3(-w * 0.5f, 0, 0), q, Vector3.one), frame);
            md.Add(G.Box(new Vector3(0.05f, h, 0.06f)), Matrix4x4.TRS(pos + q * new Vector3(0, 0, -0.01f), q, Vector3.one), frame);
            md.Add(G.Box(new Vector3(w, 0.05f, 0.06f)), Matrix4x4.TRS(pos + q * new Vector3(0, 0, -0.01f), q, Vector3.one), frame);
        }

        static GameObject AddText(GameObject parent, string text, Vector3 pos, float size, Color col, float width)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = pos;
            var tmp = go.AddComponent<TMPro.TextMeshPro>();
            tmp.text = text; tmp.fontSize = size; tmp.color = col;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.fontStyle = TMPro.FontStyles.Bold;
            tmp.rectTransform.sizeDelta = new Vector2(width, 1f);
            tmp.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            tmp.enableAutoSizing = true; tmp.fontSizeMin = 0.5f; tmp.fontSizeMax = size;
            return go;
        }

        // ---------------------------------------------------------------- Big Sun
        static void BigSun()
        {
            var body = new WWModel();
            var pot = G.Lathe(new[] {
                new Vector2(0, 0), new Vector2(1.15f, 0), new Vector2(1.15f, 0), new Vector2(1.5f, 1.4f), new Vector2(1.5f, 1.4f),
                new Vector2(1.78f, 1.45f), new Vector2(1.84f, 1.72f), new Vector2(1.8f, 1.98f), new Vector2(1.8f, 1.98f),
                new Vector2(1.56f, 1.98f), new Vector2(1.56f, 1.98f), new Vector2(1.52f, 1.86f) }, 32);
            body.Add(pot, Vector3.zero, Vector3.zero, Vector3.one, "terracotta");
            body.Add(G.Blob(5, 3, 0.04f, 3f), new Vector3(0, 1.84f, 0), Vector3.zero, new Vector3(1.55f, 0.14f, 1.55f), "soil");
            var bead = G.Icosphere(2);
            for (int i = 0; i < 28; i++) { float a = i / 28f * Mathf.PI * 2; body.Add(bead, new Vector3(Mathf.Cos(a) * 1.83f, 1.6f, Mathf.Sin(a) * 1.83f), Vector3.zero, new Vector3(0.07f, 0.07f, 0.05f), i % 2 == 0 ? "cream" : "flower_pink"); }
            for (int i = 0; i < 18; i++) { float a = i / 18f * Mathf.PI * 2 + 0.1f; body.Add(bead, new Vector3(Mathf.Cos(a) * 1.4f, 0.75f, Mathf.Sin(a) * 1.4f), Vector3.zero, new Vector3(0.09f, 0.09f, 0.06f) * (1f + (i % 3) * 0.2f), i % 3 == 0 ? "flower_yellow" : "cream"); }
            for (int i = 0; i < 9; i++) { float a = i / 9f * Mathf.PI * 2 + 0.4f; float d = 0.7f + (i % 2) * 0.45f; body.Add(G.Blob(40 + i, 2, 0.15f, 2f), new Vector3(Mathf.Cos(a) * d, 1.92f, Mathf.Sin(a) * d), Vector3.zero, new Vector3(0.18f, 0.07f, 0.16f), i % 2 == 0 ? "moss" : "leaf_green2"); }
            var stemPath = G.Curve(new[] { new Vector3(0, 1.8f, 0), new Vector3(0.1f, 3.2f, 0.05f), new Vector3(-0.05f, 4.8f, -0.1f), new Vector3(0.12f, 6.3f, -0.25f) }, 6);
            body.Add(G.Tube(stemPath, G.Taper(stemPath.Length, 0.2f, 0.14f), 12, false, true), Vector3.zero, Vector3.zero, Vector3.one, "stem");
            var leaf = G.Blob(17, 3, 0.08f, 1.4f);
            body.Add(leaf, TRS(new Vector3(0.75f, 3.3f, 0.05f), new Vector3(0, 10, -25), new Vector3(0.85f, 0.1f, 0.42f)), "leaf_green");
            body.Add(leaf, TRS(new Vector3(-0.7f, 4.2f, 0.1f), new Vector3(0, -15, 28), new Vector3(0.8f, 0.1f, 0.4f)), "stem_light");
            body.Add(leaf, TRS(new Vector3(0.6f, 5.1f, -0.1f), new Vector3(0, 25, -22), new Vector3(0.65f, 0.09f, 0.34f)), "leaf_green");
            body.Add(leaf, TRS(new Vector3(-0.35f, 2.4f, -0.4f), new Vector3(-20, 60, 25), new Vector3(0.6f, 0.08f, 0.32f)), "stem_light");
            var root = body.Build("Big_Sun", LM);
            var bc = root.AddComponent<CapsuleCollider>(); bc.center = new Vector3(0, 1.2f, 0); bc.radius = 1.8f; bc.height = 2.4f;

            // Head (separate object so it can droop / sway)
            var head = new WWModel();
            head.Add(G.Cylinder(1.25f, 1.05f, 0.35f, 28), new Vector3(0, 0, -0.05f), new Vector3(90, 0, 0), Vector3.one, "sun_petal2");
            // three rings of slightly irregular felt petals (each one a little different, like hand-shaped wool)
            var pr = new System.Random(42);
            float PR() => (float)pr.NextDouble();
            for (int ring = 0; ring < 3; ring++)
            {
                int n = ring == 0 ? 18 : ring == 1 ? 16 : 14;
                float rad = ring == 0 ? 1.62f : ring == 1 ? 1.48f : 1.3f;
                string col = ring == 1 ? "sun_petal2" : "sun_petal";
                for (int i = 0; i < n; i++)
                {
                    float a = (i + ring * 0.33f + (PR() - 0.5f) * 0.25f) / n * 360f;
                    var q = Quaternion.Euler(0, 0, a - 90f);
                    Vector3 dir = Quaternion.Euler(0, 0, a) * Vector3.right;
                    float tiltDeg = (ring == 0 ? -10f : ring == 1 ? 6f : 18f) + (PR() - 0.5f) * 10f;
                    var tilt = Quaternion.AngleAxis(tiltDeg, Vector3.Cross(dir, Vector3.forward));
                    var twist = Quaternion.AngleAxis((PR() - 0.5f) * 18f, dir);
                    float L = (ring == 2 ? 0.54f : 0.68f) * (0.88f + PR() * 0.24f), Wd = (ring == 2 ? 0.3f : 0.36f) * (0.9f + PR() * 0.2f);
                    head.Add(G.Puffy(300 + ring * 40 + i, 2, 0.1f, 2f), Matrix4x4.TRS(dir * rad + new Vector3(0, 0, -0.06f + ring * 0.1f), tilt * twist * q, new Vector3(Wd, L, 0.15f)), col);
                }
            }
            head.Add(G.Blob(29, 3, 0.03f, 4f), new Vector3(0, 0, -0.12f), Vector3.zero, new Vector3(1.08f, 1.08f, 0.32f), "sun_center");
            // seeds in a golden-angle spiral, like a real sunflower (small felt bobbles); the face area stays calm
            var seed = G.Icosphere(1);
            const float golden = 2.39996323f;
            for (int k = 1; k < 170; k++)
            {
                float rr = 1.0f * Mathf.Sqrt(k / 170f);
                float a = k * golden;
                if (rr < 0.62f && Mathf.Abs(Mathf.Sin(a) * rr - 0.05f) < 0.32f) continue; // keep the face clear
                float zf = -0.12f - 0.32f * Mathf.Sqrt(Mathf.Max(0, 1 - (rr / 1.1f) * (rr / 1.1f))) - 0.01f;
                float sz = Mathf.Lerp(0.04f, 0.065f, rr);
                head.Add(seed, new Vector3(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr, zf), Vector3.zero, new Vector3(sz, sz, sz * 0.65f), k % 4 == 0 ? "sun_center" : "sun_seed", false);
            }
            head.Add(G.Torus(1.08f, 0.07f, 40, 6), new Vector3(0, 0, -0.16f), Vector3.zero, new Vector3(1, 1, 0.7f), "sun_center"); // soft rim between centre and petals
            // face
            var eye = G.Icosphere(2);
            float fz = -0.45f;
            head.Add(eye, new Vector3(-0.32f, 0.18f, fz), Vector3.zero, new Vector3(0.1f, 0.14f, 0.05f), "ink", false);
            head.Add(eye, new Vector3(0.32f, 0.18f, fz), Vector3.zero, new Vector3(0.1f, 0.14f, 0.05f), "ink", false);
            head.Add(eye, new Vector3(-0.29f, 0.23f, fz - 0.04f), Vector3.zero, new Vector3(0.035f, 0.04f, 0.02f), "white", false);
            head.Add(eye, new Vector3(0.35f, 0.23f, fz - 0.04f), Vector3.zero, new Vector3(0.035f, 0.04f, 0.02f), "white", false);
            head.Add(eye, new Vector3(-0.56f, -0.08f, fz + 0.03f), Vector3.zero, new Vector3(0.16f, 0.1f, 0.04f), "cheek", false);
            head.Add(eye, new Vector3(0.56f, -0.08f, fz + 0.03f), Vector3.zero, new Vector3(0.16f, 0.1f, 0.04f), "cheek", false);
            var smile = new Vector3[9];
            for (int i = 0; i < 9; i++) { float a = Mathf.Lerp(205f, 335f, i / 8f) * Mathf.Deg2Rad; smile[i] = new Vector3(Mathf.Cos(a) * 0.28f, 0.02f + Mathf.Sin(a) * 0.22f, fz - 0.005f); }
            head.Add(G.Tube(smile, G.Taper(9, 0.03f, 0.03f), 6), Vector3.zero, Vector3.zero, Vector3.one, "ink", false);
            var headGo = head.Build("Big_Sun_Head", LM);
            Child(root, headGo, new Vector3(0.12f, 6.95f, -0.3f), new Vector3(-8, 0, 0));
            headGo.AddComponent<SphereCollider>().radius = 1.5f;
            WWAssets.SavePrefab(root, LP + "Big_Sun.prefab");
        }

        // ---------------------------------------------------------------- Threadwell (wishing well)
        static void Threadwell()
        {
            var md = new WWModel();
            md.Add(G.Lathe(new[] { new Vector2(0, 0.05f), new Vector2(1.12f, 0.05f), new Vector2(1.12f, 0.05f), new Vector2(1.12f, 0.95f), new Vector2(1.12f, 0.95f), new Vector2(0.9f, 0.95f), new Vector2(0.9f, 0.95f), new Vector2(0.9f, 0.3f) }, 24), Vector3.zero, Vector3.zero, Vector3.one, "stone_dark");
            md.Add(G.Disc(0.9f, 24), new Vector3(0, 0.3f, 0), Vector3.zero, Vector3.one, "water_deep", false);
            md.AddMat(G.Disc(0.9f, 24), new Vector3(0, 0.55f, 0), Vector3.zero, Vector3.one, WWMat.Get("M_Water"));
            var r = new System.Random(7);
            string[] sc = { "stone", "stone_warm", "stone_dark", "stone" };
            for (int course = 0; course < 3; course++)
            {
                int n = 11;
                for (int i = 0; i < n; i++)
                {
                    float a = (i + course * 0.5f) / n * 360f;
                    Vector3 dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                    float s = 0.42f + (float)r.NextDouble() * 0.08f;
                    md.Add(G.Blob(course * 20 + i, 2, 0.12f, 1.8f), dir * 1.2f + Vector3.up * (0.2f + course * 0.32f), new Vector3(0, a + 90, 0), new Vector3(s * 0.75f, 0.2f, s * 0.45f), sc[(i + course) % sc.Length]);
                }
            }
            var post = G.Box(new Vector3(0.18f, 2.3f, 0.18f), 0.03f);
            md.Add(post, new Vector3(-1.05f, 1.2f, 0), Vector3.zero, Vector3.one, "wood_dark");
            md.Add(post, new Vector3(1.05f, 1.2f, 0), Vector3.zero, Vector3.one, "wood_dark");
            md.Add(G.Cylinder(0.12f, 0.12f, 2.3f, 12), new Vector3(-1.15f, 1.95f, 0), new Vector3(0, 0, -90), Vector3.one, "wood_light");
            md.Add(G.Box(new Vector3(0.06f, 0.35f, 0.06f)), new Vector3(1.25f, 1.82f, 0), Vector3.zero, Vector3.one, "wood_dark");
            md.Add(G.Cylinder(0.035f, 0.035f, 0.25f, 6), new Vector3(1.25f, 1.65f, 0), new Vector3(90, 0, 0), Vector3.one, "wood_light");
            md.Add(G.Tube(new[] { new Vector3(0, 1.9f, 0), new Vector3(0, 1.5f, 0), new Vector3(0, 1.22f, 0) }, new[] { 0.03f, 0.03f, 0.03f }, 6, false, false), Vector3.zero, Vector3.zero, Vector3.one, "rope");
            md.Add(G.Torus(0.13f, 0.03f, 14, 5), new Vector3(0, 1.92f, 0), new Vector3(90, 0, 0), Vector3.one, "rope");
            md.Add(G.Lathe(new[] { new Vector2(0, 0), new Vector2(0.18f, 0), new Vector2(0.18f, 0), new Vector2(0.23f, 0.32f), new Vector2(0.23f, 0.32f), new Vector2(0.2f, 0.32f), new Vector2(0.2f, 0.32f), new Vector2(0.16f, 0.05f) }, 14), new Vector3(0, 0.9f, 0), Vector3.zero, Vector3.one, "wood");
            md.Add(G.Torus(0.205f, 0.02f, 14, 4), new Vector3(0, 1.18f, 0), new Vector3(90, 0, 0), Vector3.one, "metal");
            md.Add(G.Tube(new[] { new Vector3(-0.22f, 1.22f, 0), new Vector3(0, 1.36f, 0), new Vector3(0.22f, 1.22f, 0) }, new[] { 0.015f, 0.015f, 0.015f }, 4, false, false), Vector3.zero, Vector3.zero, Vector3.one, "metal");
            GableRoof(md, new Vector3(0, 2.35f, 0), 2.9f, 2.4f, 34f, 0.1f, WWMat.Get("M_Roof_Red"), "wood_dark");
            Gable(md, new Vector3(-1.05f, 2.35f, 0), 2.2f, 0.74f, 0.08f, WWMat.Get("M_Wood"), 90f);
            Gable(md, new Vector3(1.05f, 2.35f, 0), 2.2f, 0.74f, 0.08f, WWMat.Get("M_Wood"), 90f);
            var go = md.Build("Threadwell", LM);
            var cc = go.AddComponent<CapsuleCollider>(); cc.center = new Vector3(0, 1.2f, 0); cc.radius = 1.35f; cc.height = 2.6f;
            WWAssets.SavePrefab(go, LP + "Threadwell.prefab");
        }

        // ---------------------------------------------------------------- Bramble's shed
        static void Shed()
        {
            var md = new WWModel();
            float W = 4.2f, D = 3.2f, H = 2.4f, t = 0.12f;
            var wood = WWMat.Get("M_Wood"); var woodDk = WWMat.Get("M_Wood_Dark");
            md.Add(G.Box(new Vector3(W + 0.4f, 0.4f, D + 0.4f), 0.05f), new Vector3(0, 0.0f, 0), Vector3.zero, Vector3.one, "stone_dark");
            md.AddMat(G.Box(new Vector3(W, H, t)), new Vector3(0, H * 0.5f + 0.2f, -D * 0.5f), Vector3.zero, Vector3.one, wood);
            md.AddMat(G.Box(new Vector3(W, H, t)), new Vector3(0, H * 0.5f + 0.2f, D * 0.5f), Vector3.zero, Vector3.one, wood);
            md.AddMat(G.Box(new Vector3(t, H, D)), new Vector3(-W * 0.5f, H * 0.5f + 0.2f, 0), Vector3.zero, Vector3.one, wood);
            md.AddMat(G.Box(new Vector3(t, H, D)), new Vector3(W * 0.5f, H * 0.5f + 0.2f, 0), Vector3.zero, Vector3.one, wood);
            var corner = G.Box(new Vector3(0.2f, H + 0.1f, 0.2f), 0.03f);
            for (int i = 0; i < 4; i++) md.Add(corner, new Vector3((i % 2 == 0 ? -1 : 1) * W * 0.5f, H * 0.5f + 0.2f, (i < 2 ? -1 : 1) * D * 0.5f), Vector3.zero, Vector3.one, "wood_dark");
            // door (double) with frame
            md.AddMat(G.Box(new Vector3(1.3f, 1.9f, 0.08f)), new Vector3(-0.6f, 1.15f, -D * 0.5f - 0.06f), Vector3.zero, Vector3.one, woodDk);
            md.Add(G.Box(new Vector3(1.5f, 0.12f, 0.14f), 0.02f), new Vector3(-0.6f, 2.12f, -D * 0.5f - 0.06f), Vector3.zero, Vector3.one, "wood_light");
            md.Add(G.Box(new Vector3(0.1f, 1.9f, 0.14f), 0.02f), new Vector3(-1.3f, 1.15f, -D * 0.5f - 0.06f), Vector3.zero, Vector3.one, "wood_light");
            md.Add(G.Box(new Vector3(0.1f, 1.9f, 0.14f), 0.02f), new Vector3(0.1f, 1.15f, -D * 0.5f - 0.06f), Vector3.zero, Vector3.one, "wood_light");
            md.Add(G.Box(new Vector3(0.05f, 1.85f, 0.1f)), new Vector3(-0.6f, 1.15f, -D * 0.5f - 0.1f), Vector3.zero, Vector3.one, "wood_dark");
            md.Add(G.Box(new Vector3(1.28f, 0.08f, 0.1f)), new Vector3(-0.6f, 1.15f, -D * 0.5f - 0.1f), new Vector3(0, 0, 52), Vector3.one, "wood_light");
            md.Add(G.Icosphere(1), new Vector3(-0.45f, 1.15f, -D * 0.5f - 0.14f), Vector3.zero, Vector3.one * 0.05f, "metal");
            Window(md, new Vector3(1.15f, 1.55f, -D * 0.5f - 0.07f), 0, 0.9f, 0.7f, "wood_light");
            Window(md, new Vector3(W * 0.5f + 0.07f, 1.55f, 0), 90, 0.9f, 0.7f, "wood_light");
            // flower box under the front window
            md.Add(G.Box(new Vector3(1.1f, 0.22f, 0.25f), 0.03f), new Vector3(1.15f, 1.08f, -D * 0.5f - 0.2f), Vector3.zero, Vector3.one, "wood_dark");
            var ball = G.Icosphere(1);
            for (int i = 0; i < 7; i++) md.Add(ball, new Vector3(0.7f + i * 0.15f, 1.24f + (i % 2) * 0.04f, -D * 0.5f - 0.2f), Vector3.zero, Vector3.one * 0.08f, i % 3 == 0 ? "flower_pink" : i % 3 == 1 ? "flower_yellow" : "leaf_green");
            // gables + roof
            Gable(md, new Vector3(-W * 0.5f, H + 0.2f, 0), D, D * 0.5f * Mathf.Tan(30f * Mathf.Deg2Rad), t, wood, 90f);
            Gable(md, new Vector3(W * 0.5f, H + 0.2f, 0), D, D * 0.5f * Mathf.Tan(30f * Mathf.Deg2Rad), t, wood, 90f);
            GableRoof(md, new Vector3(0, H + 0.2f, 0), W + 0.6f, D + 0.9f, 30f, 0.14f, WWMat.Get("M_Roof_Green"), "wood_dark");
            var go = md.Build("Brambles_Shed", BM);
            var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 1.5f, 0); bc.size = new Vector3(W + 0.3f, 3f, D + 0.3f);
            Nest(go, "Props/Barrel", new Vector3(2.55f, 0.15f, -1.2f), 20);
            Nest(go, "Props/Crate", new Vector3(2.6f, 0.15f, -0.2f), 10);
            Nest(go, "Props/Crate", new Vector3(2.55f, 0.65f, -0.25f), 35, 0.8f);
            Nest(go, "Props/Flowerpot_Small", new Vector3(-1.75f, 0.2f, -2.05f), 0);
            Nest(go, "Props/Flowerpot_Purple", new Vector3(0.45f, 0.2f, -2.1f), 0);
            Nest(go, "Props/Flowerpot_Small", new Vector3(-2.6f, 0.0f, -1.6f), 70, 0.85f);
            WWAssets.SavePrefab(go, BP + "Brambles_Shed.prefab");
        }

        // ---------------------------------------------------------------- Fen's house
        static void FenHouse()
        {
            var md = new WWModel();
            float W = 4.6f, D = 4.0f, H = 2.8f;
            var plaster = WWMat.Get("M_Plaster");
            md.Add(G.Box(new Vector3(W + 0.3f, 0.45f, D + 0.3f), 0.06f), new Vector3(0, 0.05f, 0), Vector3.zero, Vector3.one, "stone");
            md.AddMat(G.Box(new Vector3(W, H, D)), new Vector3(0, H * 0.5f + 0.25f, 0), Vector3.zero, Vector3.one, plaster);
            Gable(md, new Vector3(0, H + 0.25f, -D * 0.5f + 0.06f), W, 1.6f, 0.12f, plaster);
            Gable(md, new Vector3(0, H + 0.25f, D * 0.5f - 0.06f), W, 1.6f, 0.12f, plaster);
            // roof ridge along Z
            // build roof with ridge along X then rotate parts via matrix
            float half = (W + 0.7f) * 0.5f, pitch = 36f;
            float slab = half / Mathf.Cos(pitch * Mathf.Deg2Rad), rise = half * Mathf.Tan(pitch * Mathf.Deg2Rad);
            var rbox = G.Box(new Vector3(slab, 0.16f, D + 0.7f));
            md.AddMat(rbox, new Vector3(-half * 0.5f, H + 0.25f + rise * 0.5f, 0), new Vector3(0, 0, pitch), Vector3.one, WWMat.Get("M_Roof_Plum"));
            md.AddMat(rbox, new Vector3(half * 0.5f, H + 0.25f + rise * 0.5f, 0), new Vector3(0, 0, -pitch), Vector3.one, WWMat.Get("M_Roof_Plum"));
            md.Add(G.Cylinder(0.13f, 0.13f, D + 0.8f, 8), new Vector3(0, H + 0.3f + rise, -(D + 0.8f) * 0.5f), new Vector3(90, 0, 0), Vector3.one, "wood_dark");
            // chimney
            md.Add(G.Box(new Vector3(0.6f, 1.6f, 0.6f), 0.05f), new Vector3(1.2f, H + 1.4f, 0.8f), Vector3.zero, Vector3.one, "stone_warm");
            md.Add(G.Box(new Vector3(0.72f, 0.14f, 0.72f), 0.03f), new Vector3(1.2f, H + 2.2f, 0.8f), Vector3.zero, Vector3.one, "stone_dark");
            // door with rounded top
            md.AddMat(G.Box(new Vector3(1.0f, 1.7f, 0.1f)), new Vector3(-0.6f, 1.1f, -D * 0.5f - 0.04f), Vector3.zero, Vector3.one, WWMat.Get("M_Wood_Door"));
            md.AddMat(G.Cylinder(0.5f, 0.5f, 0.1f, 16), new Vector3(-0.6f, 1.95f, -D * 0.5f - 0.09f), new Vector3(90, 0, 0), Vector3.one, WWMat.Get("M_Wood_Door"));
            md.Add(G.Icosphere(1), new Vector3(-0.25f, 1.1f, -D * 0.5f - 0.12f), Vector3.zero, Vector3.one * 0.05f, "flower_yellow");
            md.Add(G.Box(new Vector3(1.4f, 0.15f, 0.6f), 0.04f), new Vector3(-0.6f, 0.2f, -D * 0.5f - 0.35f), Vector3.zero, Vector3.one, "stone_warm");
            // windows with flower boxes
            Window(md, new Vector3(1.05f, 1.6f, -D * 0.5f - 0.03f), 0, 0.9f, 0.8f, "white");
            Window(md, new Vector3(-W * 0.5f - 0.03f, 1.6f, 0.3f), 90, 0.9f, 0.8f, "white");
            Window(md, new Vector3(W * 0.5f + 0.03f, 1.6f, 0.3f), 90, 0.9f, 0.8f, "white");
            var ball = G.Icosphere(1);
            md.Add(G.Box(new Vector3(1.1f, 0.22f, 0.26f), 0.03f), new Vector3(1.05f, 1.08f, -D * 0.5f - 0.17f), Vector3.zero, Vector3.one, "terracotta");
            for (int i = 0; i < 7; i++) md.Add(ball, new Vector3(0.6f + i * 0.15f, 1.24f + (i % 2) * 0.05f, -D * 0.5f - 0.17f), Vector3.zero, Vector3.one * 0.085f, i % 2 == 0 ? "flower_red" : "leaf_green");
            var go = md.Build("Fens_House", BM);
            var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 1.8f, 0); bc.size = new Vector3(W + 0.2f, 3.6f, D + 0.2f);
            Nest(go, "Vegetation/Bush_Flowering", new Vector3(-2.0f, 0.1f, -2.5f), 0, 0.6f);
            Nest(go, "Vegetation/Bush_A", new Vector3(2.6f, 0.0f, -2.2f), 40, 0.7f);
            Nest(go, "Props/Flowerpot_Small", new Vector3(0.15f, 0.25f, -2.45f), 0);
            WWAssets.SavePrefab(go, BP + "Fens_House.prefab");
        }

        // ---------------------------------------------------------------- Pip's treehouse
        static void Treehouse()
        {
            var md = new WWModel();
            var trunkPath = G.Curve(new[] { Vector3.zero, new Vector3(0.2f, 3f, 0.1f), new Vector3(-0.1f, 6.5f, 0), new Vector3(0.1f, 9.5f, 0.2f) }, 6);
            md.Add(G.Tube(trunkPath, G.Taper(trunkPath.Length, 0.62f, 0.38f), 14, false, true), Vector3.zero, Vector3.zero, Vector3.one, "trunk");
            md.Add(G.Cylinder(1.15f, 0.62f, 0.8f, 14, false), new Vector3(0, -0.15f, 0), Vector3.zero, Vector3.one, "trunk_dark");
            for (int b = 0; b < 3; b++)
            {
                float a = b * 120f + 30f;
                Vector3 d = Quaternion.Euler(0, a, 0) * Vector3.forward;
                Vector3 s0 = new Vector3(0, 7.5f + b * 0.4f, 0);
                md.Add(G.Tube(new[] { s0, s0 + d * 1.4f + Vector3.up * 0.9f, s0 + d * 2.4f + Vector3.up * 1.6f }, new[] { 0.3f, 0.2f, 0.12f }, 8, false, true), Vector3.zero, Vector3.zero, Vector3.one, "trunk");
            }
            G.Lumps = 10;
            md.Add(G.Puffy(71, 3, 0.12f, 1.2f, 0.5f), new Vector3(0, 10.4f, 0), new Vector3(0, 20, 0), new Vector3(3.8f, 3.2f, 3.8f), "leaf_green");
            md.Add(G.Puffy(73, 3, 0.14f, 1.4f, 0.45f), new Vector3(2.4f, 9.6f, 0.8f), Vector3.zero, new Vector3(2.2f, 2.0f, 2.2f), "leaf_green2");
            md.Add(G.Puffy(79, 3, 0.14f, 1.4f, 0.45f), new Vector3(-2.3f, 9.8f, -0.6f), Vector3.zero, new Vector3(2.3f, 2.0f, 2.3f), "leaf_olive");
            md.Add(G.Puffy(83, 3, 0.14f, 1.4f, 0.45f), new Vector3(0.4f, 9.4f, 2.4f), Vector3.zero, new Vector3(2.0f, 1.8f, 2.0f), "leaf_green");
            G.Lumps = 0;
            // platform
            float py = 5.2f;
            md.Add(G.Cylinder(2.3f, 2.3f, 0.22f, 20), new Vector3(0, py, 0), Vector3.zero, Vector3.one, "wood");
            md.Add(G.Torus(2.3f, 0.06f, 32, 5), new Vector3(0, py + 0.95f, 0), new Vector3(90, 0, 0), Vector3.one, "wood_light");
            var rp = G.Box(new Vector3(0.09f, 0.95f, 0.09f));
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * 360f;
                if (a > 150 && a < 200) continue; // ladder gap on -z side
                md.Add(rp, Quaternion.Euler(0, a, 0) * new Vector3(0, 0, 2.3f) + Vector3.up * (py + 0.5f), new Vector3(0, a, 0), Vector3.one, "wood_dark");
            }
            // supports
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f + 60f; Vector3 d = Quaternion.Euler(0, a, 0) * Vector3.forward;
                md.Add(G.Tube(new[] { d * 0.4f + Vector3.up * (py - 1.8f), d * 1.9f + Vector3.up * py }, new[] { 0.1f, 0.1f }, 6), Vector3.zero, Vector3.zero, Vector3.one, "wood_dark");
            }
            // little hut on platform
            var hutWood = WWMat.Get("M_Wood_Light");
            Vector3 hc = new Vector3(0.6f, py + 0.11f, 0.6f);
            md.AddMat(G.Box(new Vector3(1.8f, 1.6f, 1.6f)), hc + new Vector3(0, 0.8f, 0), new Vector3(0, -20, 0), Vector3.one, hutWood);
            Window(md, hc + Quaternion.Euler(0, -20, 0) * new Vector3(0.3f, 0.95f, -0.83f), -20, 0.55f, 0.5f, "wood_dark");
            md.AddMat(G.Box(new Vector3(0.55f, 1.0f, 0.06f)), hc + Quaternion.Euler(0, -20, 0) * new Vector3(-0.45f, 0.55f, -0.82f), new Vector3(0, -20, 0), Vector3.one, WWMat.Get("M_Wood_Dark"));
            md.AddMat(G.Cone(1.55f, 1.2f, 4), hc + Vector3.up * 1.6f, new Vector3(0, 25, 0), new Vector3(1.0f, 1f, 0.95f), WWMat.Get("M_Roof_Green"));
            md.Add(G.Cylinder(0.03f, 0.03f, 1.2f, 6), hc + Vector3.up * 2.6f, Vector3.zero, Vector3.one, "wood_dark");
            md.Add(G.Box(new Vector3(0.5f, 0.3f, 0.03f)), hc + new Vector3(0.27f, 3.6f, 0), Vector3.zero, Vector3.one, "flag", false);
            // ladder
            float lz = -2.2f;
            var rail = G.Box(new Vector3(0.09f, py + 1.0f, 0.09f), 0.02f);
            var ladderRot = new Vector3(14, 0, 0);
            Vector3 lbase = new Vector3(0, (py + 1f) * 0.5f, lz - 0.55f);
            md.Add(rail, lbase + new Vector3(-0.32f, 0, 0), ladderRot, Vector3.one, "tool_red");
            md.Add(rail, lbase + new Vector3(0.32f, 0, 0), ladderRot, Vector3.one, "tool_red");
            var rung = G.Box(new Vector3(0.66f, 0.06f, 0.07f));
            var lq = Quaternion.Euler(ladderRot);
            for (int i = 0; i < 12; i++)
            {
                float y = -((py + 1f) * 0.5f) + 0.3f + i * 0.48f;
                md.Add(rung, lbase + lq * new Vector3(0, y, 0), ladderRot, Vector3.one, "wood_light");
            }
            var go = md.Build("Pips_Treehouse", LM);
            var cc = go.AddComponent<CapsuleCollider>(); cc.center = new Vector3(0, 3f, 0); cc.radius = 0.7f; cc.height = 6f;
            WWAssets.SavePrefab(go, LP + "Pips_Treehouse.prefab");
        }

        // ---------------------------------------------------------------- Pond (water + edge dressing)
        static void Pond()
        {
            var root = new GameObject("Pond");
            var water = new WWModel();
            water.AddMat(G.Disc(1f, 48), Vector3.zero, Vector3.zero, new Vector3(6.6f, 1f, 4.6f), WWMat.Get("M_Water"));
            Child(root, water.Build("Pond_Water", LM), Vector3.zero, Vector3.zero);
            var edge = new WWModel();
            var r = new System.Random(31);
            string[] sc = { "stone", "stone_warm", "stone_dark" };
            for (int i = 0; i < 26; i++)
            {
                float a = i / 26f * Mathf.PI * 2 + (float)r.NextDouble() * 0.12f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 6.75f, -0.05f, Mathf.Sin(a) * 4.75f);
                float s = 0.35f + (float)r.NextDouble() * 0.4f;
                edge.Add(G.Blob(400 + i, 2, 0.25f, 1.3f, 0.2f), p, new Vector3(0, (float)r.NextDouble() * 360, 0), new Vector3(s * 1.3f, s * 0.6f, s), sc[i % 3]);
            }
            Child(root, edge.Build("Pond_Edge_Rocks", LM), Vector3.zero, Vector3.zero);
            for (int i = 0; i < 9; i++)
            {
                float a = (float)r.NextDouble() * Mathf.PI * 2, d = 0.25f + (float)r.NextDouble() * 0.6f;
                Nest(root, i % 3 == 0 ? "Vegetation/Lily_Pad_Flower" : "Vegetation/Lily_Pad", new Vector3(Mathf.Cos(a) * 6.6f * d, 0.02f, Mathf.Sin(a) * 4.6f * d), (float)r.NextDouble() * 360, 0.8f + (float)r.NextDouble() * 0.5f);
            }
            Nest(root, "Vegetation/Reeds", new Vector3(-5.6f, -0.2f, 2.2f), 0);
            Nest(root, "Vegetation/Reeds", new Vector3(5.9f, -0.2f, -1.6f), 90, 1.2f);
            Nest(root, "Vegetation/Reeds", new Vector3(2.5f, -0.2f, 4.1f), 45, 0.9f);
            WWAssets.SavePrefab(root, LP + "Pond.prefab");
        }

        // ---------------------------------------------------------------- Beehive
        static void Beehive()
        {
            var md = new WWModel();
            md.Add(G.Lathe(new[] { new Vector2(0, -0.2f), new Vector2(2.75f, -0.2f), new Vector2(2.6f, 0.06f), new Vector2(2.2f, 0.26f), new Vector2(1.4f, 0.38f), new Vector2(0, 0.42f) }, 40), new Vector3(0, -0.05f, 0), Vector3.zero, Vector3.one, "leaf_green2");
            md.Add(G.Cylinder(0.55f, 0.5f, 0.6f, 14), new Vector3(0, 0.3f, 0), Vector3.zero, Vector3.one, "trunk");
            md.Add(G.Disc(0.5f, 14), new Vector3(0, 0.905f, 0), Vector3.zero, Vector3.one, "wood_light", false);
            float[] R = { 0.62f, 0.66f, 0.64f, 0.58f, 0.48f, 0.34f, 0.18f };
            for (int i = 0; i < R.Length; i++)
                md.Add(G.Torus(R[i] - 0.1f, 0.13f, 24, 8), new Vector3(0, 1.0f + i * 0.2f, 0), new Vector3(90, 0, 0), Vector3.one, i % 2 == 0 ? "hive" : "hive_dark");
            md.Add(G.Lathe(new[] { new Vector2(0, 0.95f), new Vector2(0.6f, 0.95f), new Vector2(0.6f, 0.95f), new Vector2(0.6f, 1.9f), new Vector2(0.2f, 2.3f), new Vector2(0, 2.3f) }, 18), Vector3.zero, Vector3.zero, Vector3.one, "hive_dark");
            md.Add(G.Icosphere(2), new Vector3(0, 2.3f, 0), Vector3.zero, new Vector3(0.14f, 0.1f, 0.14f), "hive");
            md.Add(G.Icosphere(2), new Vector3(0, 1.15f, -0.64f), Vector3.zero, new Vector3(0.14f, 0.1f, 0.05f), "ink", false);
            var go = md.Build("Beehive", LM);
            var cc = go.AddComponent<CapsuleCollider>(); cc.center = new Vector3(0, 1.1f, 0); cc.radius = 0.7f; cc.height = 2.4f;
            var r = new System.Random(5);
            string[] fl = { "Vegetation/Flower_Daisy_White", "Vegetation/Flower_Tulip_Red", "Vegetation/Flower_Cluster_Pink", "Vegetation/Flower_Tulip_Yellow", "Vegetation/Flower_Daisy_Pink", "Vegetation/Flower_Cluster_Blue" };
            for (int i = 0; i < 30; i++)
            {
                float a = i / 30f * Mathf.PI * 2 + (float)r.NextDouble() * 0.15f;
                float d = 1.4f + (float)r.NextDouble() * 1.0f;
                float y = Mathf.Lerp(0.3f, 0.05f, (d - 1.4f) / 1.2f);
                Nest(go, fl[i % fl.Length], new Vector3(Mathf.Cos(a) * d, y, Mathf.Sin(a) * d), (float)r.NextDouble() * 360, 1.1f + (float)r.NextDouble() * 0.5f);
            }
            WWAssets.SavePrefab(go, LP + "Beehive.prefab");
        }

        static void Bee()
        {
            var md = new WWModel();
            var s = G.Icosphere(2);
            md.Add(s, Vector3.zero, Vector3.zero, new Vector3(0.09f, 0.08f, 0.13f), "bee_yellow", false);
            md.Add(G.Torus(0.075f, 0.022f, 12, 4), new Vector3(0, 0, 0.02f), Vector3.zero, new Vector3(1.05f, 1f, 1f), "ink", false);
            md.Add(G.Torus(0.06f, 0.02f, 12, 4), new Vector3(0, 0, 0.08f), Vector3.zero, Vector3.one, "ink", false);
            md.Add(s, new Vector3(0, 0.01f, -0.12f), Vector3.zero, Vector3.one * 0.055f, "ink", false);
            md.Add(s, new Vector3(-0.07f, 0.08f, 0), new Vector3(0, 0, 30), new Vector3(0.07f, 0.01f, 0.05f), "white", false);
            md.Add(s, new Vector3(0.07f, 0.08f, 0), new Vector3(0, 0, -30), new Vector3(0.07f, 0.01f, 0.05f), "white", false);
            WWAssets.SavePrefab(md.Build("Bee", LM), LP + "Bee.prefab");
        }

        // ---------------------------------------------------------------- Flower gate
        static void FlowerGate()
        {
            var md = new WWModel();
            var post = G.Box(new Vector3(0.32f, 3.3f, 0.32f), 0.05f);
            md.Add(post, new Vector3(-1.7f, 1.65f, 0), Vector3.zero, Vector3.one, "wood");
            md.Add(post, new Vector3(1.7f, 1.65f, 0), Vector3.zero, Vector3.one, "wood");
            md.Add(G.Box(new Vector3(0.5f, 0.2f, 0.5f), 0.04f), new Vector3(-1.7f, 0.1f, 0), Vector3.zero, Vector3.one, "stone");
            md.Add(G.Box(new Vector3(0.5f, 0.2f, 0.5f), 0.04f), new Vector3(1.7f, 0.1f, 0), Vector3.zero, Vector3.one, "stone");
            md.Add(G.Torus(1.7f, 0.17f, 36, 8, 180f), new Vector3(0, 3.3f, 0), Vector3.zero, Vector3.one, "roof_plum");
            md.Add(G.Torus(1.7f, 0.1f, 36, 6, 180f), new Vector3(0, 3.3f, 0.22f), Vector3.zero, Vector3.one, "leaf_deep");
            var petal = G.Blob(9, 1, 0.05f, 1f);
            var leaf = G.Blob(19, 2, 0.12f, 2f);
            var r = new System.Random(3);
            string[] pc = { "white", "flower_yellow", "flower_pink", "cream", "flower_orange" };
            for (int i = 0; i <= 10; i++)
            {
                float a = i / 10f * Mathf.PI;
                Vector3 p = new Vector3(Mathf.Cos(a) * 1.7f, 3.3f + Mathf.Sin(a) * 1.7f, -0.2f);
                float fs = 0.32f + (float)r.NextDouble() * 0.16f;
                string col = pc[i % pc.Length];
                for (int k = 0; k < 7; k++)
                {
                    var q = Quaternion.Euler(0, 0, k / 7f * 360f);
                    md.Add(petal, Matrix4x4.TRS(p + q * new Vector3(0, fs * 0.55f, 0), q, new Vector3(fs * 0.32f, fs * 0.55f, fs * 0.1f)), col, false);
                }
                md.Add(G.Icosphere(1), p + new Vector3(0, 0, -0.05f), Vector3.zero, new Vector3(fs * 0.25f, fs * 0.25f, fs * 0.12f), col == "flower_yellow" ? "flower_orange" : "flower_yellow", false);
                md.Add(leaf, p + new Vector3(((float)r.NextDouble() - 0.5f) * 0.5f, ((float)r.NextDouble() - 0.5f) * 0.5f, 0.1f), new Vector3(0, 0, (float)r.NextDouble() * 360), new Vector3(0.28f, 0.16f, 0.18f), "leaf_green");
            }
            for (int i = 0; i < 9; i++)
            {
                float y = 0.5f + i * 0.33f; float side = i % 2 == 0 ? -1.7f : 1.7f;
                md.Add(leaf, new Vector3(side + ((float)r.NextDouble() - 0.5f) * 0.3f, y, -0.18f), new Vector3(0, 0, (float)r.NextDouble() * 360), new Vector3(0.22f, 0.14f, 0.12f), i % 3 == 0 ? "leaf_green2" : "leaf_green");
                md.Add(leaf, new Vector3(-side + ((float)r.NextDouble() - 0.5f) * 0.3f, y + 0.15f, -0.18f), new Vector3(0, 0, (float)r.NextDouble() * 360), new Vector3(0.2f, 0.13f, 0.12f), "leaf_green");
            }
            // hanging sign
            md.Add(G.Box(new Vector3(2.4f, 0.62f, 0.08f), 0.03f), new Vector3(0, 2.75f, -0.05f), Vector3.zero, Vector3.one, "wood_dark");
            md.Add(G.Box(new Vector3(2.25f, 0.5f, 0.03f)), new Vector3(0, 2.75f, -0.1f), Vector3.zero, Vector3.one, "sign_board", false);
            md.Add(G.Tube(new[] { new Vector3(-0.9f, 3.1f, -0.05f), new Vector3(-0.9f, 3.45f, -0.05f) }, new[] { 0.02f, 0.02f }, 4), Vector3.zero, Vector3.zero, Vector3.one, "rope");
            md.Add(G.Tube(new[] { new Vector3(0.9f, 3.1f, -0.05f), new Vector3(0.9f, 3.45f, -0.05f) }, new[] { 0.02f, 0.02f }, 4), Vector3.zero, Vector3.zero, Vector3.one, "rope");
            var go = md.Build("Flower_Gate", LM);
            var b1 = go.AddComponent<BoxCollider>(); b1.center = new Vector3(-1.7f, 1.65f, 0); b1.size = new Vector3(0.4f, 3.3f, 0.4f);
            var b2 = go.AddComponent<BoxCollider>(); b2.center = new Vector3(1.7f, 1.65f, 0); b2.size = new Vector3(0.4f, 3.3f, 0.4f);
            var txt = AddText(go, "Threadwell Green", new Vector3(0, 2.75f, -0.125f), 3.2f, new Color(0.62f, 0.24f, 0.36f), 2.2f);
            var txtBack = AddText(go, "Threadwell Green", new Vector3(0, 2.75f, 0.02f), 3.2f, new Color(0.62f, 0.24f, 0.36f), 2.2f);
            txtBack.transform.localEulerAngles = new Vector3(0, 180, 0);
            md = null;
            // back board face
            var back = new WWModel();
            back.Add(G.Box(new Vector3(2.25f, 0.5f, 0.02f)), new Vector3(0, 2.75f, 0.0f), Vector3.zero, Vector3.one, "sign_board", false);
            Child(go, back.Build("Flower_Gate_SignBack", LM), Vector3.zero, Vector3.zero);
            WWAssets.SavePrefab(go, LP + "Flower_Gate.prefab");
        }

        // ---------------------------------------------------------------- Compost & mud
        static void Compost()
        {
            var md = new WWModel();
            var wood = WWMat.Get("M_Wood");
            for (int b = 0; b < 3; b++)
            {
                float x = (b - 1) * 1.35f;
                md.AddMat(G.Box(new Vector3(1.3f, 0.7f, 0.08f)), new Vector3(x, 0.35f, 0.6f), Vector3.zero, Vector3.one, wood);
                md.AddMat(G.Box(new Vector3(1.3f, 0.35f, 0.08f)), new Vector3(x, 0.18f, -0.6f), Vector3.zero, Vector3.one, wood);
                md.Add(G.Blob(b + 300, 2, 0.2f, 2f, 0.3f), new Vector3(x, 0.25f, 0), Vector3.zero, new Vector3(0.6f, 0.4f, 0.55f), b == 2 ? "hay" : "soil");
                if (b == 0) for (int k = 0; k < 6; k++) md.Add(G.Blob(k + 320, 1, 0.2f, 2f), new Vector3(x + (k % 3 - 1) * 0.25f, 0.6f, (k / 3 - 0.5f) * 0.3f), new Vector3(0, k * 50, 0), new Vector3(0.12f, 0.05f, 0.08f), k % 2 == 0 ? "leaf_green2" : "flower_orange");
            }
            var div = G.Box(new Vector3(0.1f, 0.75f, 1.3f), 0.02f);
            for (int b = 0; b < 4; b++) md.Add(div, new Vector3(-2.02f + b * 1.35f, 0.37f, 0), Vector3.zero, Vector3.one, "wood_dark");
            // shovel stuck in the soil
            md.Add(G.Cylinder(0.035f, 0.035f, 1.1f, 6), new Vector3(1.4f, 0.3f, -0.1f), new Vector3(0, 0, -15), Vector3.one, "wood_light");
            md.Add(G.Box(new Vector3(0.28f, 0.34f, 0.03f), 0.01f), new Vector3(1.39f, 0.22f, -0.1f), new Vector3(0, 0, -15), Vector3.one, "metal");
            // mud puddle
            md.AddMat(G.Blob(41, 3, 0.1f, 1.5f), new Vector3(0.5f, -0.04f, -2.0f), Vector3.zero, new Vector3(1.7f, 0.07f, 1.1f), WWMat.Get("M_Mud"));
            var go = md.Build("Compost_And_Mud", LM);
            var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.4f, 0); bc.size = new Vector3(4.2f, 0.8f, 1.4f);
            WWAssets.SavePrefab(go, LP + "Compost_And_Mud.prefab");
        }

        // ---------------------------------------------------------------- Greenhouse
        static void Greenhouse()
        {
            var md = new WWModel();
            float W = 4.2f, L = 6.0f, H = 2.1f, pitch = 38f;
            md.Add(G.Box(new Vector3(W + 0.3f, 0.35f, L + 0.3f), 0.05f), new Vector3(0, 0.05f, 0), Vector3.zero, Vector3.one, "stone_warm");
            md.Add(G.Box(new Vector3(W - 0.1f, 0.02f, L - 0.1f)), new Vector3(0, 0.23f, 0), Vector3.zero, Vector3.one, "stone", false);
            md.Add(G.Box(new Vector3(W, 0.5f, 0.12f)), new Vector3(0, 0.45f, -L * 0.5f), Vector3.zero, Vector3.one, "white");
            md.Add(G.Box(new Vector3(W, 0.5f, 0.12f)), new Vector3(0, 0.45f, L * 0.5f), Vector3.zero, Vector3.one, "white");
            md.Add(G.Box(new Vector3(0.12f, 0.5f, L)), new Vector3(-W * 0.5f, 0.45f, 0), Vector3.zero, Vector3.one, "white");
            md.Add(G.Box(new Vector3(0.12f, 0.5f, L)), new Vector3(W * 0.5f, 0.45f, 0), Vector3.zero, Vector3.one, "white");
            var glass = WWMat.Get("M_Glass");
            float half = W * 0.5f, rise = half * Mathf.Tan(pitch * Mathf.Deg2Rad), slab = half / Mathf.Cos(pitch * Mathf.Deg2Rad);
            // glass walls
            md.AddMat(G.Box(new Vector3(0.03f, H - 0.5f, L)), new Vector3(-half, 0.7f + (H - 0.5f) * 0.5f, 0), Vector3.zero, Vector3.one, glass);
            md.AddMat(G.Box(new Vector3(0.03f, H - 0.5f, L)), new Vector3(half, 0.7f + (H - 0.5f) * 0.5f, 0), Vector3.zero, Vector3.one, glass);
            md.AddMat(G.Box(new Vector3(W, H - 0.5f, 0.03f)), new Vector3(0, 0.7f + (H - 0.5f) * 0.5f, L * 0.5f), Vector3.zero, Vector3.one, glass);
            // front wall with a doorway
            md.AddMat(G.Box(new Vector3(1.4f, H - 0.5f, 0.03f)), new Vector3(-1.4f, 0.7f + (H - 0.5f) * 0.5f, -L * 0.5f), Vector3.zero, Vector3.one, glass);
            md.AddMat(G.Box(new Vector3(1.4f, H - 0.5f, 0.03f)), new Vector3(1.4f, 0.7f + (H - 0.5f) * 0.5f, -L * 0.5f), Vector3.zero, Vector3.one, glass);
            Gable(md, new Vector3(0, H + 0.2f, -L * 0.5f), W, rise, 0.03f, glass);
            Gable(md, new Vector3(0, H + 0.2f, L * 0.5f), W, rise, 0.03f, glass);
            // glass roof (ridge along Z)
            var rbox = G.Box(new Vector3(slab, 0.03f, L));
            md.AddMat(rbox, new Vector3(-half * 0.5f, H + 0.2f + rise * 0.5f, 0), new Vector3(0, 0, pitch), Vector3.one, glass);
            md.AddMat(rbox, new Vector3(half * 0.5f, H + 0.2f + rise * 0.5f, 0), new Vector3(0, 0, -pitch), Vector3.one, glass);
            // white frame
            var vpost = G.Box(new Vector3(0.08f, H, 0.08f));
            var rafter = G.Box(new Vector3(slab + 0.05f, 0.08f, 0.08f));
            for (int i = 0; i <= 6; i++)
            {
                float z = -L * 0.5f + i * L / 6f;
                md.Add(vpost, new Vector3(-half, 0.2f + H * 0.5f, z), Vector3.zero, Vector3.one, "white", false);
                md.Add(vpost, new Vector3(half, 0.2f + H * 0.5f, z), Vector3.zero, Vector3.one, "white", false);
                md.Add(rafter, new Vector3(-half * 0.5f, H + 0.22f + rise * 0.5f, z), new Vector3(0, 0, pitch), Vector3.one, "white", false);
                md.Add(rafter, new Vector3(half * 0.5f, H + 0.22f + rise * 0.5f, z), new Vector3(0, 0, -pitch), Vector3.one, "white", false);
            }
            var lng = G.Box(new Vector3(0.08f, 0.08f, L));
            md.Add(lng, new Vector3(-half, H + 0.2f, 0), Vector3.zero, Vector3.one, "white", false);
            md.Add(lng, new Vector3(half, H + 0.2f, 0), Vector3.zero, Vector3.one, "white", false);
            md.Add(lng, new Vector3(0, H + 0.24f + rise, 0), Vector3.zero, Vector3.one, "white", false);
            md.Add(lng, new Vector3(-half, 0.7f, 0), Vector3.zero, Vector3.one, "white", false);
            md.Add(lng, new Vector3(half, 0.7f, 0), Vector3.zero, Vector3.one, "white", false);
            for (int i = -1; i <= 1; i += 2) md.Add(G.Box(new Vector3(0.08f, H + rise * 0.6f, 0.08f)), new Vector3(i * 0.68f, 0.2f + (H + rise * 0.6f) * 0.5f, -L * 0.5f), Vector3.zero, Vector3.one, "white", false);
            md.Add(G.Box(new Vector3(1.44f, 0.08f, 0.08f)), new Vector3(0, H + 0.2f, -L * 0.5f), Vector3.zero, Vector3.one, "white", false);
            // potting tables
            var top = G.Box(new Vector3(0.9f, 0.07f, 4.2f), 0.02f);
            var leg = G.Box(new Vector3(0.07f, 0.75f, 0.07f));
            foreach (float sx in new[] { -1.45f, 1.45f })
            {
                md.Add(top, new Vector3(sx, 0.98f, 0.4f), Vector3.zero, Vector3.one, "wood_light");
                for (int k = 0; k < 4; k++) md.Add(leg, new Vector3(sx + (k % 2 == 0 ? -0.38f : 0.38f), 0.6f, 0.4f + (k < 2 ? -1.95f : 1.95f)), Vector3.zero, Vector3.one, "wood_dark");
                // seedling trays
                for (int t = 0; t < 4; t++)
                {
                    float z = -1.0f + t * 0.95f;
                    md.Add(G.Box(new Vector3(0.7f, 0.1f, 0.6f), 0.02f), new Vector3(sx, 1.07f, z), Vector3.zero, Vector3.one, "terracotta_dk");
                    for (int s = 0; s < 6; s++) md.Add(G.Blob(t * 10 + s, 1, 0.2f, 2f), new Vector3(sx - 0.22f + (s % 3) * 0.22f, 1.18f, z - 0.14f + (s / 3) * 0.28f), new Vector3(0, s * 40, 0), new Vector3(0.09f, 0.07f, 0.09f), s % 2 == 0 ? "stem_light" : "leaf_green2");
                }
            }
            // watering can
            md.Add(G.Lathe(new[] { new Vector2(0, 0), new Vector2(0.15f, 0), new Vector2(0.15f, 0), new Vector2(0.15f, 0.28f), new Vector2(0.15f, 0.28f), new Vector2(0, 0.3f) }, 12), new Vector3(0.6f, 0.24f, 2.2f), Vector3.zero, Vector3.one, "roof_green");
            md.Add(G.Tube(new[] { new Vector3(0.75f, 0.32f, 2.2f), new Vector3(0.95f, 0.45f, 2.2f), new Vector3(1.05f, 0.58f, 2.2f) }, new[] { 0.03f, 0.025f, 0.035f }, 6), Vector3.zero, Vector3.zero, Vector3.one, "roof_green");
            var go = md.Build("Greenhouse", BM);
            foreach (float tx in new[] { -1.45f, 1.45f }) { var tb = go.AddComponent<BoxCollider>(); tb.center = new Vector3(tx, 0.6f, 0.4f); tb.size = new Vector3(0.95f, 0.85f, 4.25f); } // potting tables
            var c1 = go.AddComponent<BoxCollider>(); c1.center = new Vector3(-half, 1.3f, 0); c1.size = new Vector3(0.2f, 2.6f, L);
            var c2 = go.AddComponent<BoxCollider>(); c2.center = new Vector3(half, 1.3f, 0); c2.size = new Vector3(0.2f, 2.6f, L);
            var c3 = go.AddComponent<BoxCollider>(); c3.center = new Vector3(0, 1.3f, L * 0.5f); c3.size = new Vector3(W, 2.6f, 0.2f);
            Nest(go, "Props/Flowerpot_Small", new Vector3(1.45f, 1.02f, 2.25f), 0);
            Nest(go, "Props/Flowerpot_Purple", new Vector3(-1.45f, 1.02f, 2.25f), 0);
            Nest(go, "Props/Flowerpot_Small", new Vector3(-1.2f, 0.22f, -2.4f), 0, 0.9f);
            var door = new GameObject("Door_Interact"); door.transform.SetParent(go.transform, false); door.transform.localPosition = new Vector3(0, 0.3f, -L * 0.5f - 0.6f);
            var it = door.AddComponent<Wickwood.WWInteractable>(); it.kind = Wickwood.WWInteractable.Kind.Travel; it.prompt = "Enter the Great Greenhouse"; it.radius = 2.2f;
            it.targetScene = "Greenhouse_Area"; it.targetSpawn = "FromVillage";
            WWAssets.SavePrefab(go, BP + "Greenhouse.prefab");
        }

        // ---------------------------------------------------------------- Garden checklist sign
        static void ChecklistSign()
        {
            var pf = WWAssets.LoadPrefab("Props/Signpost");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = "Garden_Checklist";
            var ink = new Color(0.28f, 0.18f, 0.12f);
            AddText(go, "Garden Checklist", new Vector3(0, 1.33f, -0.05f), 1.6f, ink, 1.05f);
            var list = AddText(go, "<color=#3E8E41>\u2022 <s>sweep the shed</s></color>\n<color=#3E8E41>\u2022 <s>sort the seeds</s></color>\n<color=#B8423A>\u25CB</color> water Big Sun", new Vector3(0.0f, 1.03f, -0.05f), 1.25f, ink, 1.0f);
            list.GetComponent<TMPro.TextMeshPro>().alignment = TMPro.TextAlignmentOptions.Left;
            list.GetComponent<TMPro.TextMeshPro>().fontStyle = TMPro.FontStyles.Normal;
            list.GetComponent<TMPro.TextMeshPro>().rectTransform.sizeDelta = new Vector2(0.95f, 0.5f);
            WWAssets.SavePrefab(go, LP + "Garden_Checklist.prefab");
        }
    }
}
