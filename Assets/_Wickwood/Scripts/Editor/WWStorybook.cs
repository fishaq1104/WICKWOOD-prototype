// Wickwood editor toolkit - storybook world additions: twisted colourful trees, hanging lanterns, giant & glowing
// mushrooms, glow plants, giant flowers, Lantern Tree, Mender's Home, bridges, ruins, hidden cave, chest,
// butterflies and the placeholder player character.
using UnityEditor;
using UnityEngine;
using G = Wickwood.EditorTools.WWMeshGen;

namespace Wickwood.EditorTools
{
    public static class WWStorybook
    {
        static string VegM => WWPaths.Models + "/Vegetation";
        static string PropM => WWPaths.Models + "/Props";
        static string LM => WWPaths.Models + "/Landmarks";
        static string BM => WWPaths.Models + "/Buildings";
        static string CM => WWPaths.Models + "/Characters";
        static string P => WWPaths.Prefabs + "/";

        static Material Tree => WWMat.Get("M_Palette_Tree");
        static Material Plant => WWMat.Get("M_Palette_Plant");
        static Material Static => WWMat.Get("M_Palette");

        public static void BuildAll()
        {
            HangingLantern();
            // Twisted, oversized, colourful trees (village + forest)
            Twisted("Tree_Twisted_Lavender", 1001, new[] { "leaf_lavender", "leaf_plum", "leaf_lavender" }, "bark_grey", 5.5f, 4, 2.2f, 0);
            Twisted("Tree_Twisted_Peach", 1013, new[] { "leaf_peach", "blossom_light", "leaf_gold" }, "trunk", 5.0f, 3, 2.3f, 0);
            Twisted("Tree_Twisted_Mint", 1027, new[] { "leaf_mint", "leaf_green2", "leaf_mint" }, "trunk", 6.0f, 4, 2.4f, 0);
            Twisted("Tree_Twisted_Gold", 1031, new[] { "leaf_gold", "leaf_olive", "leaf_peach" }, "trunk_dark", 5.2f, 3, 2.2f, 0);
            Twisted("Tree_Twisted_Pink", 1049, new[] { "blossom_pink", "blossom_light", "blossom_rose" }, "bark_purple", 5.6f, 4, 2.3f, 0);
            Twisted("Tree_Twisted_Lantern", 1061, new[] { "leaf_green", "leaf_lavender", "leaf_green2" }, "trunk", 6.0f, 4, 2.3f, 2);
            Twisted("Tree_Twisted_Lantern_Pink", 1073, new[] { "blossom_pink", "leaf_peach", "blossom_light" }, "bark_purple", 5.4f, 3, 2.2f, 2);
            // Whispering Woods trees: cooler, darker, taller
            Twisted("Tree_Woods_Teal", 1103, new[] { "leaf_teal", "leaf_night", "leaf_teal" }, "bark_purple", 8.0f, 5, 2.6f, 0);
            Twisted("Tree_Woods_Night", 1117, new[] { "leaf_night", "leaf_plum", "leaf_night" }, "bark_purple", 8.5f, 5, 2.8f, 0);
            Twisted("Tree_Woods_Plum", 1129, new[] { "leaf_plum", "leaf_lavender", "leaf_teal" }, "bark_grey", 7.5f, 4, 2.5f, 0);
            // Mushrooms, glow plants, giant flowers
            GiantMushroom("Mushroom_Giant_Red", 1201, "mush_red", null, "white");
            GiantMushroom("Mushroom_Giant_Brown", 1203, "mush_brown", null, "cream");
            GiantMushroom("Mushroom_Giant_Teal_Glow", 1207, "mush_teal", "M_Glow_Cyan", null);
            GiantMushroom("Mushroom_Giant_Purple_Glow", 1211, "mush_purple", "M_Glow_Purple", null);
            GlowPlant("Glow_Plant_Cyan", 1301, "M_Glow_Plant");
            GlowPlant("Glow_Plant_Pink", 1303, "M_Glow_Plant_Pink");
            GlowPlant("Glow_Plant_Gold", 1307, "M_Glow_Plant_Gold");
            GiantFlower("Flower_Giant_Daisy", 1401, "white", "flower_yellow");
            GiantFlower("Flower_Giant_Pink", 1403, "flower_pink", "flower_yellow");
            GiantFlower("Flower_Giant_Lilac", 1407, "flower_purple", "cream");
            // Props
            Chest();
            Mailbox();
            for (int i = 0; i < 4; i++) Butterfly(i);
            // Landmarks
            LanternTree();
            MendersHome();
            Bridge();
            Ruins();
            Cave();
            Character();
            AssetDatabase.SaveAssets();
        }

        // ---------------------------------------------------------------- shared helpers
        static Matrix4x4 TRS(Vector3 p, Vector3 e, Vector3 s) => Matrix4x4.TRS(p, Quaternion.Euler(e), s);

        static GameObject Nest(GameObject parent, string prefabRel, Vector3 pos, float rotY, float scale = 1f)
        {
            var pf = WWAssets.LoadPrefab(prefabRel);
            if (pf == null) { Debug.LogWarning("[Wickwood] missing prefab " + prefabRel); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = pos; go.transform.localEulerAngles = new Vector3(0, rotY, 0); go.transform.localScale = Vector3.one * scale;
            return go;
        }

        static GameObject Lod(string name, System.Func<int, WWModel> make, string folder)
        {
            var root = new GameObject(name);
            var l0 = make(0).Build(name + "_LOD0", folder); l0.transform.SetParent(root.transform, false);
            var l1 = make(1).Build(name + "_LOD1", folder); l1.transform.SetParent(root.transform, false);
            var lg = root.AddComponent<LODGroup>();
            lg.SetLODs(new[] { new LOD(0.14f, new Renderer[] { l0.GetComponent<Renderer>() }), new LOD(0.003f, new Renderer[] { l1.GetComponent<Renderer>() }) });
            lg.RecalculateBounds();
            return root;
        }

        static Light AddLight(GameObject parent, Vector3 pos, Color c, float range, float intensity, string name = "Light")
        {
            var lg = new GameObject(name); lg.transform.SetParent(parent.transform, false); lg.transform.localPosition = pos;
            var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
            return l;
        }

        // ---------------------------------------------------------------- hanging lantern
        static void HangingLantern()
        {
            var root = new GameObject("Lantern_Hanging");
            var sway = root.AddComponent<Wickwood.WWSway>(); sway.amplitude = new Vector3(5, 0, 4); sway.speed = 1.1f;
            var md = new WWModel { palette = Static };
            md.Add(G.Tube(new[] { Vector3.zero, new Vector3(0, -0.45f, 0), new Vector3(0, -0.85f, 0) }, new[] { 0.015f, 0.015f, 0.015f }, 4, false, false), Vector3.zero, Vector3.zero, Vector3.one, "rope");
            md.Add(G.Torus(0.05f, 0.012f, 10, 4), new Vector3(0, -0.88f, 0), new Vector3(0, 0, 0), Vector3.one, "metal");
            md.Add(G.Cone(0.2f, 0.18f, 6), new Vector3(0, -1.08f, 0), Vector3.zero, Vector3.one, "wood_dark");
            md.AddMat(G.RoundedBox(new Vector3(0.26f, 0.32f, 0.26f), 0.06f), new Vector3(0, -1.27f, 0), Vector3.zero, Vector3.one, WWMat.Get("M_LanternGlow"));
            var post = G.Box(new Vector3(0.03f, 0.34f, 0.03f));
            for (int i = 0; i < 4; i++) md.Add(post, new Vector3((i % 2 == 0 ? -1 : 1) * 0.13f, -1.27f, (i < 2 ? -1 : 1) * 0.13f), Vector3.zero, Vector3.one, "wood_dark");
            md.Add(G.Box(new Vector3(0.3f, 0.04f, 0.3f), 0.01f), new Vector3(0, -1.45f, 0), Vector3.zero, Vector3.one, "wood_dark");
            var m = md.Build("Lantern_Hanging_Model", PropM); m.transform.SetParent(root.transform, false);
            AddLight(root, new Vector3(0, -1.27f, 0), new Color(1f, 0.74f, 0.42f), 5f, 1.6f);
            WWAssets.SavePrefab(root, P + "Props/Lantern_Hanging.prefab");
        }

        // ---------------------------------------------------------------- twisted trees
        static void Twisted(string name, int seed, string[] leaves, string bark, float h, int branches, float crown, int lanterns)
        {
            var root = Lod(name, q => TwistedModel(seed, leaves, bark, h, branches, crown, q), VegM);
            var cap = root.AddComponent<CapsuleCollider>(); cap.center = new Vector3(0, h * 0.45f, 0); cap.height = h * 0.9f; cap.radius = 0.45f;
            if (lanterns > 0)
            {
                var r = new System.Random(seed); float R() => (float)r.NextDouble();
                for (int i = 0; i < lanterns; i++)
                {
                    float a = (i / (float)lanterns) * 360f + 40f;
                    Vector3 d = Quaternion.Euler(0, a, 0) * Vector3.forward;
                    Nest(root, "Props/Lantern_Hanging", d * crown * 0.95f + Vector3.up * (h * 0.82f), R() * 90f);
                }
            }
            WWAssets.SavePrefab(root, P + "Vegetation/" + name + ".prefab");
        }

        static WWModel TwistedModel(int seed, string[] leaves, string bark, float h, int branches, float crown, int q)
        {
            var r = new System.Random(seed); float R() => (float)r.NextDouble();
            int sub = q == 0 ? 3 : 1, sides = q == 0 ? 10 : 5;
            G.Lumps = 9;
            var md = new WWModel { palette = Tree };
            // spiralling trunk
            var ctrl = new Vector3[6];
            float twist = 0.6f + R() * 0.5f;
            for (int k = 0; k < 6; k++)
            {
                float t = k / 5f;
                float wob = Mathf.Sin(t * Mathf.PI) * 0.45f;
                ctrl[k] = new Vector3(Mathf.Cos(t * twist * 6) * wob, t * h, Mathf.Sin(t * twist * 6) * wob);
            }
            var path = G.Curve(ctrl, 4);
            float tr = 0.32f + h * 0.03f;
            md.Add(G.Tube(path, G.Taper(path.Length, tr, tr * 0.45f), sides, false, true), Vector3.zero, Vector3.zero, Vector3.one, bark);
            // root flare
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f + R() * 40f; Vector3 d = Quaternion.Euler(0, a, 0) * Vector3.forward;
                md.Add(G.Tube(new[] { Vector3.up * 0.7f, d * tr * 1.6f + Vector3.up * 0.25f, d * tr * 3.2f + Vector3.down * 0.15f }, new[] { tr * 0.55f, tr * 0.4f, tr * 0.12f }, q == 0 ? 7 : 4, false, true), Vector3.zero, Vector3.zero, Vector3.one, bark);
            }
            Vector3 top = ctrl[5];
            md.Add(G.Puffy(seed, sub, 0.14f, 1.3f, 0.45f), top + Vector3.up * crown * 0.45f, new Vector3(0, R() * 360, 0), new Vector3(crown, crown * 0.85f, crown), leaves[0]);
            for (int b = 0; b < branches; b++)
            {
                float a = (b / (float)branches) * 360f + R() * 40f;
                Vector3 d = Quaternion.Euler(0, a, 0) * Vector3.forward;
                Vector3 side = Vector3.Cross(Vector3.up, d);
                float y0 = h * (0.55f + R() * 0.3f);
                Vector3 s0 = path[Mathf.Clamp(Mathf.RoundToInt(y0 / h * (path.Length - 1)), 0, path.Length - 1)];
                float L = crown * (1.1f + R() * 0.5f);
                Vector3 s1 = s0 + d * L * 0.45f + Vector3.up * L * 0.15f + side * (R() - 0.5f) * 0.8f;
                Vector3 s2 = s0 + d * L + Vector3.up * L * 0.55f;
                md.Add(G.Tube(G.Curve(new[] { s0, s1, s2 }, 3), G.Taper(7, tr * 0.55f, tr * 0.2f), q == 0 ? 7 : 4, false, true), Vector3.zero, Vector3.zero, Vector3.one, bark);
                float cs = crown * (0.62f + R() * 0.25f);
                md.Add(G.Puffy(seed * 3 + b, sub, 0.15f, 1.5f, 0.45f), s2 + Vector3.up * cs * 0.35f, new Vector3(0, R() * 360, 0), new Vector3(cs, cs * 0.82f, cs), leaves[(b + 1) % leaves.Length]);
                if (R() > 0.4f)
                {
                    float c2 = cs * 0.55f;
                    md.Add(G.Puffy(seed * 5 + b, sub, 0.15f, 1.6f, 0.4f), s2 + d * cs * 0.6f + Vector3.up * c2 * 0.1f, Vector3.zero, new Vector3(c2, c2 * 0.85f, c2), leaves[(b + 2) % leaves.Length]);
                }
            }
            G.Lumps = 0;
            return md;
        }

        // ---------------------------------------------------------------- mushrooms, glow plants, giant flowers
        static void GiantMushroom(string name, int seed, string cap, string glowMat, string spots)
        {
            var r = new System.Random(seed); float R() => (float)r.NextDouble();
            var md = new WWModel { palette = Static };
            float lean = (R() - 0.5f) * 0.3f;
            var stem = G.Curve(new[] { Vector3.zero, new Vector3(lean * 0.5f, 0.9f, 0), new Vector3(lean, 1.8f, 0) }, 4);
            md.Add(G.Tube(stem, G.Taper(stem.Length, 0.36f, 0.24f), 12, false, false), Vector3.zero, Vector3.zero, Vector3.one, "mush_stem");
            md.Add(G.Cylinder(0.55f, 0.36f, 0.25f, 12, false), new Vector3(0, -0.05f, 0), Vector3.zero, Vector3.one, "mush_stem");
            var capM = G.Lathe(new[] { new Vector2(0, 1.65f), new Vector2(1.25f, 1.6f), new Vector2(1.25f, 1.6f), new Vector2(1.4f, 1.75f), new Vector2(1.3f, 2.15f), new Vector2(0.9f, 2.55f), new Vector2(0.4f, 2.72f), new Vector2(0, 2.75f) }, 28);
            md.Add(capM, new Vector3(lean, 0, 0), Vector3.zero, Vector3.one, cap);
            md.Add(G.Disc(1.22f, 28), new Vector3(lean, 1.62f, 0), new Vector3(180, 0, 0), Vector3.one, "cream", false);
            var dot = G.Icosphere(2);
            for (int i = 0; i < 9; i++)
            {
                float a = R() * Mathf.PI * 2, d = 0.25f + R() * 0.9f;
                float y = Mathf.Lerp(2.74f, 1.95f, Mathf.Pow(d / 1.2f, 1.6f));
                Vector3 p = new Vector3(lean + Mathf.Cos(a) * d, y, Mathf.Sin(a) * d);
                Vector3 s = new Vector3(0.18f, 0.06f, 0.18f) * (0.7f + R() * 0.6f);
                if (glowMat != null) md.AddMat(dot, p, Vector3.zero, s, WWMat.Get(glowMat)); else md.Add(dot, p, Vector3.zero, s, spots, false);
            }
            var go = md.Build(name, VegM);
            var cc = go.AddComponent<CapsuleCollider>(); cc.center = new Vector3(0, 1f, 0); cc.radius = 0.4f; cc.height = 2f;
            if (glowMat != null)
            {
                Color c = glowMat.Contains("Cyan") ? new Color(0.4f, 0.95f, 1f) : new Color(0.75f, 0.5f, 1f);
                var l = AddLight(go, new Vector3(lean, 1.2f, 0), c, 5f, 1.4f);
                var pulse = l.gameObject.AddComponent<Wickwood.WWPulse>(); pulse.targetLight = l; pulse.lightMin = 0.9f; pulse.lightMax = 1.8f; pulse.speed = 1.3f;
            }
            WWAssets.SavePrefab(go, P + "Vegetation/" + name + ".prefab");
        }

        static void GlowPlant(string name, int seed, string glowMat)
        {
            var r = new System.Random(seed); float R() => (float)r.NextDouble();
            var md = new WWModel { palette = Plant };
            var bulb = G.Icosphere(2);
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2 + R(), h = 0.35f + R() * 0.45f, lean = 0.12f + R() * 0.2f;
                Vector3 tip = new Vector3(Mathf.Cos(a) * lean, h, Mathf.Sin(a) * lean);
                md.Add(G.Tube(G.Curve(new[] { Vector3.zero, new Vector3(tip.x * 0.2f, h * 0.6f, tip.z * 0.2f), tip }, 3), G.Taper(7, 0.025f, 0.012f), 5, false, false), Vector3.zero, Vector3.zero, Vector3.one, "leaf_teal");
                md.AddMat(bulb, tip + Vector3.up * 0.04f, Vector3.zero, Vector3.one * (0.06f + R() * 0.04f), WWMat.Get(glowMat));
            }
            var leaf = G.Blob(seed, 2, 0.08f, 1.5f);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f + R() * 30f;
                md.Add(leaf, Quaternion.Euler(0, a, 0) * new Vector3(0, 0.06f, 0.16f), new Vector3(-15, a, 0), new Vector3(0.09f, 0.025f, 0.2f), "leaf_teal");
            }
            WWAssets.SavePrefab(md.Build(name, VegM), P + "Vegetation/" + name + ".prefab");
        }

        static void GiantFlower(string name, int seed, string petal, string center)
        {
            var md = new WWModel { palette = Plant };
            var path = G.Curve(new[] { Vector3.zero, new Vector3(0.1f, 1.0f, 0), new Vector3(-0.05f, 1.8f, 0.05f), new Vector3(0.05f, 2.3f, -0.1f) }, 4);
            md.Add(G.Tube(path, G.Taper(path.Length, 0.07f, 0.05f), 8, false, false), Vector3.zero, Vector3.zero, Vector3.one, "stem");
            var leaf = G.Blob(seed, 2, 0.06f, 1.4f);
            md.Add(leaf, new Vector3(0.28f, 0.6f, 0), new Vector3(0, 0, -30), new Vector3(0.35f, 0.05f, 0.16f), "stem_light");
            md.Add(leaf, new Vector3(-0.26f, 1.1f, 0.05f), new Vector3(0, 20, 30), new Vector3(0.32f, 0.05f, 0.15f), "stem_light");
            Vector3 head = path[path.Length - 1];
            var face = Quaternion.Euler(-60, 0, 0); // flower faces up and slightly forward (-z)
            var pm = G.Blob(seed + 1, 2, 0.05f, 1f);
            for (int ring = 0; ring < 2; ring++)
                for (int i = 0; i < 10; i++)
                {
                    float a = (i + ring * 0.5f) / 10f * 360f;
                    var q = face * Quaternion.Euler(0, 0, a);
                    md.Add(pm, Matrix4x4.TRS(head + q * new Vector3(0, 0.33f - ring * 0.03f, ring * 0.03f), q, new Vector3(0.13f, 0.28f, 0.035f)), ring == 0 ? petal : "cream", false);
                }
            md.Add(G.Icosphere(2), head + face * new Vector3(0, 0, -0.04f), face.eulerAngles, new Vector3(0.16f, 0.16f, 0.08f), center, false);
            var go = md.Build(name, VegM);
            var cc = go.AddComponent<CapsuleCollider>(); cc.center = new Vector3(0, 1f, 0); cc.radius = 0.12f; cc.height = 2f;
            WWAssets.SavePrefab(go, P + "Vegetation/" + name + ".prefab");
        }

        // ---------------------------------------------------------------- chest + mailbox + butterflies
        static void Chest()
        {
            var root = new GameObject("Treasure_Chest");
            var md = new WWModel { palette = Static };
            md.AddMat(G.Box(new Vector3(0.9f, 0.5f, 0.6f)), new Vector3(0, 0.25f, 0), Vector3.zero, Vector3.one, WWMat.Get("M_Wood"));
            var band = G.Box(new Vector3(0.08f, 0.52f, 0.62f));
            md.Add(band, new Vector3(-0.3f, 0.25f, 0), Vector3.zero, Vector3.one, "chest_gold");
            md.Add(band, new Vector3(0.3f, 0.25f, 0), Vector3.zero, Vector3.one, "chest_gold");
            md.AddMat(G.Box(new Vector3(0.84f, 0.04f, 0.54f)), new Vector3(0, 0.49f, 0), Vector3.zero, Vector3.one, WWMat.Get("M_Glow_Gold"));
            var body = md.Build("Treasure_Chest_Body", PropM); body.transform.SetParent(root.transform, false);
            var hinge = new GameObject("Lid_Hinge"); hinge.transform.SetParent(root.transform, false); hinge.transform.localPosition = new Vector3(0, 0.5f, 0.3f);
            var lid = new WWModel { palette = Static };
            lid.AddMat(G.Cylinder(0.3f, 0.3f, 0.9f, 14), new Vector3(-0.45f, 0, -0.3f), new Vector3(0, 0, -90), new Vector3(1, 1, 1), WWMat.Get("M_Wood"));
            lid.Add(G.Torus(0.31f, 0.03f, 14, 4, 180f), new Vector3(-0.3f, 0, -0.3f), new Vector3(0, 90, 0), Vector3.one, "chest_gold");
            lid.Add(G.Torus(0.31f, 0.03f, 14, 4, 180f), new Vector3(0.3f, 0, -0.3f), new Vector3(0, 90, 0), Vector3.one, "chest_gold");
            lid.Add(G.RoundedBox(new Vector3(0.14f, 0.18f, 0.06f), 0.03f), new Vector3(0, -0.05f, -0.62f), Vector3.zero, Vector3.one, "chest_gold");
            var lidGo = lid.Build("Treasure_Chest_Lid", PropM); lidGo.transform.SetParent(hinge.transform, false);
            var bc = root.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.4f, 0); bc.size = new Vector3(0.95f, 0.8f, 0.65f);
            var it = root.AddComponent<Wickwood.WWInteractable>(); it.kind = Wickwood.WWInteractable.Kind.Chest; it.prompt = "Open"; it.message = "You found a glowing seed!"; it.animated = hinge.transform; it.once = true; it.radius = 2f;
            var fx = WWAssets.LoadPrefab("VFX/VFX_SparkleBurst");
            if (fx != null) { var f = (GameObject)PrefabUtility.InstantiatePrefab(fx); f.transform.SetParent(root.transform, false); f.transform.localPosition = new Vector3(0, 0.6f, 0); it.effect = f.GetComponent<ParticleSystem>(); }
            WWAssets.SavePrefab(root, P + "Props/Treasure_Chest.prefab");
        }

        static void Mailbox()
        {
            var md = new WWModel { palette = Static };
            md.Add(G.Box(new Vector3(0.1f, 1.1f, 0.1f), 0.02f), new Vector3(0, 0.55f, 0), Vector3.zero, Vector3.one, "wood_dark");
            md.Add(G.Box(new Vector3(0.36f, 0.3f, 0.5f), 0.02f), new Vector3(0, 1.15f, 0), Vector3.zero, Vector3.one, "roof_red");
            md.Add(G.Cylinder(0.18f, 0.18f, 0.5f, 12), new Vector3(0, 1.3f, -0.25f), new Vector3(90, 0, 0), Vector3.one, "roof_red");
            md.Add(G.Box(new Vector3(0.03f, 0.22f, 0.03f)), new Vector3(0.2f, 1.42f, 0.1f), Vector3.zero, Vector3.one, "flag");
            md.Add(G.Box(new Vector3(0.03f, 0.08f, 0.12f)), new Vector3(0.2f, 1.5f, 0.15f), Vector3.zero, Vector3.one, "flag");
            WWAssets.SavePrefab(md.Build("Mailbox", PropM, ColliderKind.Box), P + "Props/Mailbox.prefab");
        }

        static void Butterfly(int v)
        {
            string[] cols = { "flower_pink", "flower_yellow", "flower_blue", "leaf_lavender" };
            string name = "Butterfly_" + "ABCD"[v];
            var root = new GameObject(name);
            var body = new WWModel { palette = Static };
            body.Add(G.Icosphere(1), Vector3.zero, Vector3.zero, new Vector3(0.025f, 0.025f, 0.11f), "ink", false);
            var b = body.Build(name + "_Body", CM); b.transform.SetParent(root.transform, false);
            var bf = root.AddComponent<Wickwood.WWButterfly>();
            for (int s = 0; s < 2; s++)
            {
                var hinge = new GameObject(s == 0 ? "WingL" : "WingR"); hinge.transform.SetParent(root.transform, false);
                var w = new WWModel { palette = Static };
                float sx = s == 0 ? -1 : 1;
                w.Add(G.Disc(1f, 12), new Vector3(sx * 0.1f, 0, 0.04f), new Vector3(0, 0, 0), new Vector3(0.1f, 1, 0.09f), cols[v]);
                w.Add(G.Disc(1f, 12), new Vector3(sx * 0.07f, 0.001f, -0.07f), new Vector3(0, 0, 0), new Vector3(0.07f, 1, 0.06f), "white");
                var mesh = w.Combine(name + (s == 0 ? "_WingL" : "_WingR"), out var mats);
                // make wings double sided by adding flipped copy
                var m2 = DoubleSided(mesh);
                m2 = WWAssets.SaveMesh(m2, CM + "/" + name + (s == 0 ? "_WingL" : "_WingR") + ".asset");
                var wg = new GameObject("Wing"); wg.transform.SetParent(hinge.transform, false);
                wg.AddComponent<MeshFilter>().sharedMesh = m2; wg.AddComponent<MeshRenderer>().sharedMaterials = mats;
                if (s == 0) bf.wingL = hinge.transform; else bf.wingR = hinge.transform;
            }
            root.transform.localScale = Vector3.one * 1.6f;
            WWAssets.SavePrefab(root, P + "Props/" + name + ".prefab");
        }

        static Mesh DoubleSided(Mesh m)
        {
            var v = m.vertices; var n = m.normals; var uv = m.uv; var t = m.triangles;
            var v2 = new Vector3[v.Length * 2]; var n2 = new Vector3[v.Length * 2]; var uv2 = new Vector2[v.Length * 2]; var t2 = new int[t.Length * 2];
            for (int i = 0; i < v.Length; i++) { v2[i] = v[i]; v2[i + v.Length] = v[i]; n2[i] = n[i]; n2[i + v.Length] = -n[i]; uv2[i] = uv[i]; uv2[i + v.Length] = uv[i]; }
            for (int i = 0; i < t.Length; i += 3) { t2[i] = t[i]; t2[i + 1] = t[i + 1]; t2[i + 2] = t[i + 2]; t2[t.Length + i] = t[i] + v.Length; t2[t.Length + i + 1] = t[i + 2] + v.Length; t2[t.Length + i + 2] = t[i + 1] + v.Length; }
            var o = new Mesh(); o.vertices = v2; o.normals = n2; o.uv = uv2; o.triangles = t2; o.RecalculateBounds(); return o;
        }

        // ---------------------------------------------------------------- Lantern Tree
        static void LanternTree()
        {
            var md = new WWModel { palette = Tree };
            var r = new System.Random(77); float R() => (float)r.NextDouble();
            var ctrl = new Vector3[7];
            for (int k = 0; k < 7; k++) { float t = k / 6f; ctrl[k] = new Vector3(Mathf.Sin(t * 5f) * 0.6f * t, t * 11f, Mathf.Cos(t * 4f) * 0.4f * t); }
            var trunk = G.Curve(ctrl, 5);
            md.Add(G.Tube(trunk, G.Taper(trunk.Length, 1.7f, 0.75f), 18, false, true), Vector3.zero, Vector3.zero, Vector3.one, "bark_purple");
            // twisting bark ridges
            for (int i = 0; i < 5; i++)
            {
                var ridge = new Vector3[10];
                for (int k = 0; k < 10; k++) { float t = k / 9f; float a = i * 72f * Mathf.Deg2Rad + t * 2.4f; float rad = Mathf.Lerp(1.65f, 0.8f, t); var c = trunk[Mathf.RoundToInt(t * (trunk.Length - 1))]; ridge[k] = c + new Vector3(Mathf.Cos(a) * rad, 0, Mathf.Sin(a) * rad); }
                md.Add(G.Tube(ridge, G.Taper(10, 0.3f, 0.15f), 7, false, true), Vector3.zero, Vector3.zero, Vector3.one, "bark_grey");
            }
            // roots
            for (int i = 0; i < 7; i++)
            {
                float a = i / 7f * 360f + R() * 20f; Vector3 d = Quaternion.Euler(0, a, 0) * Vector3.forward;
                md.Add(G.Tube(G.Curve(new[] { Vector3.up * 1.6f, d * 1.8f + Vector3.up * 0.8f, d * 3.2f + Vector3.up * 0.1f, d * 4.4f + Vector3.down * 0.3f }, 4), G.Taper(13, 0.75f, 0.12f), 9, false, true), Vector3.zero, Vector3.zero, Vector3.one, "bark_purple");
            }
            // branches + big colourful crowns
            string[] crowns = { "leaf_lavender", "leaf_plum", "leaf_mint", "leaf_lavender", "leaf_green2", "leaf_plum", "leaf_lavender" };
            G.Lumps = 10;
            var lanternSpots = new System.Collections.Generic.List<Vector3>();
            for (int b = 0; b < 7; b++)
            {
                float a = b / 7f * 360f + R() * 20f; Vector3 d = Quaternion.Euler(0, a, 0) * Vector3.forward;
                float y0 = 7.5f + R() * 2.5f; Vector3 s0 = new Vector3(0, y0, 0);
                float L = 5.5f + R() * 2f;
                Vector3 s1 = s0 + d * L * 0.5f + Vector3.up * 0.4f + Vector3.Cross(Vector3.up, d) * (R() - 0.5f) * 1.5f;
                Vector3 s2 = s0 + d * L + Vector3.up * (2.2f + R() * 1.5f);
                var bp = G.Curve(new[] { s0, s1, s2 }, 5);
                md.Add(G.Tube(bp, G.Taper(bp.Length, 0.6f, 0.2f), 9, false, true), Vector3.zero, Vector3.zero, Vector3.one, "bark_purple");
                float cs = 2.6f + R() * 1.0f;
                md.Add(G.Puffy(500 + b, 3, 0.15f, 1.3f, 0.45f), s2 + Vector3.up * cs * 0.3f, new Vector3(0, R() * 360, 0), new Vector3(cs, cs * 0.8f, cs), crowns[b]);
                md.Add(G.Puffy(520 + b, 3, 0.15f, 1.5f, 0.45f), s2 + d * cs * 0.7f + Vector3.down * 0.2f, Vector3.zero, Vector3.one * cs * 0.55f, crowns[(b + 2) % crowns.Length]);
                lanternSpots.Add(Vector3.Lerp(s1, s2, 0.35f) + Vector3.down * 0.25f);
                lanternSpots.Add(Vector3.Lerp(s0, s1, 0.7f) + Vector3.down * 0.2f);
            }
            md.Add(G.Puffy(560, 3, 0.14f, 1.2f, 0.45f), new Vector3(0, 13.5f, 0), Vector3.zero, new Vector3(4.2f, 3.4f, 4.2f), "leaf_lavender");
            G.Lumps = 0;
            // glowing doorway in the trunk (faces -z)
            var door = new WWModel { palette = Static };
            door.AddMat(G.Box(new Vector3(1.1f, 1.5f, 0.3f)), new Vector3(0, 0.95f, -1.55f), Vector3.zero, Vector3.one, WWMat.Get("M_Glow_Purple"));
            door.AddMat(G.Cylinder(0.55f, 0.55f, 0.3f, 18), new Vector3(0, 1.7f, -1.7f), new Vector3(90, 0, 0), Vector3.one, WWMat.Get("M_Glow_Purple"));
            door.Add(G.Torus(0.7f, 0.12f, 20, 6, 180f), new Vector3(0, 1.7f, -1.72f), Vector3.zero, Vector3.one, "wood_dark");
            door.Add(G.Box(new Vector3(0.22f, 1.55f, 0.24f), 0.04f), new Vector3(-0.7f, 0.85f, -1.72f), Vector3.zero, Vector3.one, "wood_dark");
            door.Add(G.Box(new Vector3(0.22f, 1.55f, 0.24f), 0.04f), new Vector3(0.7f, 0.85f, -1.72f), Vector3.zero, Vector3.one, "wood_dark");
            door.Add(G.Box(new Vector3(1.8f, 0.2f, 0.9f), 0.06f), new Vector3(0, 0.05f, -2.0f), Vector3.zero, Vector3.one, "stone");

            var root = new GameObject("Lantern_Tree");
            var tree = md.Build("Lantern_Tree_Model", LM); tree.transform.SetParent(root.transform, false);
            var dg = door.Build("Lantern_Tree_Door", LM); dg.transform.SetParent(root.transform, false);
            var cc = root.AddComponent<CapsuleCollider>(); cc.center = new Vector3(0, 5f, 0.3f); cc.radius = 1.6f; cc.height = 10f;
            AddLight(root, new Vector3(0, 1.4f, -2.6f), new Color(0.72f, 0.5f, 1f), 7f, 2.2f, "DoorGlow");
            // magic ring in front of the door
            var ring = new WWModel { palette = Static };
            ring.AddMat(G.Torus(1.1f, 0.07f, 40, 6), Vector3.zero, new Vector3(90, 0, 0), Vector3.one, WWMat.Get("M_Glow_Purple"));
            ring.AddMat(G.Torus(0.7f, 0.04f, 32, 5), Vector3.zero, new Vector3(90, 0, 0), Vector3.one, WWMat.Get("M_Glow_Purple"));
            var ringGo = ring.Build("Magic_Ring", LM); ringGo.transform.SetParent(root.transform, false); ringGo.transform.localPosition = new Vector3(0, 0.12f, -4.2f);
            var pl = AddLight(ringGo, new Vector3(0, 0.6f, 0), new Color(0.7f, 0.45f, 1f), 5f, 1.5f, "RingGlow");
            var pulse = ringGo.AddComponent<Wickwood.WWPulse>(); pulse.targetLight = pl; pulse.lightMin = 0.8f; pulse.lightMax = 2.2f; pulse.speed = 1.6f; pulse.spin = 12f; pulse.bobHeight = 0.08f;
            for (int i = 0; i < lanternSpots.Count; i++) Nest(root, "Props/Lantern_Hanging", lanternSpots[i], R() * 90f, 1.15f);
            var it = root.AddComponent<Wickwood.WWInteractable>(); it.prompt = "Touch the glow"; it.radius = 3.4f; it.kind = Wickwood.WWInteractable.Kind.Message;
            it.message = "The Lantern Tree hums softly... something magical is waiting inside.";
            var fx = WWAssets.LoadPrefab("VFX/VFX_Magic");
            if (fx != null) { var f = (GameObject)PrefabUtility.InstantiatePrefab(fx); f.transform.SetParent(root.transform, false); f.transform.localPosition = new Vector3(0, 0.3f, -4.2f); }
            WWAssets.SavePrefab(root, P + "Landmarks/Lantern_Tree.prefab");
        }

        // ---------------------------------------------------------------- Mender's Home (storybook cottage)
        static void MendersHome()
        {
            var md = new WWModel { palette = Static };
            float W = 5f, D = 4.2f, H = 2.6f;
            md.Add(G.RoundedBox(new Vector3(W + 0.5f, 0.6f, D + 0.5f), 0.2f), new Vector3(0, 0.05f, 0), Vector3.zero, Vector3.one, "stone_warm");
            md.AddMat(G.RoundedBox(new Vector3(W, H, D), 0.25f), new Vector3(0, H * 0.5f + 0.3f, 0), Vector3.zero, Vector3.one, WWMat.Get("M_Plaster"));
            // timber beams
            var beam = G.Box(new Vector3(0.16f, H, 0.16f), 0.03f);
            foreach (var x in new[] { -W * 0.5f + 0.1f, -0.9f, 0.9f, W * 0.5f - 0.1f }) md.Add(beam, new Vector3(x, H * 0.5f + 0.3f, -D * 0.5f - 0.02f), Vector3.zero, Vector3.one, "wood_dark");
            md.Add(G.Box(new Vector3(W, 0.16f, 0.16f), 0.03f), new Vector3(0, H + 0.25f, -D * 0.5f - 0.03f), Vector3.zero, Vector3.one, "wood_dark");
            // curved storybook roof: an oval dome that flares at the eaves
            var roof = G.Lathe(new[] { new Vector2(0, 0), new Vector2(1.1f, 0.0f), new Vector2(1.38f, 0.06f), new Vector2(1.38f, 0.06f), new Vector2(1.34f, 0.02f), new Vector2(1.22f, 0.18f), new Vector2(1.13f, 0.75f), new Vector2(1.02f, 1.45f), new Vector2(0.8f, 1.95f), new Vector2(0.45f, 2.22f), new Vector2(0, 2.3f) }, 36); // bottom-to-top so normals face out
            md.AddMat(roof, new Vector3(0, H + 0.2f, 0), Vector3.zero, new Vector3((W + 1.1f) * 0.5f, 1.05f, (D + 1.1f) * 0.5f), WWMat.Get("M_Roof_Dome"));
            md.Add(G.Icosphere(2), new Vector3(0, H + 2.62f, 0), Vector3.zero, Vector3.one * 0.18f, "chest_gold");
            // little coloured felt patches stitched onto the roof, like the reference cottage
            {
                var patch = G.Blob(77, 2, 0.08f, 2f);
                string[] pc = { "leaf_green2", "flower_yellow", "flower_pink", "leaf_olive", "flower_orange" };
                var rr = new System.Random(5);
                Vector2[] prof = { new Vector2(1.13f, 0.75f), new Vector2(1.02f, 1.45f), new Vector2(0.8f, 1.95f) };
                for (int i = 0; i < 16; i++)
                {
                    var pp = prof[i % 3]; float a = (float)rr.NextDouble() * Mathf.PI * 2;
                    float sx = (W + 1.1f) * 0.5f, sz = (D + 1.1f) * 0.5f;
                    var pos = new Vector3(Mathf.Cos(a) * pp.x * sx, H + 0.2f + pp.y * 1.05f, Mathf.Sin(a) * pp.x * sz);
                    var nrm = new Vector3(Mathf.Cos(a) * (1.4f - pp.y * 0.5f) / sx, 0.6f + pp.y * 0.35f, Mathf.Sin(a) * (1.4f - pp.y * 0.5f) / sz).normalized;
                    md.Add(patch, Matrix4x4.TRS(pos + nrm * 0.03f, Quaternion.FromToRotation(Vector3.up, nrm) * Quaternion.Euler(0, (float)rr.NextDouble() * 180, 0), new Vector3(0.2f, 0.05f, 0.13f)), pc[i % pc.Length]);
                }
            }
            // crooked chimney
            var ch = G.RoundedBox(new Vector3(0.6f, 0.7f, 0.6f), 0.08f);
            md.Add(ch, new Vector3(1.4f, H + 1.6f, 0.6f), new Vector3(0, 0, 4), Vector3.one, "stone_warm");
            md.Add(ch, new Vector3(1.45f, H + 2.2f, 0.6f), new Vector3(0, 10, -5), new Vector3(0.95f, 1f, 0.95f), "stone");
            md.Add(G.RoundedBox(new Vector3(0.75f, 0.16f, 0.75f), 0.05f), new Vector3(1.47f, H + 2.6f, 0.6f), Vector3.zero, Vector3.one, "stone_dark");
            // round-top door, round windows
            md.AddMat(G.Box(new Vector3(1.0f, 1.4f, 0.1f)), new Vector3(0, 1.0f, -D * 0.5f - 0.08f), Vector3.zero, Vector3.one, WWMat.Get("M_Wood_Door"));
            md.AddMat(G.Cylinder(0.5f, 0.5f, 0.1f, 18), new Vector3(0, 1.7f, -D * 0.5f - 0.13f), new Vector3(90, 0, 0), Vector3.one, WWMat.Get("M_Wood_Door"));
            md.Add(G.Torus(0.56f, 0.07f, 20, 5, 180f), new Vector3(0, 1.7f, -D * 0.5f - 0.1f), Vector3.zero, Vector3.one, "stone");
            md.Add(G.Icosphere(1), new Vector3(0.3f, 1.05f, -D * 0.5f - 0.17f), Vector3.zero, Vector3.one * 0.06f, "chest_gold");
            foreach (var x in new[] { -1.6f, 1.6f })
            {
                md.AddMat(G.Cylinder(0.42f, 0.42f, 0.06f, 18), new Vector3(x, 1.75f, -D * 0.5f - 0.1f), new Vector3(90, 0, 0), Vector3.one, WWMat.Get("M_WindowGlow"));
                md.Add(G.Torus(0.45f, 0.06f, 20, 5), new Vector3(x, 1.75f, -D * 0.5f - 0.13f), Vector3.zero, Vector3.one, "white");
                md.Add(G.Box(new Vector3(0.05f, 0.85f, 0.05f)), new Vector3(x, 1.75f, -D * 0.5f - 0.14f), Vector3.zero, Vector3.one, "white");
                md.Add(G.Box(new Vector3(0.85f, 0.05f, 0.05f)), new Vector3(x, 1.75f, -D * 0.5f - 0.14f), Vector3.zero, Vector3.one, "white");
                md.Add(G.RoundedBox(new Vector3(1.0f, 0.22f, 0.28f), 0.05f), new Vector3(x, 1.2f, -D * 0.5f - 0.24f), Vector3.zero, Vector3.one, "wood");
                var ball = G.Icosphere(1);
                for (int i = 0; i < 6; i++) md.Add(ball, new Vector3(x - 0.38f + i * 0.15f, 1.36f + (i % 2) * 0.05f, -D * 0.5f - 0.24f), Vector3.zero, Vector3.one * 0.085f, i % 2 == 0 ? "flower_pink" : "leaf_green");
            }
            md.Add(G.RoundedBox(new Vector3(1.6f, 0.2f, 0.7f), 0.06f), new Vector3(0, 0.3f, -D * 0.5f - 0.4f), Vector3.zero, Vector3.one, "stone_warm");
            var go = md.Build("Menders_Home", BM);
            var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 1.8f, 0); bc.size = new Vector3(W + 0.3f, 3.6f, D + 0.3f);
            var smoke = WWAssets.LoadPrefab("VFX/VFX_ChimneySmoke");
            if (smoke != null) { var s = (GameObject)PrefabUtility.InstantiatePrefab(smoke); s.transform.SetParent(go.transform, false); s.transform.localPosition = new Vector3(1.47f, H + 2.75f, 0.6f); }
            Nest(go, "Props/Mailbox", new Vector3(-2.2f, 0.0f, -3.6f), 180);
            Nest(go, "Props/Flowerpot_Small", new Vector3(0.95f, 0.35f, -2.55f), 0);
            Nest(go, "Props/Flowerpot_Purple", new Vector3(-0.95f, 0.35f, -2.55f), 0);
            Nest(go, "Vegetation/Bush_Flowering", new Vector3(2.9f, 0, -2.2f), 0, 0.8f);
            Nest(go, "Vegetation/Bush_Pink", new Vector3(-3.1f, 0, -1.2f), 0, 0.8f);
            var door = new GameObject("Door_Interact"); door.transform.SetParent(go.transform, false); door.transform.localPosition = new Vector3(0, 0.5f, -D * 0.5f - 0.6f);
            var it = door.AddComponent<Wickwood.WWInteractable>(); it.prompt = "Go inside"; it.radius = 2.2f; it.kind = Wickwood.WWInteractable.Kind.Travel; it.targetScene = "Cottage_Interior"; it.targetSpawn = "Door";
            WWAssets.SavePrefab(go, P + "Buildings/Menders_Home.prefab");
        }

        // ---------------------------------------------------------------- arched wooden bridge (runs along Z)
        static void Bridge()
        {
            float L = 11f, W = 2.3f, arc = 1.0f; int N = 22;
            System.Func<float, float> Y = z => arc * (1f - Mathf.Pow(2f * z / L, 2f));
            var md = new WWModel { palette = Static };
            var plank = G.RoundedBox(new Vector3(W, 0.12f, L / N * 0.92f), 0.03f);
            for (int i = 0; i < N; i++)
            {
                float z = -L * 0.5f + (i + 0.5f) * L / N;
                float slope = Mathf.Atan((Y(z + 0.01f) - Y(z - 0.01f)) / 0.02f) * Mathf.Rad2Deg;
                md.Add(plank, new Vector3(0, Y(z) + 0.06f, z), new Vector3(-slope, (i % 3 - 1) * 1.5f, 0), new Vector3(1 + (i % 2) * 0.03f, 1, 1), i % 2 == 0 ? "bridge_wood" : "wood_light");
            }
            var beamPts = new Vector3[13]; var railPts = new Vector3[13];
            foreach (float sx in new[] { -1f, 1f })
            {
                for (int k = 0; k < 13; k++) { float z = -L * 0.5f + k * L / 12f; beamPts[k] = new Vector3(sx * W * 0.45f, Y(z) - 0.1f, z); railPts[k] = new Vector3(sx * W * 0.52f, Y(z) + 0.95f, z); }
                md.Add(G.Tube((Vector3[])beamPts.Clone(), G.Taper(13, 0.13f, 0.13f), 6), Vector3.zero, Vector3.zero, Vector3.one, "wood_dark");
                md.Add(G.Tube((Vector3[])railPts.Clone(), G.Taper(13, 0.06f, 0.06f), 6), Vector3.zero, Vector3.zero, Vector3.one, "wood_light");
                for (int k = 0; k <= 8; k++)
                {
                    float z = -L * 0.5f + 0.4f + k * (L - 0.8f) / 8f;
                    md.Add(G.Box(new Vector3(0.12f, 1.0f, 0.12f), 0.03f), new Vector3(sx * W * 0.52f, Y(z) + 0.5f, z), Vector3.zero, Vector3.one, "wood_dark");
                }
                // little flower pots on the end posts
                md.Add(G.Icosphere(2), new Vector3(sx * W * 0.52f, Y(-L * 0.5f + 0.4f) + 1.05f, -L * 0.5f + 0.4f), Vector3.zero, Vector3.one * 0.12f, "chest_gold");
                md.Add(G.Icosphere(2), new Vector3(sx * W * 0.52f, Y(L * 0.5f - 0.4f) + 1.05f, L * 0.5f - 0.4f), Vector3.zero, Vector3.one * 0.12f, "chest_gold");
            }
            var go = md.Build("Bridge_Arched", PropM);
            // walkable collider (smooth ramp) + railings
            var col = new Mesh(); var cv = new System.Collections.Generic.List<Vector3>(); var ct = new System.Collections.Generic.List<int>();
            int S = 24;
            for (int i = 0; i <= S; i++) { float z = -L * 0.5f - 0.3f + i * (L + 0.6f) / S; float y = Mathf.Max(Y(Mathf.Clamp(z, -L * 0.5f, L * 0.5f)), 0f) + 0.12f; cv.Add(new Vector3(-W * 0.5f, y, z)); cv.Add(new Vector3(W * 0.5f, y, z)); }
            for (int i = 0; i < S; i++) { int a = i * 2; ct.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); }
            col.SetVertices(cv); col.SetTriangles(ct, 0); col.RecalculateNormals(); col.RecalculateBounds();
            col = WWAssets.SaveMesh(col, PropM + "/Bridge_Arched_Collider.asset");
            go.AddComponent<MeshCollider>().sharedMesh = col;
            foreach (float sx in new[] { -1f, 1f }) { var b = go.AddComponent<BoxCollider>(); b.center = new Vector3(sx * W * 0.55f, arc * 0.6f + 0.5f, 0); b.size = new Vector3(0.15f, 1.6f, L - 0.6f); }
            WWAssets.SavePrefab(go, P + "Props/Bridge_Arched.prefab");
        }

        // ---------------------------------------------------------------- ruins of the Fallen Path
        static void Block(WWModel md, Vector3 p, Vector3 size, System.Random r, string col)
        {
            md.Add(G.RoundedBox(size, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.18f), p, new Vector3(((float)r.NextDouble() - 0.5f) * 6, ((float)r.NextDouble() - 0.5f) * 10, ((float)r.NextDouble() - 0.5f) * 6), Vector3.one, col);
        }

        static void Ruins()
        {
            var r = new System.Random(9);
            string[] sc = { "ruin_stone", "ruin_dark", "ruin_stone", "stone" };
            // broken arch
            var md = new WWModel { palette = Static };
            foreach (float x in new[] { -1.9f, 1.9f })
            {
                int rows = x < 0 ? 6 : 4;
                for (int k = 0; k < rows; k++) Block(md, new Vector3(x, 0.32f + k * 0.62f, 0), new Vector3(0.95f, 0.58f, 0.9f), r, sc[(k + (x < 0 ? 0 : 1)) % sc.Length]);
            }
            for (int k = 0; k < 6; k++)
            {
                float a = Mathf.Lerp(180f, 85f, k / 5f) * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(a) * 1.9f, 3.75f + Mathf.Sin(a) * 1.9f, 0);
                md.Add(G.RoundedBox(new Vector3(0.62f, 0.85f, 0.85f), 0.1f), p, new Vector3(0, 0, a * Mathf.Rad2Deg - 90f), Vector3.one, sc[k % sc.Length]);
            }
            md.AddMat(G.Disc(0.18f, 16), new Vector3(-0.15f, 5.68f, -0.44f), new Vector3(-90, 0, 0), Vector3.one, WWMat.Get("M_Glow_Purple"));
            for (int k = 0; k < 4; k++) Block(md, new Vector3(1.0f + k * 0.7f, 0.25f, 0.9f + (k % 2) * 0.6f), new Vector3(0.6f, 0.45f, 0.75f), r, sc[k % sc.Length]);
            for (int k = 0; k < 6; k++) md.Add(G.Blob(700 + k, 2, 0.2f, 2f, 0.3f), new Vector3(k < 3 ? -1.9f : 1.9f, k < 3 ? 3.95f : 2.7f, ((k % 3) - 1) * 0.3f), Vector3.zero, new Vector3(0.45f, 0.18f, 0.4f), "moss");
            var go = md.Build("Ruin_Arch", LM, ColliderKind.None);
            foreach (float x in new[] { -1.9f, 1.9f }) { var b = go.AddComponent<BoxCollider>(); b.center = new Vector3(x, x < 0 ? 1.9f : 1.3f, 0); b.size = new Vector3(1f, x < 0 ? 3.8f : 2.6f, 0.95f); }
            WWAssets.SavePrefab(go, P + "Landmarks/Ruin_Arch.prefab");

            // wall segment
            md = new WWModel { palette = Static };
            for (int row = 0; row < 4; row++)
                for (int i = 0; i < 6; i++)
                {
                    if (row >= 2 && (i + row) % 3 == 0) continue;
                    if (row == 3 && i > 3) continue;
                    Block(md, new Vector3(-2.5f + i * 0.92f + (row % 2) * 0.45f, 0.28f + row * 0.52f, 0), new Vector3(0.88f, 0.5f, 0.7f), r, sc[(i + row) % sc.Length]);
                }
            for (int k = 0; k < 4; k++) md.Add(G.Blob(720 + k, 2, 0.2f, 2f, 0.3f), new Vector3(-2f + k * 1.2f, 1.9f - (k % 2) * 0.5f, 0), Vector3.zero, new Vector3(0.4f, 0.16f, 0.4f), "moss");
            go = md.Build("Ruin_Wall", LM);
            var wb = go.AddComponent<BoxCollider>(); wb.center = new Vector3(0, 0.9f, 0); wb.size = new Vector3(5.6f, 1.8f, 0.75f);
            WWAssets.SavePrefab(go, P + "Landmarks/Ruin_Wall.prefab");

            // standing broken pillar
            md = new WWModel { palette = Static };
            md.Add(G.RoundedBox(new Vector3(1.1f, 0.35f, 1.1f), 0.08f), new Vector3(0, 0.17f, 0), Vector3.zero, Vector3.one, "ruin_dark");
            md.Add(G.Lathe(new[] { new Vector2(0, 0), new Vector2(0.42f, 0), new Vector2(0.42f, 0), new Vector2(0.38f, 1.4f), new Vector2(0.4f, 2.3f), new Vector2(0.4f, 2.3f), new Vector2(0, 2.4f) }, 12), new Vector3(0, 0.3f, 0), Vector3.zero, Vector3.one, "ruin_stone");
            md.Add(G.Blob(731, 2, 0.25f, 2f, 0.2f), new Vector3(0.1f, 2.65f, 0), new Vector3(0, 0, 18), new Vector3(0.45f, 0.25f, 0.42f), "ruin_stone");
            md.Add(G.Blob(733, 2, 0.2f, 2f, 0.3f), new Vector3(0, 2.8f, 0), Vector3.zero, new Vector3(0.38f, 0.15f, 0.35f), "moss");
            go = md.Build("Ruin_Pillar", LM, ColliderKind.Capsule);
            WWAssets.SavePrefab(go, P + "Landmarks/Ruin_Pillar.prefab");

            // fallen pillar in pieces
            md = new WWModel { palette = Static };
            md.Add(G.Cylinder(0.4f, 0.4f, 1.6f, 12), new Vector3(-1.2f, 0.38f, 0), new Vector3(0, 0, -90), Vector3.one, "ruin_stone");
            md.Add(G.Cylinder(0.4f, 0.4f, 1.3f, 12), new Vector3(0.7f, 0.38f, 0.25f), new Vector3(0, 12, -88), Vector3.one, "ruin_dark");
            md.Add(G.Blob(741, 2, 0.2f, 2f, 0.3f), new Vector3(-0.4f, 0.8f, 0), Vector3.zero, new Vector3(0.5f, 0.14f, 0.4f), "moss");
            go = md.Build("Ruin_Pillar_Fallen", LM, ColliderKind.Box);
            WWAssets.SavePrefab(go, P + "Landmarks/Ruin_Pillar_Fallen.prefab");
        }

        // ---------------------------------------------------------------- hidden cave (entrance faces -z)
        static void Cave()
        {
            var md = new WWModel { palette = Static };
            string[] sc = { "stone_dark", "ruin_dark", "stone", "stone_dark" };
            var r = new System.Random(4);
            // corridor walls + ceiling made of boulders
            for (int k = 0; k < 4; k++)
            {
                float z = 0.5f + k * 1.8f;
                md.Add(G.Blob(800 + k, 3, 0.22f, 1.2f), new Vector3(-2.6f, 1.0f, z), new Vector3(0, r.Next(360), 0), new Vector3(1.4f, 2.0f, 1.5f), sc[k % 4]);
                md.Add(G.Blob(810 + k, 3, 0.22f, 1.2f), new Vector3(2.6f, 1.0f, z), new Vector3(0, r.Next(360), 0), new Vector3(1.4f, 2.0f, 1.5f), sc[(k + 1) % 4]);
                md.Add(G.Blob(820 + k, 3, 0.2f, 1.2f), new Vector3(0, 3.6f, z + 0.3f), new Vector3(0, r.Next(360), 0), new Vector3(3.2f, 1.2f, 1.6f), sc[(k + 2) % 4]);
            }
            md.Add(G.Blob(830, 3, 0.2f, 1.2f), new Vector3(0, 1.6f, 8.2f), Vector3.zero, new Vector3(3.2f, 2.6f, 1.4f), "stone_dark");
            // outer mound for the silhouette
            for (int k = 0; k < 7; k++)
            {
                float a = k / 7f * Mathf.PI * 2f;
                if (Mathf.Sin(a) < -0.45f) continue; // keep the entrance clear
                md.Add(G.Blob(840 + k, 3, 0.25f, 1.1f, 0.3f), new Vector3(Mathf.Cos(a) * 4.2f, 1.2f + (k % 2) * 0.8f, 4.5f + Mathf.Sin(a) * 3.5f), new Vector3(0, k * 50, 0), new Vector3(3f, 2.6f, 2.8f), sc[k % 4]);
            }
            md.Add(G.Blob(850, 3, 0.2f, 1.1f, 0.3f), new Vector3(0, 4.2f, 4.5f), Vector3.zero, new Vector3(5f, 2.4f, 4.5f), "moss");
            // dark depth behind the corridor
            md.AddMat(G.Disc(2.2f, 20), new Vector3(0, 1.8f, 7.3f), new Vector3(-90, 0, 0), new Vector3(1, 1, 1.1f), WWMat.Get("M_Cave_Dark"));
            var go = md.Build("Hidden_Cave", LM);
            foreach (var c in new[] { (new Vector3(-2.6f, 1.5f, 3.2f), new Vector3(1.8f, 3f, 7.5f)), (new Vector3(2.6f, 1.5f, 3.2f), new Vector3(1.8f, 3f, 7.5f)), (new Vector3(0, 1.6f, 8.2f), new Vector3(5f, 3.2f, 1.2f)), (new Vector3(0, 3.9f, 3.4f), new Vector3(5f, 0.6f, 7f)) })
            { var b = go.AddComponent<BoxCollider>(); b.center = c.Item1; b.size = c.Item2; }
            Nest(go, "Props/Treasure_Chest", new Vector3(0, 0.05f, 6.2f), 180);
            Nest(go, "Vegetation/Mushroom_Giant_Teal_Glow", new Vector3(-2.9f, 0, -1.2f), 0, 0.6f);
            Nest(go, "Vegetation/Mushroom_Giant_Purple_Glow", new Vector3(2.8f, 0, -1.0f), 120, 0.5f);
            Nest(go, "Vegetation/Glow_Plant_Cyan", new Vector3(-1.4f, 0, 1.5f), 0);
            Nest(go, "Vegetation/Glow_Plant_Pink", new Vector3(1.3f, 0, 3.8f), 0);
            Nest(go, "Vegetation/Glow_Plant_Cyan", new Vector3(-1.0f, 0, 5.4f), 60);
            var l = AddLight(go, new Vector3(0, 1.6f, 5.2f), new Color(0.45f, 0.85f, 1f), 7f, 2.4f, "CaveGlow");
            var p = l.gameObject.AddComponent<Wickwood.WWPulse>(); p.targetLight = l; p.lightMin = 1.6f; p.lightMax = 2.8f; p.speed = 0.8f;
            WWAssets.SavePrefab(go, P + "Landmarks/Hidden_Cave.prefab");
        }

        // ---------------------------------------------------------------- placeholder hero: a little cat in a plum cloak
        static GameObject Part(GameObject parent, string name, WWModel md, Vector3 pos)
        {
            var go = md.Build("Hero_" + name, CM);
            go.name = name; go.transform.SetParent(parent.transform, false); go.transform.localPosition = pos;
            return go;
        }

        static void Character()
        {
            WWCharacters.Mender(); return; // the Mender (character sheet) replaces the old cat placeholder
#pragma warning disable CS0162
            var root = new GameObject("Hero_Placeholder");
            var body = new GameObject("Body"); body.transform.SetParent(root.transform, false);
            // cloak + belly
            var cloak = new WWModel { palette = Static };
            cloak.Add(G.Lathe(new[] { new Vector2(0, 0.08f), new Vector2(0.3f, 0.08f), new Vector2(0.3f, 0.08f), new Vector2(0.32f, 0.12f), new Vector2(0.27f, 0.35f), new Vector2(0.18f, 0.55f), new Vector2(0.1f, 0.62f), new Vector2(0, 0.63f) }, 20), Vector3.zero, Vector3.zero, Vector3.one, "cloak_plum");
            cloak.Add(G.Torus(0.14f, 0.05f, 16, 6), new Vector3(0, 0.6f, 0), new Vector3(90, 0, 0), Vector3.one, "scarf_teal");
            cloak.Add(G.Tube(new[] { new Vector3(0.08f, 0.6f, 0.12f), new Vector3(0.12f, 0.45f, 0.22f), new Vector3(0.16f, 0.32f, 0.25f) }, new[] { 0.04f, 0.035f, 0.03f }, 6), Vector3.zero, Vector3.zero, Vector3.one, "scarf_teal");
            cloak.Add(G.Icosphere(2), new Vector3(0, 0.3f, -0.22f), Vector3.zero, new Vector3(0.16f, 0.2f, 0.08f), "fur_light");
            cloak.Add(G.Icosphere(1), new Vector3(0, 0.56f, -0.14f), Vector3.zero, Vector3.one * 0.035f, "chest_gold", false);
            Part(body, "Cloak", cloak, Vector3.zero);
            // head
            var head = new WWModel { palette = Static };
            head.Add(G.Blob(3, 3, 0.03f, 2f), Vector3.zero, Vector3.zero, new Vector3(0.27f, 0.24f, 0.25f), "fur_grey");
            head.Add(G.Icosphere(2), new Vector3(0, -0.06f, -0.18f), Vector3.zero, new Vector3(0.13f, 0.09f, 0.1f), "fur_light");
            var e = G.Icosphere(2);
            foreach (float sx in new[] { -1f, 1f })
            {
                head.Add(e, new Vector3(sx * 0.1f, 0.03f, -0.215f), Vector3.zero, new Vector3(0.045f, 0.06f, 0.03f), "ink", false);
                head.Add(e, new Vector3(sx * 0.1f + 0.015f, 0.055f, -0.24f), Vector3.zero, Vector3.one * 0.016f, "white", false);
                head.Add(e, new Vector3(sx * 0.17f, -0.05f, -0.18f), Vector3.zero, new Vector3(0.05f, 0.03f, 0.02f), "cheek", false);
                for (int w = 0; w < 2; w++) head.Add(G.Box(new Vector3(0.12f, 0.006f, 0.006f)), new Vector3(sx * 0.22f, -0.05f + w * 0.03f, -0.17f), new Vector3(0, -sx * 20, sx * (w == 0 ? -8 : 8)), Vector3.one, "white", false);
            }
            head.Add(e, new Vector3(0, -0.03f, -0.27f), Vector3.zero, new Vector3(0.03f, 0.022f, 0.02f), "nose_pink", false);
            var headGo = Part(body, "Head", head, new Vector3(0, 0.82f, 0));
            foreach (float sx in new[] { -1f, 1f })
            {
                var ear = new WWModel { palette = Static };
                ear.Add(G.Cone(0.09f, 0.2f, 10), Vector3.zero, Vector3.zero, new Vector3(1, 1, 0.6f), "fur_grey");
                ear.Add(G.Cone(0.055f, 0.13f, 8), new Vector3(0, 0.02f, -0.03f), Vector3.zero, new Vector3(1, 1, 0.4f), "nose_pink", false);
                var earGo = Part(headGo, sx < 0 ? "EarL" : "EarR", ear, new Vector3(sx * 0.15f, 0.15f, 0.02f));
                earGo.transform.localEulerAngles = new Vector3(0, 0, -sx * 18f);
            }
            // tail (pivot at the back)
            var tail = new WWModel { palette = Static };
            var tp = G.Curve(new[] { Vector3.zero, new Vector3(0, 0.08f, 0.2f), new Vector3(0.05f, 0.3f, 0.35f), new Vector3(0.02f, 0.5f, 0.32f) }, 4);
            tail.Add(G.Tube(tp, G.Taper(tp.Length, 0.06f, 0.05f), 8, true, true), Vector3.zero, Vector3.zero, Vector3.one, "fur_grey");
            tail.Add(G.Icosphere(2), tp[tp.Length - 1], Vector3.zero, Vector3.one * 0.06f, "fur_light");
            Part(body, "Tail", tail, new Vector3(0, 0.18f, 0.22f));
            // feet (outside body so they don't squash)
            foreach (float sx in new[] { -1f, 1f })
            {
                var foot = new WWModel { palette = Static };
                foot.Add(G.Icosphere(2), Vector3.zero, Vector3.zero, new Vector3(0.08f, 0.06f, 0.11f), "fur_light");
                Part(root, sx < 0 ? "FootL" : "FootR", foot, new Vector3(sx * 0.12f, 0.05f, -0.02f));
            }
            WWAssets.SavePrefab(root, P + "Characters/Hero_Placeholder.prefab");
        }
    }
}
