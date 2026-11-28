// Wickwood editor toolkit - materials, terrain, river, paths and village assembly.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Wickwood.EditorTools
{
    public static class WWLayout
    {
        // Key locations (x, z) in world space. Village centre (Big Sun) is (0,0); north is +z.
        public static readonly Vector2 BigSun = new Vector2(0, 0);
        public static readonly Vector2 Gate = new Vector2(0, -26);
        public static readonly Vector2 Shed = new Vector2(-13, 9);
        public static readonly Vector2 Checklist = new Vector2(-7.4f, 7.6f);
        public static readonly Vector2 Fen = new Vector2(13.5f, 11);
        public static readonly Vector2 Well = new Vector2(9, -5);
        public static readonly Vector2 Pond = new Vector2(21, 19);
        public static readonly Vector2 Treehouse = new Vector2(27, 3);
        public static readonly Vector2 Beehive = new Vector2(-14, -10);
        public static readonly Vector2 Compost = new Vector2(12.5f, -17);
        public static readonly Vector2 Greenhouse = new Vector2(-24, 21);
        public static readonly Vector2 LanternTree = new Vector2(0, 48);
        public static readonly Vector2 LanternPlaza = new Vector2(0, 41.5f);
        public static readonly Vector2 Mender = new Vector2(-15, 33.5f);
        public static readonly Vector2 Woods = new Vector2(-55, 4);
        public static readonly Vector2 WoodsGlade = new Vector2(-53, 11);
        public static readonly Vector2 Cave = new Vector2(-63.5f, -12.5f);
        public static readonly Vector2 Ruins = new Vector2(33, -31);
        public static readonly Vector2 Spawn = new Vector2(0.8f, -35f);
        public static readonly Vector2 GardenArch = new Vector2(46f, -5.9f);
        public static readonly Vector2 WoodsArch = new Vector2(-59.5f, 10.5f);
        public const float BaseHeight = 2f;
        public const float WaterLevel = 1.55f;
        public const float PlazaRadius = 6.5f;

        public static readonly Vector3[][] Paths =
        {
            new[] { new Vector3(0,0,-64), new Vector3(1,0,-44), new Vector3(0,0,-26), new Vector3(-1.2f,0,-17), new Vector3(0.8f,0,-10), new Vector3(0,0,-5) },
            new[] { new Vector3(-5,0,3), new Vector3(-8.5f,0,5.5f), new Vector3(-12,0,6.2f) },
            new[] { new Vector3(5,0,3), new Vector3(9,0,6), new Vector3(12.6f,0,8.3f) },
            new[] { new Vector3(6,0,-1.5f), new Vector3(9,0,-1.8f), new Vector3(15,0,0.5f), new Vector3(21,0,2.5f), new Vector3(25,0,1.2f) },
            new[] { new Vector3(-5,0,-3), new Vector3(-9,0,-6.5f), new Vector3(-11.6f,0,-8.4f) },
            new[] { new Vector3(-0.6f,0,-18), new Vector3(4.5f,0,-18.5f), new Vector3(9.5f,0,-16.2f) },
            new[] { new Vector3(-14.5f,0,11.5f), new Vector3(-18,0,15.5f), new Vector3(-23,0,17.2f) },
            new[] { new Vector3(14.5f,0,13.5f), new Vector3(16.5f,0,15.3f) },
            new[] { new Vector3(0,0,5.5f), new Vector3(-1,0,14), new Vector3(2,0,24), new Vector3(0.5f,0,33), new Vector3(0,0,40) },
            new[] { new Vector3(25,0,1.2f), new Vector3(34,0,-4), new Vector3(48,0,-6), new Vector3(70,0,-2) },
            new[] { new Vector3(-11.6f,0,-8.4f), new Vector3(-15.5f,0,-6.2f), new Vector3(-20,0,-7.5f), new Vector3(-25,0,-11.5f), new Vector3(-38,0,-9), new Vector3(-49,0,-11), new Vector3(-58,0,-12.3f) },
            new[] { new Vector3(-0.8f,0,19), new Vector3(-6,0,25), new Vector3(-11,0,29.5f), new Vector3(-13.8f,0,30.2f) },
            new[] { new Vector3(9.5f,0,-16.2f), new Vector3(10.2f,0,-20.6f), new Vector3(15,0,-22.8f), new Vector3(25,0,-26.5f), new Vector3(31,0,-29) },
            new[] { new Vector3(-45,0,-10.3f), new Vector3(-49.5f,0,-2), new Vector3(-52.5f,0,5.5f), new Vector3(-53,0,11), new Vector3(-57,0,10.8f), new Vector3(-61,0,10.4f) },
        };
        public const int GatePath = 0, WestPath = 10;

        public static readonly Vector3[] River =
        {
            new Vector3(-60,0,30), new Vector3(-52,0,18), new Vector3(-45,0,6), new Vector3(-40,0,-6), new Vector3(-35,0,-20), new Vector3(-27,0,-33),
            new Vector3(-16,0,-42), new Vector3(-4,0,-49), new Vector3(8,0,-57), new Vector3(18,0,-70), new Vector3(27,0,-90), new Vector3(34,0,-122)
        };
        static Vector3[] _riverCurve;
        public static Vector3[] RiverCurve => _riverCurve ??= WWMeshGen.Curve(River, 10);
        public static float RiverHalfWidth(float t01) => Mathf.Lerp(1.6f, 2.5f, t01);

        static List<Vector3[]> _curves;
        public static List<Vector3[]> Curves
        {
            get
            {
                if (_curves == null) { _curves = new List<Vector3[]>(); foreach (var p in Paths) _curves.Add(WWMeshGen.Curve(p, 8)); }
                return _curves;
            }
        }

        static float SegDist(Vector2 q, Vector3[] c, out int seg, out float tt)
        {
            float best = 999f; seg = 0; tt = 0;
            for (int i = 0; i < c.Length - 1; i++)
            {
                Vector2 a = new Vector2(c[i].x, c[i].z), b = new Vector2(c[i + 1].x, c[i + 1].z);
                Vector2 ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-5f));
                float d = Vector2.Distance(q, a + ab * t);
                if (d < best) { best = d; seg = i; tt = t; }
            }
            return best;
        }

        public static float PathDistance(float x, float z)
        {
            float best = 999f; var q = new Vector2(x, z);
            foreach (var c in Curves) best = Mathf.Min(best, SegDist(q, c, out _, out _));
            return best;
        }

        /// Distance from the river's edge (negative = in the water) and the river's progress 0..1.
        public static float RiverDistance(float x, float z, out float halfW)
        {
            var c = RiverCurve;
            float d = SegDist(new Vector2(x, z), c, out int seg, out float t);
            float p = (seg + t) / (c.Length - 1);
            halfW = RiverHalfWidth(p);
            // spring pool at the source
            float pool = Vector2.Distance(new Vector2(x, z), new Vector2(c[0].x, c[0].z)) - 3.6f;
            return Mathf.Min(d - halfW, pool);
        }

        // Areas kept clear of random scatter: (centre, radius)
        public static readonly (Vector2 c, float r)[] Clear =
        {
            (BigSun, 11f), (Gate, 4f), (Shed, 7f), (Fen, 6.5f), (Well, 3.5f), (Pond, 8.5f), (Treehouse, 4.5f),
            (Beehive, 4f), (Compost, 4f), (Greenhouse, 6.5f), (Checklist, 1.5f), (new Vector2(-6, 13.5f), 3.5f),
            (LanternTree, 10f), (LanternPlaza, 6.5f), (Mender, 7f), (Cave, 9f), (Ruins, 10f), (WoodsGlade, 5f), (Spawn, 3f),
            (GardenArch, 4.5f), (WoodsArch, 4.5f), (Mender + new Vector2(6.2f, -3.6f), 3.5f)
        };

        public static float EllipsePond(float x, float z)
        {
            float dx = (x - Pond.x) / 6.8f, dz = (z - Pond.y) / 4.8f;
            return Mathf.Sqrt(dx * dx + dz * dz); // <1 inside the pond
        }

        public static float WoodsFactor(float x, float z) => Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(22f, 34f, Vector2.Distance(new Vector2(x, z), Woods)));
    }

    public static class WWVillage
    {
        const float TSize = 240f, THeight = 40f;
        static Vector3 TOrigin => new Vector3(-TSize * 0.5f, 0, -TSize * 0.5f);

        // ------------------------------------------------------------------ materials
        public static void CreateMaterials()
        {
            var pal = WWPalette.BuildTexture();
            var planks = WWTextures.Planks("T_Wood_Planks", 6, 3);
            var shingles = WWTextures.Shingles("T_Roof_Shingles", 10, 8, 5);
            var cobble = WWTextures.Cobble("T_Stone_Cobble", new Color(0.92f, 0.9f, 0.86f), new Color(0.55f, 0.52f, 0.48f), 9, 11);
            var plaster = WWTextures.Dirt("T_Plaster", new Color(0.97f, 0.95f, 0.9f), new Color(0.9f, 0.87f, 0.8f), 21, 0.0f);
            var water = WWTextures.Grass("T_Water_Ripple", new Color(0.82f, 0.92f, 0.95f), new Color(1f, 1f, 1f), 33);

            WWFeltTex.Fibers();              // wool-fibre detail for the felt shader
            WWFeltTex.UIPatch("UI_Rounded"); // stitched felt patches for menus and HUD
            // Opaque scenery uses the Wickwood felt shader.
            WWMat.MakeS("M_Palette", Color.white, pal);
            WWMat.MakeS("M_Palette_Plant", Color.white, pal, null, 0.13f, null, 0.1f, 0.22f, 3f);   // flowers, grass, bushes
            WWMat.MakeS("M_Palette_Tree", Color.white, pal, null, 0.012f, null, 0.1f, 0.2f, 16f);   // tree crowns sway gently
            WWMat.MakeS("M_Palette_Animal", Color.white, pal);                                    // felt animal friends
            WWMat.MakeS("M_Wood", new Color(0.70f, 0.46f, 0.29f), planks, new Vector2(0.5f, 0.5f));
            WWMat.MakeS("M_Wood_Light", new Color(0.86f, 0.64f, 0.42f), planks, new Vector2(0.6f, 0.6f));
            WWMat.MakeS("M_Wood_Dark", new Color(0.48f, 0.30f, 0.19f), planks, new Vector2(0.6f, 0.6f));
            WWMat.MakeS("M_Wood_Door", new Color(0.58f, 0.36f, 0.22f), planks, new Vector2(0.9f, 0.9f));
            WWMat.MakeS("M_Roof_Red", new Color(0.78f, 0.48f, 0.40f), shingles, new Vector2(0.6f, 0.6f));
            WWMat.MakeS("M_Roof_Green", new Color(0.54f, 0.64f, 0.50f), shingles, new Vector2(0.55f, 0.55f));
            WWMat.MakeS("M_Roof_Plum", new Color(0.72f, 0.56f, 0.62f), shingles, new Vector2(0.5f, 0.5f));
            WWMat.MakeS("M_Roof_Blue", new Color(0.46f, 0.56f, 0.78f), shingles, new Vector2(0.55f, 0.55f));
            WWMat.MakeS("M_Roof_Dome", new Color(0.66f, 0.47f, 0.33f), null, null); // brown felt cap, like the reference cottage // tiled around the curved cottage roof
            WWMat.MakeS("M_Stone_Cobble", new Color(0.78f, 0.72f, 0.64f), cobble, new Vector2(0.5f, 0.5f));
            WWMat.MakeS("M_Stone_Ruin", new Color(0.74f, 0.72f, 0.74f), cobble, new Vector2(0.45f, 0.45f));
            WWMat.MakeS("M_Plaster", new Color(0.97f, 0.91f, 0.80f), plaster, new Vector2(0.4f, 0.4f), 0, null, 0.08f);
            WWMat.MakeS("M_LanternGlow", new Color(1f, 0.82f, 0.52f), null, null, 0, new Color(1f, 0.66f, 0.32f) * 2.2f, 0.3f, 0f);
            WWMat.MakeS("M_WindowGlow", new Color(1f, 0.82f, 0.55f), null, null, 0, new Color(1f, 0.66f, 0.32f) * 1.8f, 0.5f, 0f);
            WWMat.MakeS("M_Glow_Purple", new Color(0.75f, 0.55f, 1f), null, null, 0, new Color(0.62f, 0.38f, 1f) * 3.2f, 0.4f, 0f);
            WWMat.MakeS("M_Glow_Cyan", new Color(0.35f, 0.9f, 0.92f), null, null, 0, new Color(0.1f, 0.75f, 0.85f) * 1.8f, 0.4f, 0f);
            WWMat.MakeS("M_Glow_Pink", new Color(1f, 0.6f, 0.8f), null, null, 0, new Color(1f, 0.38f, 0.66f) * 2.4f, 0.4f, 0f);
            WWMat.MakeS("M_Glow_Gold", new Color(1f, 0.86f, 0.45f), null, null, 0, new Color(1f, 0.74f, 0.3f) * 3f, 0.4f, 0f);
            WWMat.MakeS("M_Glow_Plant", new Color(0.25f, 0.85f, 0.85f), null, null, 0.13f, new Color(0.1f, 0.75f, 0.8f) * 1.3f, 0.4f, 0f, 3f);
            WWMat.MakeS("M_Glow_Plant_Pink", new Color(0.95f, 0.45f, 0.75f), null, null, 0.13f, new Color(0.9f, 0.2f, 0.6f) * 1.3f, 0.4f, 0f, 3f);
            WWMat.MakeS("M_Glow_Plant_Gold", new Color(1f, 0.8f, 0.35f), null, null, 0.13f, new Color(0.95f, 0.6f, 0.12f) * 1.4f, 0.4f, 0f, 3f);
            WWMat.MakeS("M_Cave_Dark", new Color(0.03f, 0.03f, 0.05f), null, null, 0, null, 0f, 0f);
            WWMat.Make("M_Mud", new Color(0.33f, 0.22f, 0.15f), 0.62f);
            WWMat.Make("M_Glass", new Color(0.80f, 0.93f, 0.95f, 0.22f), 0.95f, null, null, null, true);

            // ---- felt look per material family
            WWMat.Felt(WWMat.Get("M_Palette"), 0.6f, 0.012f, 0.72f);                 // props & buildings: short nap
            WWMat.Felt(WWMat.Get("M_Palette_Tree"), 0.75f, 0.035f, 0.58f, 20f, 0.1f, 0.4f); // fluffy wool crowns
            WWMat.Felt(WWMat.Get("M_Palette_Plant"), 0.6f, 0.014f, 0.7f, 26f);       // flowers, bushes, grass
            WWMat.Felt(WWMat.Get("M_Palette_Animal"), 0.85f, 0.022f, 0.6f, 30f, 0.05f, 0.45f); // fuzzy felt friends
            foreach (var w in new[] { "M_Wood", "M_Wood_Light", "M_Wood_Dark", "M_Wood_Door" }) WWMat.Felt(WWMat.Get(w), 0.3f, 0f, 0.7f, 18f, 0.06f, 0.2f);
            foreach (var r in new[] { "M_Roof_Red", "M_Roof_Green", "M_Roof_Plum", "M_Roof_Blue", "M_Roof_Dome" }) WWMat.Felt(WWMat.Get(r), 0.75f, 0.02f, 0.66f, 20f, 0.1f, 0.4f);
            WWMat.Felt(WWMat.Get("M_Plaster"), 0.65f, 0.01f, 0.75f, 24f, 0.06f, 0.35f);
            foreach (var c in new[] { "M_Stone_Cobble", "M_Stone_Ruin" }) WWMat.Felt(WWMat.Get(c), 0.4f, 0f, 0.7f, 18f, 0.06f, 0.2f);
            foreach (var g in new[] { "M_LanternGlow", "M_WindowGlow", "M_Glow_Purple", "M_Glow_Cyan", "M_Glow_Pink", "M_Glow_Gold", "M_Glow_Plant", "M_Glow_Plant_Pink", "M_Glow_Plant_Gold", "M_Cave_Dark" })
                WWMat.Felt(WWMat.Get(g), 0.15f, 0f, 0.7f, 22f, 0f, 0.1f);
            WWFeltFinal.Apply(); // final per-family felt tuning

            // Water (pond, well, river)
            var waterShader = Shader.Find("Wickwood/StylizedWater");
            Material Water(string name, bool river)
            {
                string path = WWPaths.Mats + "/" + name + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(waterShader); AssetDatabase.CreateAsset(m, path); }
                m.shader = waterShader;
                m.SetTexture("_RippleTex", water);
                m.SetVector("_Flow", river ? new Vector4(0f, 0.22f, 1f, 0) : new Vector4(0.025f, 0.018f, 0f, 0));
                m.SetFloat("_RippleScale", river ? 0.12f : 0.22f);
                m.SetFloat("_DepthRange", river ? 1.0f : 1.4f);
                m.SetFloat("_FoamWidth", river ? 0.4f : 0.3f); m.SetFloat("_Reflect", 0.32f); m.SetColor("_FoamColor", new Color(1f, 1f, 1f, 0.7f));
                EditorUtility.SetDirty(m); return m;
            }
            Water("M_Water", false);
            Water("M_River", true);

            // Particle materials
            var soft = WWTextures.SoftDot("T_SoftDot");
            var sparkle = WWTextures.Sparkle("T_Sparkle");
            var pShader = Shader.Find("Wickwood/ParticleGlow");
            Material P(string name, Texture t, Color c, bool additive)
            {
                string path = WWPaths.Mats + "/" + name + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(pShader); AssetDatabase.CreateAsset(m, path); }
                m.shader = pShader; m.SetTexture("_MainTex", t); m.SetColor("_Color", c);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", additive ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.renderQueue = 3100; m.enableInstancing = true;
                EditorUtility.SetDirty(m); return m;
            }
            P("M_P_Firefly", soft, new Color(1f, 0.85f, 0.4f) * 2.2f, true);
            P("M_P_FireflyCool", soft, new Color(0.45f, 0.95f, 1f) * 2.2f, true);
            P("M_P_Pollen", soft, new Color(1f, 0.95f, 0.8f) * 1.1f, true);
            P("M_P_Magic", sparkle, new Color(0.8f, 0.6f, 1f) * 2.5f, true);
            P("M_P_Smoke", soft, new Color(0.92f, 0.9f, 0.9f, 0.5f), false);
            P("M_P_Sparkle", sparkle, new Color(1f, 0.9f, 0.55f) * 2.5f, true);
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ terrain
        static TerrainLayer Layer(string name, Texture2D tex, float tile)
        {
            WWPaths.Ensure(WWPaths.Terrain);
            string path = WWPaths.Terrain + "/" + name + ".terrainlayer";
            var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (l == null) { l = new TerrainLayer(); AssetDatabase.CreateAsset(l, path); }
            l.diffuseTexture = tex; l.tileSize = new Vector2(tile, tile); l.smoothness = 0.05f; l.metallic = 0f;
            l.smoothnessSource = TerrainLayerSmoothnessSource.Constant; // stop the texture alpha acting as shininess
            EditorUtility.SetDirty(l);
            return l;
        }

        /// Natural ground height before flattening areas for buildings.
        public static float HeightRaw(float x, float z)
        {
            float d = new Vector2(x, z - 4f).magnitude;
            float h = WWLayout.BaseHeight;
            h += (Mathf.PerlinNoise(x * 0.045f + 3.1f, z * 0.045f + 7.7f) - 0.5f) * 0.9f;
            float rd = WWLayout.RiverDistance(x, z, out float hw);
            float valley = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4f, 22f, rd));
            float hills = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(46f, 105f, d)) * valley;
            h += hills * (5f + 18f * Mathf.PerlinNoise(x * 0.018f + 11f, z * 0.018f + 4f) + 4f * Mathf.PerlinNoise(x * 0.06f, z * 0.06f));
            // little knolls
            h += Mathf.SmoothStep(1.1f, 0f, Vector2.Distance(new Vector2(x, z), WWLayout.Treehouse + new Vector2(3, 2)) / 10f);
            h += Mathf.SmoothStep(0.8f, 0f, Vector2.Distance(new Vector2(x, z), WWLayout.Greenhouse + new Vector2(-4, 5)) / 12f);
            h += Mathf.SmoothStep(1.2f, 0f, Vector2.Distance(new Vector2(x, z), WWLayout.LanternTree + new Vector2(0, 5)) / 14f);
            return h;
        }

        public static float HeightAt(float x, float z)
        {
            float h = HeightRaw(x, z);
            // flatten under buildings and landmarks
            foreach (var (c, r, add) in new[] {
                (WWLayout.Shed, 4.5f, 0f), (WWLayout.Fen, 4.5f, 0f), (WWLayout.Greenhouse, 5f, 0.5f), (WWLayout.BigSun, 3f, 0f),
                (WWLayout.Mender, 5f, 0f), (WWLayout.LanternTree, 6f, 0.8f), (WWLayout.Ruins, 7f, 0f), (WWLayout.Cave, 6f, 99f), (WWLayout.WoodsGlade, 4f, 0f) })
            {
                float dd = Vector2.Distance(new Vector2(x, z), c);
                float w = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(r, r + 4f, dd));
                if (w <= 0) continue;
                float target = add > 50f ? HeightRaw(c.x, c.y) : WWLayout.BaseHeight + add;
                h = Mathf.Lerp(h, target, w * 0.9f);
            }
            // pond basin
            float e = WWLayout.EllipsePond(x, z);
            h -= Mathf.SmoothStep(1.5f, 0f, Mathf.InverseLerp(0.55f, 1.15f, e));
            // river channel
            float rd = WWLayout.RiverDistance(x, z, out float hw);
            float chan = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-hw * 0.6f, 2.6f, rd));
            h = Mathf.Lerp(h, Mathf.Min(h, WWLayout.WaterLevel - 0.9f), chan);
            return h;
        }

        public static Terrain BuildTerrain(Transform parent)
        {
            WWPaths.Ensure(WWPaths.Terrain);
            string tdPath = WWPaths.Terrain + "/TD_Village.asset";
            var td = AssetDatabase.LoadAssetAtPath<TerrainData>(tdPath);
            if (td == null) { td = new TerrainData(); AssetDatabase.CreateAsset(td, tdPath); }
            td.heightmapResolution = 513;
            td.size = new Vector3(TSize, THeight, TSize);
            td.alphamapResolution = 512;
            td.baseMapResolution = 1024;
            td.SetDetailResolution(1024, 32);

            int hr = td.heightmapResolution;
            var hs = new float[hr, hr];
            for (int y = 0; y < hr; y++)
                for (int x = 0; x < hr; x++)
                {
                    float wx = TOrigin.x + x / (float)(hr - 1) * TSize, wz = TOrigin.z + y / (float)(hr - 1) * TSize;
                    hs[y, x] = Mathf.Clamp01(HeightAt(wx, wz) / THeight);
                }
            td.SetHeights(0, 0, hs);

            // needle-felted ground: patchwork moss in sage / moss / olive / soft yellow-green, warm felt paths
            var mossCols = new[] { new Color(0.52f, 0.62f, 0.34f), new Color(0.60f, 0.67f, 0.36f), new Color(0.45f, 0.56f, 0.32f), new Color(0.66f, 0.68f, 0.40f), new Color(0.55f, 0.60f, 0.30f) };
            var mossDk = new[] { new Color(0.40f, 0.52f, 0.30f), new Color(0.46f, 0.56f, 0.32f), new Color(0.36f, 0.47f, 0.29f), new Color(0.52f, 0.58f, 0.33f) };
            var grass = WWTextures.FeltMoss("T_Ground_Grass", mossCols, 7, 1);
            var grassDk = WWTextures.FeltMoss("T_Ground_GrassDark", mossDk, 6, 2);
            var dirt = WWTextures.FeltPath("T_Ground_Dirt", new Color(0.80f, 0.64f, 0.46f), new Color(0.86f, 0.71f, 0.52f), 3);
            var soil = WWTextures.FeltPath("T_Ground_Soil", new Color(0.46f, 0.34f, 0.25f), new Color(0.54f, 0.40f, 0.29f), 4);
            var stone = WWTextures.Cobble("T_Ground_Stone", new Color(0.80f, 0.75f, 0.67f), new Color(0.58f, 0.53f, 0.46f), 10, 5);
            var moss = WWTextures.FeltMoss("T_Ground_Moss", new[] { new Color(0.34f, 0.46f, 0.36f), new Color(0.40f, 0.50f, 0.40f), new Color(0.30f, 0.42f, 0.36f) }, 6, 6);
            td.terrainLayers = new[] {
                Layer("TL_Grass", grass, 9f), Layer("TL_GrassDark", grassDk, 11f), Layer("TL_Dirt", dirt, 3.5f),
                Layer("TL_Soil", soil, 3f), Layer("TL_Stone", stone, 2.5f), Layer("TL_Moss", moss, 6f) };

            int ar = td.alphamapResolution;
            var al = new float[ar, ar, 6];
            var riverD = new float[ar, ar];
            for (int y = 0; y < ar; y++)
                for (int x = 0; x < ar; x++)
                {
                    float wx = TOrigin.x + (x + 0.5f) / ar * TSize, wz = TOrigin.z + (y + 0.5f) / ar * TSize;
                    var q = new Vector2(wx, wz);
                    float n = Mathf.PerlinNoise(wx * 0.06f + 50, wz * 0.06f + 20);
                    float far = Mathf.InverseLerp(30f, 70f, q.magnitude);
                    float dark = Mathf.Clamp01(Mathf.SmoothStep(0.35f, 0.7f, n) * 0.8f + far * 0.5f);
                    float woods = WWLayout.WoodsFactor(wx, wz);
                    float wob = (Mathf.PerlinNoise(wx * 0.4f, wz * 0.4f) - 0.5f) * 0.5f;
                    float pd = WWLayout.PathDistance(wx, wz);
                    float path = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(1.15f + wob, 1.95f + wob, pd));
                    float Circle(Vector2 c, float r) => Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(r - 1f, r + 0.6f, Vector2.Distance(q, c) + wob));
                    float dirtW = Mathf.Max(path, Mathf.Max(Circle(Vector2.zero, WWLayout.PlazaRadius), Circle(WWLayout.Gate, 3.4f)));
                    dirtW = Mathf.Max(dirtW, Mathf.Max(Circle(WWLayout.LanternPlaza, 6f), Circle(WWLayout.WoodsGlade, 4.5f)));
                    dirtW = Mathf.Max(dirtW, Circle(WWLayout.Cave + new Vector2(5, 0), 3.5f));
                    float soilW = 0;
                    var vb = q - new Vector2(-6f, 13.5f);
                    if (Mathf.Abs(vb.x) < 3.2f && Mathf.Abs(vb.y) < 2.4f) soilW = 1;
                    soilW = Mathf.Max(soilW, Circle(WWLayout.Compost + new Vector2(0.5f, -1.5f), 3f));
                    float pe = WWLayout.EllipsePond(wx, wz);
                    soilW = Mathf.Max(soilW, Mathf.SmoothStep(1, 0, Mathf.InverseLerp(0.9f, 1.12f, pe)) * 0.9f);
                    float rd = WWLayout.RiverDistance(wx, wz, out _);
                    riverD[y, x] = rd;
                    soilW = Mathf.Max(soilW, Mathf.SmoothStep(1, 0, Mathf.InverseLerp(0.2f, 0.9f, rd)));
                    float st = Mathf.Max(Circle(WWLayout.Well, 2.4f), Circle(Vector2.zero, 2.8f));
                    st = Mathf.Max(st, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.9f, rd)) * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(1.4f, 2.3f + wob, rd)));
                    float ruinsN = Mathf.PerlinNoise(wx * 0.35f, wz * 0.35f);
                    st = Mathf.Max(st, Circle(WWLayout.Ruins, 8f) * Mathf.SmoothStep(0.35f, 0.6f, ruinsN));
                    float w0 = (1 - dark) * (1 - woods), w1 = dark * (1 - woods), w5 = woods;
                    float rest = Mathf.Clamp01(1 - Mathf.Max(dirtW, Mathf.Max(soilW, st)));
                    w0 *= rest; w1 *= rest; w5 *= rest;
                    float w2 = dirtW * (1 - st), w3 = soilW * (1 - st), w4 = st;
                    float sum = w0 + w1 + w2 + w3 + w4 + w5;
                    al[y, x, 0] = w0 / sum; al[y, x, 1] = w1 / sum; al[y, x, 2] = w2 / sum; al[y, x, 3] = w3 / sum; al[y, x, 4] = w4 / sum; al[y, x, 5] = w5 / sum;
                }
            td.SetAlphamaps(0, 0, al);

            // detail meshes: grass tufts + tiny flowers
            string[] details = { "Grass_Tuft_A", "Grass_Tuft_B", "Grass_Tuft_Dry", "Detail_Flower_Red", "Detail_Flower_Yellow", "Detail_Flower_White", "Detail_Flower_Purple", "Detail_Flower_Pink" };
            var protos = new List<DetailPrototype>();
            foreach (var dn in details)
                protos.Add(new DetailPrototype
                {
                    prototype = WWAssets.LoadPrefab("Vegetation/" + dn), usePrototypeMesh = true, renderMode = DetailRenderMode.VertexLit, useInstancing = true,
                    minWidth = 0.7f, maxWidth = 1.25f, minHeight = 0.6f, maxHeight = 1.2f, noiseSpread = 0.4f,
                    healthyColor = Color.white, dryColor = new Color(0.95f, 0.92f, 0.8f), alignToGround = 0.6f, density = 1f
                });
            td.detailPrototypes = protos.ToArray();
            td.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
            int dr = td.detailResolution;
            var layers = new int[details.Length][,];
            for (int i = 0; i < details.Length; i++) layers[i] = new int[dr, dr];
            var rnd = new System.Random(42);
            for (int y = 0; y < dr; y++)
                for (int x = 0; x < dr; x++)
                {
                    float wx = TOrigin.x + (x + 0.5f) / dr * TSize, wz = TOrigin.z + (y + 0.5f) / dr * TSize;
                    int ax = Mathf.Clamp((int)((x + 0.5f) / dr * ar), 0, ar - 1), ay = Mathf.Clamp((int)((y + 0.5f) / dr * ar), 0, ar - 1);
                    float grassW = al[ay, ax, 0] + al[ay, ax, 1] + al[ay, ax, 5];
                    if (grassW < 0.75f || riverD[ay, ax] < 1.4f) continue;
                    if (WWLayout.EllipsePond(wx, wz) < 1.05f) continue;
                    float r = (float)rnd.NextDouble();
                    float clump = Mathf.PerlinNoise(wx * 0.15f + 9, wz * 0.15f + 2);
                    float distC = new Vector2(wx, wz - 4f).magnitude;
                    float dens = distC < 42f ? Mathf.Lerp(0.015f, 0.09f, clump * clump) : Mathf.Lerp(0.04f, 0.16f, clump);
                    if (r < dens) layers[r < dens * 0.5f ? 0 : r < dens * 0.94f ? 1 : 2][y, x] = 1;
                    else if (al[ay, ax, 5] < 0.5f)
                    {
                        float fl = Mathf.PerlinNoise(wx * 0.11f + 70, wz * 0.11f + 30);
                        if ((float)rnd.NextDouble() < (fl > 0.62f ? 0.05f : 0.006f)) layers[3 + rnd.Next(5)][y, x] = 1;
                    }
                }
            for (int i = 0; i < details.Length; i++) td.SetDetailLayer(0, 0, i, layers[i]);
            EditorUtility.SetDirty(td);

            var go = Terrain.CreateTerrainGameObject(td);
            go.name = "Village_Terrain";
            go.transform.SetParent(parent, false);
            go.transform.position = TOrigin;
            var t = go.GetComponent<Terrain>();
            var tm = WWMat.Get("M_Terrain");
            if (tm == null) { tm = new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit")); AssetDatabase.CreateAsset(tm, WWPaths.Mats + "/M_Terrain.mat"); }
            t.materialTemplate = tm;
            t.detailObjectDistance = 110f; t.detailObjectDensity = 1f; t.heightmapPixelError = 3f; t.basemapDistance = 160f; t.drawInstanced = true;
            t.shadowCastingMode = ShadowCastingMode.On;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.BatchingStatic);
            return t;
        }

        // ------------------------------------------------------------------ river
        static void BuildRiver(Transform parent)
        {
            var c = WWLayout.RiverCurve;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var n = new List<Vector3>(); var tris = new List<int>();
            float len = 0;
            for (int i = 0; i < c.Length; i++)
            {
                Vector3 dir = (i < c.Length - 1 ? c[i + 1] - c[i] : c[i] - c[i - 1]); dir.y = 0; dir.Normalize();
                Vector3 side = Vector3.Cross(Vector3.up, dir);
                float hw = WWLayout.RiverHalfWidth(i / (float)(c.Length - 1)) + 1.2f;
                if (i > 0) len += Vector3.Distance(c[i], c[i - 1]);
                Vector3 p = new Vector3(c[i].x, WWLayout.WaterLevel, c[i].z);
                v.Add(p - side * hw); v.Add(p + side * hw);
                n.Add(Vector3.up); n.Add(Vector3.up);
                uv.Add(new Vector2(0, len / 4f)); uv.Add(new Vector2(1, len / 4f));
                if (i > 0) { int a = (i - 1) * 2; tris.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); }
            }
            var mesh = new Mesh { name = "River_Water" }; mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(tris, 0); mesh.RecalculateBounds();
            WWMeshGen.FixWinding(mesh);
            mesh = WWAssets.SaveMesh(mesh, WWPaths.Models + "/Landmarks/River_Water.asset");
            var go = new GameObject("River_Water"); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = WWMat.Get("M_River"); mr.shadowCastingMode = ShadowCastingMode.Off;
            // invisible banks on both sides (open where a path crosses = the bridges)
            foreach (float sd in new[] { -1f, 1f })
            {
                var pts = new List<Vector3>();
                for (int i = 0; i < c.Length; i++)
                {
                    Vector3 dir = (i < c.Length - 1 ? c[i + 1] - c[i] : c[i] - c[i - 1]); dir.y = 0; dir.Normalize();
                    Vector3 side = Vector3.Cross(Vector3.up, dir);
                    float hw = WWLayout.RiverHalfWidth(i / (float)(c.Length - 1)) + 0.15f;
                    var q = new Vector3(c[i].x, 0, c[i].z) + side * sd * hw; q.y = Y(q.x, q.z);
                    pts.Add(q);
                }
                var c00 = c[0];
                WWWater.Barrier(parent, sd < 0 ? "River_Bank_Left" : "River_Bank_Right", pts, false,
                    m => WWLayout.PathDistance(m.x, m.z) < 1.1f || Vector2.Distance(new Vector2(m.x, m.z), new Vector2(c00.x, c00.z)) < 4.4f);
            }
            // cap across the far end of the river
            {
                var e = c[c.Length - 1]; var ed = (c[c.Length - 1] - c[c.Length - 2]); ed.y = 0; ed.Normalize(); var es = Vector3.Cross(Vector3.up, ed) * (WWLayout.RiverHalfWidth(1f) + 0.6f);
                var a = e - es; var b = e + es; a.y = Y(a.x, a.z); b.y = Y(b.x, b.z);
                WWWater.Barrier(parent, "River_End_Cap", new[] { a, b }, false, null, 3f);
            }
            var c0 = c[0];
            WWWater.Barrier(parent, "Spring_Bank", WWWater.Ellipse(new Vector3(c0.x, 0, c0.z), 5.0f, 5.0f, 24, Y), true);
            // spring pool at the source
            var pool = new GameObject("Spring_Pool"); pool.transform.SetParent(parent, false);
            pool.transform.position = new Vector3(c[0].x, WWLayout.WaterLevel + 0.005f, c[0].z);
            pool.AddComponent<MeshFilter>().sharedMesh = WWAssets.SaveMesh(WWMeshGen.Disc(4.6f, 40), WWPaths.Models + "/Landmarks/Spring_Pool.asset");
            pool.AddComponent<MeshRenderer>().sharedMaterial = WWMat.Get("M_Water");
        }

        static (Vector3 pos, Vector3 dir) Crossing(int pathIndex)
        {
            var pc = WWLayout.Curves[pathIndex]; var rc = WWLayout.RiverCurve;
            float best = 1e9f; Vector3 bp = Vector3.zero, bd = Vector3.forward;
            for (int i = 0; i < pc.Length - 1; i++)
                for (int j = 0; j < rc.Length; j++)
                {
                    float d = (new Vector2(pc[i].x, pc[i].z) - new Vector2(rc[j].x, rc[j].z)).sqrMagnitude;
                    if (d < best) { best = d; bp = (pc[i] + rc[j]) * 0.5f; bd = (pc[i + 1] - pc[i]).normalized; }
                }
            return (bp, bd);
        }

        // ------------------------------------------------------------------ placement helpers
        static Terrain _terrain;
        static float Y(float x, float z) => _terrain.SampleHeight(new Vector3(x, 0, z)) + _terrain.transform.position.y;

        static GameObject Place(string prefabRel, Transform parent, float x, float z, float rotY, float scale = 1f, float yOffset = 0f, string rename = null)
        {
            var pf = WWAssets.LoadPrefab(prefabRel);
            if (pf == null) { Debug.LogWarning("[Wickwood] missing prefab " + prefabRel); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            go.transform.position = new Vector3(x, Y(x, z) + yOffset, z);
            go.transform.rotation = Quaternion.Euler(0, rotY, 0);
            go.transform.localScale = Vector3.one * scale;
            if (rename != null) go.name = rename;
            return go;
        }

        static float Face(Vector2 from, Vector2 to)
        {
            Vector2 d = to - from;
            return Mathf.Atan2(-d.x, -d.y) * Mathf.Rad2Deg; // object's -Z (front) faces 'to'
        }

        static bool Clear(float x, float z, float pathMargin)
        {
            var p = new Vector2(x, z);
            foreach (var (c, r) in WWLayout.Clear) if (Vector2.Distance(p, c) < r) return false;
            if (WWLayout.PathDistance(x, z) < pathMargin) return false;
            if (WWLayout.RiverDistance(x, z, out _) < 2.2f) return false;
            if (WWLayout.EllipsePond(x, z) < 1.25f) return false;
            return true;
        }

        static Transform Find(string path) { var go = GameObject.Find(path); return go != null ? go.transform : null; }
        static Transform Group(string parentPath, string name)
        {
            var p = Find(parentPath); var t = p.Find(name);
            if (t == null) { t = new GameObject(name).transform; t.SetParent(p, false); }
            return t;
        }
        static void ClearChildren(Transform t) { if (t == null) return; for (int i = t.childCount - 1; i >= 0; i--) Object.DestroyImmediate(t.GetChild(i).gameObject); }

        static void Zone(Transform parent, string name, Vector2 p, float r, string desc, int prio = 1)
        {
            var go = new GameObject("Zone_" + name.Replace(" ", "_").Replace("'", ""));
            go.transform.SetParent(parent, false); go.transform.position = new Vector3(p.x, Y(p.x, p.y), p.y);
            var z = go.AddComponent<Wickwood.WWZone>(); z.displayName = name; z.radius = r; z.description = desc; z.priority = prio;
        }

        static Wickwood.WWInteractable Interact(Transform parent, string name, Vector3 pos, string prompt, string message, Wickwood.WWInteractable.Kind kind, Transform animated, float radius = 2.4f)
        {
            var go = new GameObject("Interact_" + name); go.transform.SetParent(parent, false); go.transform.position = pos;
            var it = go.AddComponent<Wickwood.WWInteractable>(); it.prompt = prompt; it.message = message; it.kind = kind; it.animated = animated; it.radius = radius;
            var fx = WWAssets.LoadPrefab("VFX/VFX_SparkleBurst");
            if (fx != null) { var f = (GameObject)PrefabUtility.InstantiatePrefab(fx, go.transform); f.transform.localPosition = Vector3.up * 1.2f; it.effect = f.GetComponent<ParticleSystem>(); }
            return it;
        }

        static VolumeProfile Profile(string name, System.Action<VolumeProfile> setup)
        {
            string path = WWPaths.Root + "/Settings/" + name + ".asset";
            var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (prof == null) { prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, path); }
            for (int i = prof.components.Count - 1; i >= 0; i--) { var c = prof.components[i]; prof.components.RemoveAt(i); Object.DestroyImmediate(c, true); }
            setup(prof);
            foreach (var c in prof.components) { c.name = c.GetType().Name; if (!AssetDatabase.Contains(c)) AssetDatabase.AddObjectToAsset(c, prof); }
            EditorUtility.SetDirty(prof);
            return prof;
        }

        static void LocalVolume(Transform parent, string name, Vector3 pos, Vector3 size, float blend, VolumeProfile prof)
        {
            var go = new GameObject("Volume_" + name); go.transform.SetParent(parent, false); go.transform.position = pos; 
            var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = size;
            var v = go.AddComponent<Volume>(); v.isGlobal = false; v.blendDistance = blend; v.priority = 5; v.sharedProfile = prof;
        }

        // ------------------------------------------------------------------ assemble the village
        public static void Assemble()
        {
            var env = Find("Environment");
            if (env == null) { Debug.LogError("[Wickwood] Open Village_Main first."); return; }
            Group("Environment/Buildings", "Menders_Home");
            foreach (var g in new[] { "Lantern_Tree", "River", "Bridges", "Fallen_Path", "Hidden_Cave", "Whispering_Woods" }) Group("Environment/Landmarks", g);
            Group("Environment/Vegetation", "Giant_Plants");
            Group("Environment", "Zones"); Group("Environment", "Interactables");
            foreach (var n in new[] { "Environment/Buildings", "Environment/Landmarks", "Environment/Vegetation", "Environment/Decorations" })
            {
                var t = Find(n); if (t == null) continue;
                foreach (Transform c in t) ClearChildren(c);
            }
            foreach (var n in new[] { "Environment/Terrain", "Environment/Paths", "Environment/Props", "Environment/Zones", "Environment/Interactables", "VFX", "Lighting/Probes" }) ClearChildren(Find(n));
            var lighting = Find("Lighting");
            for (int i = lighting.childCount - 1; i >= 0; i--) if (lighting.GetChild(i).name.StartsWith("Volume_")) Object.DestroyImmediate(lighting.GetChild(i).gameObject);

            _terrain = BuildTerrain(Find("Environment/Terrain"));
            var rng = new System.Random(77);
            float R() => (float)rng.NextDouble();

            // ---- buildings & landmarks
            var bigSun = Place("Landmarks/Big_Sun", Find("Environment/Landmarks/Big_Sun"), 0, 0, 0);
            Place("Landmarks/Flower_Gate", Find("Environment/Landmarks/Flower_Gate"), WWLayout.Gate.x, WWLayout.Gate.y, 0);
            Place("Buildings/Brambles_Shed", Find("Environment/Buildings/Brambles_Shed"), WWLayout.Shed.x, WWLayout.Shed.y, Face(WWLayout.Shed, new Vector2(-6, 3)), 1f, -0.1f);
            var check = Place("Landmarks/Garden_Checklist", Find("Environment/Decorations/Signs"), WWLayout.Checklist.x, WWLayout.Checklist.y, Face(WWLayout.Checklist, new Vector2(0, -3)));
            var fen = Place("Buildings/Fens_House", Find("Environment/Buildings/Fens_House"), WWLayout.Fen.x, WWLayout.Fen.y, Face(WWLayout.Fen, new Vector2(6, 2)), 1f, -0.1f);
            var well = Place("Landmarks/Threadwell", Find("Environment/Landmarks/Threadwell"), WWLayout.Well.x, WWLayout.Well.y, -20f);
            Place("Landmarks/Pips_Treehouse", Find("Environment/Landmarks/Pips_Treehouse"), WWLayout.Treehouse.x, WWLayout.Treehouse.y, Face(WWLayout.Treehouse, new Vector2(20, 0)));
            var pond = Place("Landmarks/Pond", Find("Environment/Landmarks/Pond"), WWLayout.Pond.x, WWLayout.Pond.y, 0);
            if (pond != null) pond.transform.position = new Vector3(WWLayout.Pond.x, WWLayout.BaseHeight - 0.55f, WWLayout.Pond.y);
            WWWater.Barrier(Find("Environment/Landmarks/Pond"), "Pond_Bank", WWWater.Ellipse(new Vector3(WWLayout.Pond.x, 0, WWLayout.Pond.y), 6.7f, 4.7f, 28, Y), true);
            var hive = Place("Landmarks/Beehive", Find("Environment/Landmarks/Beehive"), WWLayout.Beehive.x, WWLayout.Beehive.y, Face(WWLayout.Beehive, Vector2.zero), 1f, -0.14f);
            Place("Landmarks/Compost_And_Mud", Find("Environment/Landmarks/Compost_And_Mud"), WWLayout.Compost.x, WWLayout.Compost.y, Face(WWLayout.Compost, new Vector2(4, -18)), 1f, -0.05f);
            Place("Buildings/Greenhouse", Find("Environment/Buildings/Greenhouse"), WWLayout.Greenhouse.x, WWLayout.Greenhouse.y, Face(WWLayout.Greenhouse, new Vector2(-18, 15)), 1f, -0.12f);
            var lanternTree = Place("Landmarks/Lantern_Tree", Find("Environment/Landmarks/Lantern_Tree"), WWLayout.LanternTree.x, WWLayout.LanternTree.y, 0, 1f, -0.2f);
            Place("Buildings/Menders_Home", Find("Environment/Buildings/Menders_Home"), WWLayout.Mender.x, WWLayout.Mender.y, Face(WWLayout.Mender, new Vector2(-11, 29)), 1f, -0.1f);
            Place("Landmarks/Hidden_Cave", Find("Environment/Landmarks/Hidden_Cave"), WWLayout.Cave.x, WWLayout.Cave.y, Face(WWLayout.Cave, new Vector2(-50, -11.5f)), 1f, -0.15f);
            // smoke from Fen's chimney
            var smokePf = WWAssets.LoadPrefab("VFX/VFX_ChimneySmoke");
            if (fen != null && smokePf != null) { var s = (GameObject)PrefabUtility.InstantiatePrefab(smokePf, fen.transform); s.transform.localPosition = new Vector3(1.2f, 5.15f, 0.8f); }

            // ---- river + bridges
            var riverT = Find("Environment/Landmarks/River");
            BuildRiver(riverT);
            var bridges = Find("Environment/Landmarks/Bridges");
            foreach (var (pi, nm) in new[] { (WWLayout.GatePath, "Bridge_Gate_Road"), (WWLayout.WestPath, "Bridge_West_Woods") })
            {
                var (bp, bd) = Crossing(pi);
                float yaw = Mathf.Atan2(bd.x, bd.z) * Mathf.Rad2Deg;
                Vector3 e1 = bp + bd * 5.6f, e2 = bp - bd * 5.6f;
                float y = (Y(e1.x, e1.z) + Y(e2.x, e2.z)) * 0.5f - 0.05f;
                var b = Place("Props/Bridge_Arched", bridges, bp.x, bp.z, yaw, 1f, 0f, nm);
                b.transform.position = new Vector3(bp.x, y, bp.z);
            }
            // river banks: rocks, reeds, lilies
            var rc = WWLayout.RiverCurve;
            for (int i = 1; i < rc.Length - 1; i++)
            {
                if (i % 2 == 1) continue;
                Vector3 dir = (rc[i + 1] - rc[i - 1]).normalized; Vector3 side = Vector3.Cross(Vector3.up, dir);
                float hw = WWLayout.RiverHalfWidth(i / (float)(rc.Length - 1));
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 p = rc[i] + side * s * (hw + 0.4f + R() * 0.8f);
                    if (WWLayout.PathDistance(p.x, p.z) < 6f) continue;
                    if (R() < 0.55f) Place("Vegetation/Rock_" + "ABC"[rng.Next(3)], riverT, p.x, p.z, R() * 360, 0.6f + R() * 0.9f, -0.15f);
                    else if (R() < 0.6f) Place("Vegetation/Reeds", riverT, p.x, p.z, R() * 360, 0.9f + R() * 0.5f, -0.1f);
                }
            }
            for (int i = 0; i < 6; i++) { float a = R() * Mathf.PI * 2; var c0 = rc[0]; var lily = Place(i % 2 == 0 ? "Vegetation/Lily_Pad_Flower" : "Vegetation/Lily_Pad", riverT, c0.x + Mathf.Cos(a) * 2.6f, c0.z + Mathf.Sin(a) * 2.6f, R() * 360, 1f); if (lily) lily.transform.position = new Vector3(lily.transform.position.x, WWLayout.WaterLevel + 0.02f, lily.transform.position.z); }
            for (int i = 0; i < 12; i++) { float a = i / 12f * Mathf.PI * 2; var c0 = rc[0]; Place("Vegetation/Rock_" + "ABC"[i % 3], riverT, c0.x + Mathf.Cos(a) * 5f, c0.z + Mathf.Sin(a) * 5f, R() * 360, 0.9f + R() * 0.7f, -0.2f); }

            // ---- the Fallen Path ruins
            var ruins = Find("Environment/Landmarks/Fallen_Path");
            Vector2 rp = WWLayout.Ruins;
            Place("Landmarks/Ruin_Arch", ruins, rp.x, rp.y, Face(rp, new Vector2(25, -26.5f)) + 90f, 1f, -0.05f);
            Place("Landmarks/Ruin_Wall", ruins, rp.x + 4.5f, rp.y + 3f, 25f, 1f, -0.05f);
            Place("Landmarks/Ruin_Wall", ruins, rp.x - 3.5f, rp.y - 5f, 70f, 0.85f, -0.05f);
            Place("Landmarks/Ruin_Pillar", ruins, rp.x + 5f, rp.y - 3.5f, 10f);
            Place("Landmarks/Ruin_Pillar", ruins, rp.x - 5.5f, rp.y + 2.5f, 40f, 1.1f);
            Place("Landmarks/Ruin_Pillar_Fallen", ruins, rp.x + 2f, rp.y - 6f, 35f, 1f, -0.05f);
            Place("Landmarks/Ruin_Pillar_Fallen", ruins, rp.x - 6f, rp.y - 1.5f, 110f, 0.9f, -0.05f);
            var rchest = Place("Props/Treasure_Chest", ruins, rp.x + 1.5f, rp.y + 3.2f, Face(new Vector2(rp.x + 1.5f, rp.y + 3.2f), new Vector2(25, -26.5f)));
            if (rchest) { var it = rchest.GetComponent<Wickwood.WWInteractable>(); it.message = "You found a piece of an old map!"; }
            for (int i = 0; i < 6; i++) { float a = R() * Mathf.PI * 2, d = 6f + R() * 3f; Place("Vegetation/Glow_Plant_" + (i % 2 == 0 ? "Pink" : "Cyan"), ruins, rp.x + Mathf.Cos(a) * d, rp.y + Mathf.Sin(a) * d, R() * 360, 1.2f); }

            // ---- Whispering Woods glade
            var woods = Find("Environment/Landmarks/Whispering_Woods");
            var gl = WWLayout.WoodsGlade;
            string[] glow = { "Mushroom_Giant_Teal_Glow", "Mushroom_Giant_Purple_Glow" };
            for (int i = 0; i < 7; i++) { float a = i / 7f * Mathf.PI * 2 + 0.3f, d = 5.5f + R() * 1.5f; if (WWLayout.RiverDistance(gl.x + Mathf.Cos(a) * d, gl.y + Mathf.Sin(a) * d, out _) < 2f) continue; Place("Vegetation/" + glow[i % 2], woods, gl.x + Mathf.Cos(a) * d, gl.y + Mathf.Sin(a) * d, R() * 360, 0.8f + R() * 0.7f); }
            for (int i = 0; i < 14; i++) { float a = R() * Mathf.PI * 2, d = 3.5f + R() * 4f; if (WWLayout.RiverDistance(gl.x + Mathf.Cos(a) * d, gl.y + Mathf.Sin(a) * d, out _) < 1.5f) continue; Place("Vegetation/Glow_Plant_" + (i % 3 == 0 ? "Pink" : i % 3 == 1 ? "Gold" : "Cyan"), woods, gl.x + Mathf.Cos(a) * d, gl.y + Mathf.Sin(a) * d, R() * 360, 1f + R() * 0.6f); }
            Place("Vegetation/Rock_C", woods, gl.x + 1.5f, gl.y + 4.2f, 30, 1.6f, -0.2f);

            // ---- Lantern Tree clearing
            var lt = Find("Environment/Landmarks/Lantern_Tree");
            string[] giants = { "Flower_Giant_Daisy", "Flower_Giant_Pink", "Flower_Giant_Lilac" };
            for (int i = 0; i < 9; i++)
            {
                float a = Mathf.Lerp(200f, 340f, i / 8f) * Mathf.Deg2Rad; float d = 8.5f + R() * 2.5f;
                float x = WWLayout.LanternPlaza.x + Mathf.Cos(a) * d * 1.2f, z = WWLayout.LanternPlaza.y + 3f + Mathf.Sin(a) * -d * 0.4f;
                if (WWLayout.PathDistance(x, z) < 2.5f) continue;
                Place("Vegetation/" + giants[i % 3], lt, x, z, R() * 360, 0.9f + R() * 0.5f);
            }
            Place("Vegetation/Mushroom_Giant_Red", lt, -9f, 47f, 20, 1.2f);
            Place("Vegetation/Mushroom_Giant_Brown", lt, 9.5f, 49f, 80, 1.0f);
            Place("Vegetation/Mushroom_Giant_Purple_Glow", lt, 7f, 53f, 0, 1.3f);
            Place("Props/Bench", lt, -4.6f, 39f, Face(new Vector2(-4.6f, 39f), WWLayout.LanternPlaza));
            Place("Props/Bench", lt, 4.6f, 39f, Face(new Vector2(4.6f, 39f), WWLayout.LanternPlaza));

            // ---- giant plants scattered along the meadows
            var gp = Find("Environment/Vegetation/Giant_Plants");
            (string, Vector2)[] gPlaced = {
                ("Flower_Giant_Daisy", new Vector2(4.5f, 18f)), ("Flower_Giant_Pink", new Vector2(5.8f, 27f)), ("Flower_Giant_Lilac", new Vector2(-4.6f, 21f)),
                ("Mushroom_Giant_Red", new Vector2(-19.5f, 4f)), ("Mushroom_Giant_Brown", new Vector2(18.5f, -7.5f)), ("Flower_Giant_Pink", new Vector2(-6.5f, -20f)),
                ("Flower_Giant_Daisy", new Vector2(6.5f, -23f)), ("Mushroom_Giant_Red", new Vector2(21f, -18f)), ("Flower_Giant_Lilac", new Vector2(-18f, 26f)),
                ("Mushroom_Giant_Brown", new Vector2(-28f, -6f)), ("Mushroom_Giant_Red", new Vector2(-33f, -14f)), ("Flower_Giant_Daisy", new Vector2(14f, 26f)),
                ("Glow_Plant_Gold", new Vector2(-3f, 36f)), ("Glow_Plant_Pink", new Vector2(3.2f, 36.5f)), ("Mushroom_Giant_Teal_Glow", new Vector2(-41f, 1f)) };
            foreach (var (n, p) in gPlaced) if (WWLayout.PathDistance(p.x, p.y) > 2.2f) Place("Vegetation/" + n, gp, p.x, p.y, R() * 360, 0.9f + R() * 0.4f);

            // ---- village props
            var props = Find("Environment/Props");
            for (int i = 0; i < 3; i++) Place(i == 1 ? "Props/Planter_Flowers" : "Props/Planter_Tomato", props, -6f, 12.2f + i * 1.25f, 8f);
            Place("Props/Bench", props, -3.2f, 6.2f, Face(new Vector2(-3.2f, 6.2f), Vector2.zero));
            Place("Props/Bench", props, 5.9f, -3.9f, Face(new Vector2(5.9f, -3.9f), Vector2.zero));
            Place("Props/Barrel", props, 11.3f, -14.8f, 30);
            Place("Props/Crate", props, -10.4f, -12.5f, 15);
            var gateSign = Place("Props/Signpost", props, 2.6f, -21.5f, Face(new Vector2(2.6f, -21.5f), new Vector2(0, -30)));
            Place("Props/Flowerpot_Small", props, 1.9f, -2.6f, 0);
            Place("Props/Flowerpot_Purple", props, -2.3f, -2.1f, 0);
            Place("Props/Flowerpot_Small", props, 7.4f, -6.9f, 0, 0.9f);
            Place("Props/Mailbox", props, 9.6f, 7.8f, Face(new Vector2(9.6f, 7.8f), new Vector2(9, 6)));

            // ---- fences: garden, gate road, and the ring around Threadwell Green (with gaps for paths)
            var fences = Find("Environment/Decorations/Fences");
            void FenceSeg(Vector2 p, Vector2 d) => Place("Props/Fence_Segment", fences, p.x, p.y, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg - 90f, 1f, -0.05f);
            void FenceLine(Vector2 a, Vector2 b)
            {
                float len = Vector2.Distance(a, b); int n = Mathf.Max(1, Mathf.RoundToInt(len / 2f));
                for (int i = 0; i < n; i++) FenceSeg(Vector2.Lerp(a, b, (i + 0.5f) / n), (b - a).normalized);
            }
            FenceLine(new Vector2(-9.6f, 11f), new Vector2(-9.6f, 16.4f));
            FenceLine(new Vector2(-9.6f, 16.4f), new Vector2(-2.4f, 16.4f));
            FenceLine(new Vector2(-2.4f, 16.4f), new Vector2(-2.4f, 12.6f));
            FenceLine(new Vector2(-4.5f, -24f), new Vector2(-12f, -22.5f));
            FenceLine(new Vector2(4.5f, -24f), new Vector2(8.5f, -22.8f));
            FenceLine(new Vector2(-19f, 24.5f), new Vector2(-27.5f, 27f));
            const float ringR = 10.2f; int ringN = 32;
            for (int i = 0; i < ringN; i++)
            {
                float a = (i + 0.5f) / ringN * Mathf.PI * 2f;
                Vector2 p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * ringR;
                if (WWLayout.PathDistance(p.x, p.y) < 2.4f) continue;
                FenceSeg(p, new Vector2(-Mathf.Sin(a), Mathf.Cos(a)));
            }

            // ---- lanterns along the paths
            var lanterns = Find("Environment/Decorations/Lanterns");
            Vector2[] lp = { new Vector2(-2.1f, -9.5f), new Vector2(2.4f, -15.5f), new Vector2(-2.2f, -22f), new Vector2(2.2f, -25.6f), new Vector2(-2.2f, -25.6f),
                             new Vector2(-6.6f, 6.6f), new Vector2(7.2f, 2.6f), new Vector2(11.3f, 9.9f), new Vector2(12.6f, -2.3f), new Vector2(19f, 3.6f),
                             new Vector2(-7.4f, -7.3f), new Vector2(6.2f, -20.2f), new Vector2(-17f, 13.6f), new Vector2(-1.9f, 10f), new Vector2(3.6f, 21f),
                             new Vector2(6.2f, 4.9f), new Vector2(-5.6f, -4.9f), new Vector2(24.2f, -0.2f), new Vector2(-2.2f, 30f), new Vector2(2.2f, 37f),
                             new Vector2(-6.2f, 28.9f), new Vector2(-21f, -13.8f), new Vector2(-33f, -11.5f), new Vector2(19f, -24.5f), new Vector2(2.6f, -40f), new Vector2(-1.8f, -46f) };
            foreach (var p in lp) Place("Props/Lantern_Post", lanterns, p.x, p.y, R() * 90f);

            // ---- stepping stones around the plaza
            var paths = Find("Environment/Paths");
            for (int i = 0; i < 14; i++) { float a = i / 14f * Mathf.PI * 2f; Place("Vegetation/Stepping_Stone", paths, Mathf.Cos(a) * 4.4f, Mathf.Sin(a) * 4.4f, a * 57f, 1f + (i % 3) * 0.15f, 0.02f); }
            for (int i = 0; i < 10; i++) { float a = i / 10f * Mathf.PI * 2f; Place("Vegetation/Stepping_Stone", paths, WWLayout.LanternPlaza.x + Mathf.Cos(a) * 3.6f, WWLayout.LanternPlaza.y + Mathf.Sin(a) * 3.6f, a * 57f, 1.1f, 0.02f); }

            // ---- flowers
            var flowers = Find("Environment/Vegetation/Flowers");
            string[] fl = { "Flower_Daisy_White", "Flower_Tulip_Red", "Flower_Cluster_Pink", "Flower_Tulip_Yellow", "Flower_Daisy_Pink", "Flower_Cluster_Blue", "Flower_Tulip_Purple", "Flower_Cluster_Orange" };
            for (int i = 0; i < 26; i++) { float a = i / 26f * Mathf.PI * 2 + R() * 0.1f, d = 2.0f + R() * 0.45f; Place("Vegetation/" + fl[i % fl.Length], flowers, Mathf.Cos(a) * d, Mathf.Sin(a) * d, R() * 360, 1.3f + R() * 0.4f); }
            for (int i = 0; i < 14; i++) { float a = i / 14f * Mathf.PI * 2, d = 2.1f + R() * 0.5f; Place("Vegetation/" + fl[(i + 3) % fl.Length], flowers, WWLayout.Well.x + Mathf.Cos(a) * d, WWLayout.Well.y + Mathf.Sin(a) * d, R() * 360, 1.2f + R() * 0.4f); }
            int placed = 0;
            for (int tries = 0; tries < 4000 && placed < 340; tries++)
            {
                float x = -45 + R() * 90, z = -50 + R() * 100;
                float pd = WWLayout.PathDistance(x, z);
                if (pd < 1.9f || pd > 3.4f || !Clear(x, z, 1.9f)) continue;
                Place("Vegetation/" + fl[rng.Next(fl.Length)], flowers, x, z, R() * 360, 1.1f + R() * 0.5f);
                placed++;
            }

            // ---- mushrooms, rocks and bushes
            var mush = Find("Environment/Vegetation/Mushrooms");
            var rocks = Find("Environment/Decorations/Rocks");
            var bushes = Find("Environment/Vegetation/Bushes");
            string[] bushNames = { "Bush_A", "Bush_B", "Bush_Pink", "Bush_Berry", "Bush_Flowering" };
            for (int i = 0, n = 0; i < 6000 && n < 200; i++)
            {
                float x = -75 + R() * 140, z = -60 + R() * 120;
                if (!Clear(x, z, 2.6f)) continue;
                float k = R(); bool inWoods = WWLayout.WoodsFactor(x, z) > 0.5f;
                if (k < 0.25f) Place("Vegetation/" + (inWoods ? (R() < 0.5f ? "Glow_Plant_Cyan" : "Mushroom_Brown") : (R() < 0.6f ? "Mushroom_Red" : "Mushroom_Brown")), mush, x, z, R() * 360, 0.9f + R() * 1.2f);
                else if (k < 0.5f) Place("Vegetation/Rock_" + "ABC"[rng.Next(3)], rocks, x, z, R() * 360, 0.7f + R() * 1.2f, -0.1f);
                else Place("Vegetation/" + bushNames[rng.Next(bushNames.Length)], bushes, x, z, R() * 360, 0.8f + R() * 0.7f);
                n++;
            }

            // ---- trees: hand-placed feature trees + forest ring + Whispering Woods
            var trees = Find("Environment/Vegetation/Trees");
            (string, Vector2, float)[] feature = {
                ("Tree_Blossom_A", new Vector2(-6.2f, -24.8f), 1.0f), ("Tree_Twisted_Lantern_Pink", new Vector2(6.8f, -28f), 1.0f), ("Tree_Round_B", new Vector2(-9.5f, -18f), 1.1f),
                ("Tree_Twisted_Peach", new Vector2(-18f, 4f), 1.1f), ("Tree_Round_A", new Vector2(-19.5f, -3f), 1.2f), ("Tree_Twisted_Lantern", new Vector2(18.5f, 9f), 1.0f),
                ("Tree_Twisted_Mint", new Vector2(6f, 15.5f), 1.0f), ("Tree_Blossom_B", new Vector2(-8f, 22f), 1.1f), ("Tree_Twisted_Gold", new Vector2(16f, -10f), 1.0f),
                ("Tree_Pine_A", new Vector2(31f, 10f), 1.2f), ("Tree_Pine_B", new Vector2(35.5f, 3.5f), 1.3f), ("Tree_Twisted_Lavender", new Vector2(-21f, -14f), 1.1f),
                ("Tree_Round_B", new Vector2(9f, 26f), 1.1f), ("Tree_Twisted_Pink", new Vector2(-30f, 10f), 1.1f), ("Tree_Round_A", new Vector2(24f, -13f), 1.2f),
                ("Tree_Twisted_Lantern", new Vector2(-4.5f, 32f), 1.0f), ("Tree_Twisted_Lantern_Pink", new Vector2(5f, 30.5f), 1.0f), ("Tree_Twisted_Lantern", new Vector2(-4.2f, -42f), 1.0f),
                ("Tree_Twisted_Lavender", new Vector2(11.5f, 44f), 1.3f), ("Tree_Twisted_Pink", new Vector2(-11.5f, 42f), 1.3f), ("Tree_Twisted_Lantern", new Vector2(-28f, -16.5f), 1.0f),
                ("Tree_Twisted_Lantern_Pink", new Vector2(22f, -22f), 1.0f) };
            var placedPts = new List<Vector2>();
            foreach (var (n, p, s) in feature) { Place("Vegetation/" + n, trees, p.x, p.y, R() * 360, s, -0.1f); placedPts.Add(p); }

            string[] forest = { "Tree_Round_A", "Tree_Round_B", "Tree_Round_C", "Tree_Round_D", "Tree_Tall_A", "Tree_Blossom_A", "Tree_Blossom_B", "Tree_Blossom_C", "Tree_Pine_A", "Tree_Pine_B",
                                "Tree_Twisted_Lavender", "Tree_Twisted_Peach", "Tree_Twisted_Mint", "Tree_Twisted_Gold", "Tree_Twisted_Pink" };
            float[] weight = { 1f, 1f, 0.8f, 0.8f, 0.6f, 0.9f, 0.8f, 0.7f, 0.5f, 0.5f, 0.9f, 0.8f, 0.8f, 0.7f, 0.9f };
            string[] woodsTrees = { "Tree_Woods_Teal", "Tree_Woods_Night", "Tree_Woods_Plum", "Tree_Twisted_Lavender", "Tree_Pine_B" };
            float tot = 0; foreach (var w in weight) tot += w;
            for (int i = 0; i < 14000 && placedPts.Count < 520; i++)
            {
                float a = R() * Mathf.PI * 2f, d = Mathf.Lerp(24f, 112f, Mathf.Sqrt(R()));
                float x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d + 4f;
                if (Mathf.Abs(x) > 114 || Mathf.Abs(z) > 114) continue;
                if (!Clear(x, z, 3.2f)) continue;
                float wf = WWLayout.WoodsFactor(x, z);
                float minD = wf > 0.5f ? 5.2f : d < 40 ? 7.5f : 4.8f;
                bool ok = true; foreach (var q in placedPts) if ((q - new Vector2(x, z)).sqrMagnitude < minD * minD) { ok = false; break; }
                if (!ok) continue;
                string pick;
                if (R() < wf) pick = woodsTrees[rng.Next(woodsTrees.Length)];
                else { float k = R() * tot; int idx = 0; while (k > weight[idx]) { k -= weight[idx]; idx++; } pick = forest[idx]; }
                float sc = Mathf.Lerp(0.95f, 1.5f, R()) * (d > 70 ? 1.25f : 1f) * (pick.Contains("Twisted") || pick.Contains("Woods") ? 1.15f : 1f);
                Place("Vegetation/" + pick, trees, x, z, R() * 360, sc, -0.1f);
                placedPts.Add(new Vector2(x, z));
                if (R() < (wf > 0.5f ? 0.3f : d > 40 ? 0.3f : 0f))
                    Place("Vegetation/" + (wf > 0.5f ? (R() < 0.4f ? glow[rng.Next(2)] : "Glow_Plant_Cyan") : bushNames[rng.Next(bushNames.Length)]), wf > 0.5f ? woods : bushes, x + (R() - 0.5f) * 5, z + (R() - 0.5f) * 5, R() * 360, 0.7f + R() * 0.6f);
            }

            // ---- creatures and atmosphere
            var vfx = Find("VFX");
            void Fx(string n, Vector3 p, float scale = 1f) { var pf = WWAssets.LoadPrefab("VFX/" + n); if (pf == null) return; var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, vfx); g.transform.position = new Vector3(p.x, Y(p.x, p.z) + p.y, p.z); g.transform.localScale = Vector3.one * scale; }
            Fx("VFX_Pollen", new Vector3(0, 0, 4));
            Fx("VFX_Fireflies_Warm", new Vector3(0, 0, 0)); Fx("VFX_Fireflies_Warm", new Vector3(0, 0, 38)); Fx("VFX_Fireflies_Warm", new Vector3(22, 0, -4)); Fx("VFX_Fireflies_Warm", new Vector3(-20, 0, 20));
            Fx("VFX_Fireflies_Cool", new Vector3(-54, 0, 6)); Fx("VFX_Fireflies_Cool", new Vector3(-56, 0, -18)); Fx("VFX_Fireflies_Cool", new Vector3(30, 0, -32), 0.6f);
            Vector2[] bf = { new Vector2(2, -4), new Vector2(-3, 3), new Vector2(9, -7), new Vector2(-14, -12), new Vector2(-6, 12), new Vector2(15, 14), new Vector2(-3, 22), new Vector2(3, 40), new Vector2(-12, 30), new Vector2(18, -18), new Vector2(-22, 18), new Vector2(26, 8) };
            for (int i = 0; i < bf.Length * 2; i++)
            {
                var p = bf[i % bf.Length] + new Vector2(R() * 3 - 1.5f, R() * 3 - 1.5f);
                var b = Place("Props/Butterfly_" + "ABCD"[i % 4], vfx, p.x, p.y, R() * 360, 1.6f, 0.6f + R());
                if (b) { var w = b.GetComponent<Wickwood.WWButterfly>(); w.radius = 3.5f + R() * 2f; }
            }
            if (hive != null)
            {
                for (int i = 0; i < 6; i++)
                {
                    var bee = (GameObject)PrefabUtility.InstantiatePrefab(WWAssets.LoadPrefab("Landmarks/Bee"), vfx);
                    bee.transform.position = hive.transform.position + Vector3.up * 1.6f;
                    var o = bee.AddComponent<Wickwood.WWOrbiter>(); o.center = hive.transform.position; o.radius = 1.3f; o.height = 1.5f; o.speed = 1.8f;
                }
            }
            var head = bigSun != null ? bigSun.transform.Find("Big_Sun_Head") : null;
            if (head != null) { var sw = head.gameObject.AddComponent<Wickwood.WWSway>(); sw.amplitude = new Vector3(3f, 4f, 3f); sw.speed = 0.7f; }

            // ---- named areas (location banner) and interactions
            var zones = Find("Environment/Zones");
            Zone(zones, "Threadwell Green", Vector2.zero, 14f, "The heart of Wickwood", 0);
            Zone(zones, "Big Sun", Vector2.zero, 4.5f, "Big Sun is drooping... it needs water!", 2);
            Zone(zones, "The Flower Gate", WWLayout.Gate, 5f, "Welcome to Threadwell Green!");
            Zone(zones, "Bramble's Shed", WWLayout.Shed, 6.5f, "Bramble keeps the garden tools here");
            Zone(zones, "Fen's House", WWLayout.Fen, 6.5f, "Cosy, warm and smelling of fresh bread");
            Zone(zones, "Threadwell", WWLayout.Well, 3.6f, "Make a wish!", 2);
            Zone(zones, "Pip's Treehouse", WWLayout.Treehouse, 6.5f, "Pip's secret lookout");
            Zone(zones, "Lily Pond", WWLayout.Pond, 8.5f, "Frogs not included... yet");
            Zone(zones, "The Beehive", WWLayout.Beehive, 5f, "Bzzz! The bees are busy");
            Zone(zones, "Compost & Mud", WWLayout.Compost, 5f, "Squelchy, but good for the garden");
            Zone(zones, "The Greenhouse", WWLayout.Greenhouse, 6.5f, "Seedlings growing nice and warm");
            Zone(zones, "The Mender's Home", WWLayout.Mender, 7.5f, "A cozy home filled with warmth and hope");
            Zone(zones, "The Lantern Tree", WWLayout.LanternTree + new Vector2(0, -3), 12f, "The oldest tree in Wickwood");
            Zone(zones, "The Whispering Woods", WWLayout.Woods, 30f, "Shhh... the trees are whispering", 0);
            Zone(zones, "The Hidden Cave", WWLayout.Cave, 8f, "Something glimmers in the dark...", 2);
            Zone(zones, "The Fallen Path", WWLayout.Ruins, 12f, "Old stones from a forgotten time");
            Zone(zones, "Babbling Brook", new Vector2(0.5f, -51.5f), 7f, "Listen to the water sing", 1);
            Zone(zones, "Babbling Brook", new Vector2(-39f, -9f), 7f, "Listen to the water sing", 1);
            var inter = Find("Environment/Interactables");
            if (bigSun != null) Interact(inter, "BigSun", new Vector3(0, Y(0, -2.6f), -2.6f), "Water Big Sun", "Big Sun drinks it all up and beams with joy!", Wickwood.WWInteractable.Kind.BigSun, head, 2.6f);
            if (well != null) Interact(inter, "Threadwell", well.transform.position + new Vector3(0, 0, -1.6f), "Make a wish", "Plink! You toss in a shiny pebble. Your wish is safe in Threadwell.", Wickwood.WWInteractable.Kind.Bounce, well.transform, 2.4f);
            if (check != null) Interact(inter, "Checklist", check.transform.position, "Read", "Garden Checklist: sweep the shed (done!)  sort the seeds (done!)  water Big Sun", Wickwood.WWInteractable.Kind.Message, null, 2f);
            if (gateSign != null) Interact(inter, "GateSign", gateSign.transform.position, "Read", "Welcome to Threadwell Green! Please be kind to the flowers.", Wickwood.WWInteractable.Kind.Message, null, 2f);
            if (hive != null) Interact(inter, "Beehive", hive.transform.position + new Vector3(0, 0, -2.4f), "Listen", "Bzzz... the bees are making honey for the whole village!", Wickwood.WWInteractable.Kind.Bounce, hive.transform, 2.6f);
            var pip = Find("Environment/Landmarks/Pips_Treehouse");
            if (pip != null && pip.childCount > 0) Interact(inter, "Treehouse", pip.GetChild(0).position + pip.GetChild(0).forward * -2.8f, "Call for Pip", "\"Up here!\" calls Pip. \"Come and see the view!\"", Wickwood.WWInteractable.Kind.Message, null, 2.6f);

            // ---- mood: cooler, darker woods / ruins / cave, magical Lantern Tree
            var woodsProf = Profile("VP_WhisperingWoods", p =>
            {
                var wb = p.Add<WhiteBalance>(true); wb.temperature.Override(-22f); wb.tint.Override(8f);
                var ca = p.Add<ColorAdjustments>(true); ca.postExposure.Override(-0.35f); ca.saturation.Override(8f); ca.colorFilter.Override(new Color(0.84f, 0.9f, 1f));
                var b = p.Add<Bloom>(true); b.intensity.Override(1.0f); b.threshold.Override(0.85f);
                var v = p.Add<Vignette>(true); v.intensity.Override(0.32f);
            });
            var ruinsProf = Profile("VP_FallenPath", p =>
            {
                var wb = p.Add<WhiteBalance>(true); wb.temperature.Override(-12f);
                var ca = p.Add<ColorAdjustments>(true); ca.postExposure.Override(-0.15f); ca.saturation.Override(-8f);
                var v = p.Add<Vignette>(true); v.intensity.Override(0.3f);
            });
            var caveProf = Profile("VP_HiddenCave", p =>
            {
                var wb = p.Add<WhiteBalance>(true); wb.temperature.Override(-28f);
                var ca = p.Add<ColorAdjustments>(true); ca.postExposure.Override(-0.6f);
                var b = p.Add<Bloom>(true); b.intensity.Override(1.3f);
                var v = p.Add<Vignette>(true); v.intensity.Override(0.38f);
            });
            var magicProf = Profile("VP_LanternTree", p =>
            {
                var ca = p.Add<ColorAdjustments>(true); ca.colorFilter.Override(new Color(1f, 0.93f, 1.04f)); ca.saturation.Override(6f);
                var b = p.Add<Bloom>(true); b.intensity.Override(0.95f);
            });
            LocalVolume(lighting, "WhisperingWoods", new Vector3(WWLayout.Woods.x, 10, WWLayout.Woods.y), new Vector3(48, 40, 60), 14f, woodsProf);
            LocalVolume(lighting, "FallenPath", new Vector3(WWLayout.Ruins.x, 6, WWLayout.Ruins.y), new Vector3(16, 20, 16), 8f, ruinsProf);
            LocalVolume(lighting, "HiddenCave", new Vector3(WWLayout.Cave.x, Y(WWLayout.Cave.x, WWLayout.Cave.y) + 2, WWLayout.Cave.y), new Vector3(9, 8, 9), 4f, caveProf);
            LocalVolume(lighting, "LanternTree", new Vector3(WWLayout.LanternTree.x, 6, WWLayout.LanternTree.y - 4), new Vector3(18, 30, 18), 8f, magicProf);

            // ---- reflection probe for water and glossy bits
            var probes = Find("Lighting/Probes");
            var probeGo = new GameObject("Reflection_Village"); probeGo.transform.SetParent(probes, false); probeGo.transform.position = new Vector3(0, 6, 6);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.OnAwake; probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            probe.size = new Vector3(160, 50, 160); probe.resolution = 128; probe.hdr = true; probe.importance = 1;

            // ---- doors to the other areas + arrival points
            var gameplayT = GameObject.Find("Gameplay").transform;
            var spawns = gameplayT.Find("Spawns"); if (spawns == null) { spawns = new GameObject("Spawns").transform; spawns.SetParent(gameplayT, false); }
            ClearChildren(spawns);
            void SpawnAt(string id, Vector2 p, Vector2 lookAt)
            {
                var g = new GameObject("Spawn_" + id); g.transform.SetParent(spawns, false);
                g.transform.SetPositionAndRotation(new Vector3(p.x, Y(p.x, p.y) + 0.05f, p.y), Quaternion.Euler(0, Mathf.Atan2(lookAt.x - p.x, lookAt.y - p.y) * Mathf.Rad2Deg, 0));
                g.AddComponent<Wickwood.WWSpawnPoint>().id = id;
            }
            SpawnAt("Start", WWLayout.Spawn, WWLayout.Gate);
            Vector2 ghDir = (new Vector2(-18, 15) - WWLayout.Greenhouse).normalized;
            SpawnAt("Greenhouse", WWLayout.Greenhouse + ghDir * 5.6f, WWLayout.Greenhouse + ghDir * 10f);
            Vector2 mDir = (new Vector2(-11, 29) - WWLayout.Mender).normalized;
            SpawnAt("Mender", WWLayout.Mender + mDir * 4.6f, WWLayout.Mender + mDir * 10f);
            SpawnAt("GardenGate", WWLayout.GardenArch + new Vector2(-3.2f, 0.4f), new Vector2(30, -3));
            SpawnAt("Woods", WWLayout.WoodsArch + new Vector2(3.4f, 0), WWLayout.WoodsGlade);
            void Arch(Vector2 p, Vector2 faceTo, string sign, string scene)
            {
                var a = Place("Props/Travel_Arch", Find("Environment/Props"), p.x, p.y, Face(p, faceTo), 1f, -0.05f, "Travel_" + scene);
                if (a == null) return;
                a.transform.Find("SignText").GetComponent<TMPro.TextMeshPro>().text = sign;
                var it = a.GetComponent<Wickwood.WWInteractable>(); it.targetScene = scene; it.targetSpawn = "FromVillage"; it.prompt = "Go to " + sign;
            }
            Arch(WWLayout.GardenArch, new Vector2(30, -3), "The Sunny Gardens", "Garden_Area");
            Arch(WWLayout.WoodsArch, WWLayout.WoodsGlade, "Deep Woods", "Forest_Area");
            Zone(zones, "The Sunny Gardens", WWLayout.GardenArch, 4f, "Through the arch: flowers, pumpkins and picnics!", 2);
            Zone(zones, "Deep Woods", WWLayout.WoodsArch, 4f, "Through the arch: the deepest, glowiest part of the woods", 2);

            // ---- felt friends near the Mender's home (environmental storytelling) + handcrafted ground details
            var friendsPos = WWLayout.Mender + new Vector2(6.2f, -3.6f);
            WWFeltDetails.FriendsGroup(Find("Environment/Props"), new Vector3(friendsPos.x, Y(friendsPos.x, friendsPos.y), friendsPos.y), Face(friendsPos, new Vector2(-2, 22)), true);
            var details = Group("Environment/Decorations", "Felt_Details");
            int leaves = 0, cones = 0, stones = 0;
            for (int i = 0; i < 9000 && (leaves < 320 || cones < 70 || stones < 60); i++)
            {
                float x = -70 + R() * 140, z = -60 + R() * 120;
                if (WWLayout.RiverDistance(x, z, out _) < 1.5f || WWLayout.EllipsePond(x, z) < 1.15f) continue;
                bool nearTree = false; foreach (var q in placedPts) if ((q - new Vector2(x, z)).sqrMagnitude < 16f) { nearTree = true; break; }
                float pd = WWLayout.PathDistance(x, z);
                if (leaves < 320 && (nearTree || (pd > 1.4f && pd < 3f)) && R() < 0.7f) { Place("Felt/Leaves_Fallen_" + "ABCD"[rng.Next(4)], details, x, z, R() * 360, 1f + R() * 0.8f); leaves++; }
                else if (cones < 70 && nearTree && R() < 0.35f) { Place("Felt/Pinecone", details, x, z, R() * 360, 0.9f + R() * 0.6f); cones++; }
                else if (stones < 60 && pd > 2f && pd < 4.5f && Clear(x, z, 2f)) { Place("Felt/Mossy_Stone_" + (R() < 0.5f ? "A" : "B"), details, x, z, R() * 360, 0.8f + R() * 1.2f); stones++; }
            }

            // ---- put small things neatly on the ground (flowers, bushes, pots...) - must run before statics
            int snapped = WWGroundSnap.SnapScene();
            Debug.Log("[Wickwood] Snapped " + snapped + " small objects to the ground.");

            // ---- statics (vegetation with wind is excluded from batching automatically)
            WWAssets.SetStaticRecursive(env.gameObject, true);
            EditorSceneManager.MarkSceneDirty(env.gameObject.scene);
            Debug.Log("[Wickwood] Village assembled: " + placedPts.Count + " trees.");
        }
    }

    public static class WWMenu
    {
        [MenuItem("Wickwood/1. Build Materials and Textures")] public static void Materials() { WWVillage.CreateMaterials(); }
        [MenuItem("Wickwood/2. Build Effects (VFX)")] public static void Vfx() { WWVfx.BuildAll(); }
        [MenuItem("Wickwood/3. Build Vegetation and Prop Prefabs")] public static void Props() { WWProps.BuildAll(); }
        [MenuItem("Wickwood/4. Build Storybook Prefabs")] public static void Story() { WWStorybook.BuildAll(); }
        [MenuItem("Wickwood/5. Build Landmark Prefabs")] public static void Landmarks() { WWLandmarks.BuildAll(); }
        [MenuItem("Wickwood/6. Assemble Village (rebuilds terrain and placement)")] public static void Village() { WWVillage.Assemble(); EditorSceneManager.SaveOpenScenes(); }
        [MenuItem("Wickwood/7. Build Player, Camera and HUD")]
        public static void Player()
        {
            var t = Object.FindFirstObjectByType<Terrain>();
            var s = WWLayout.Spawn;
            float y = t != null ? t.SampleHeight(new Vector3(s.x, 0, s.y)) + t.transform.position.y + 0.1f : 2.2f;
            WWGameplay.Build(new Vector3(s.x, y, s.y), 0f);
            WWLook.Apply("Village_Main");
            WWOptimize.Apply();
            EditorSceneManager.SaveOpenScenes();
            // reopen so the renderer drops references to the probes/lights the rebuild deleted (otherwise frames render white)
            EditorSceneManager.OpenScene(EditorSceneManager.GetActiveScene().path);
        }

        [MenuItem("Wickwood/Rebuild Everything")]
        public static void All()
        {
            try
            {
                EditorUtility.DisplayProgressBar("Wickwood", "Materials", 0.05f); WWVillage.CreateMaterials();
                EditorUtility.DisplayProgressBar("Wickwood", "Effects", 0.15f); WWVfx.BuildAll();
                EditorUtility.DisplayProgressBar("Wickwood", "Vegetation & props", 0.25f); WWProps.BuildAll();
                EditorUtility.DisplayProgressBar("Wickwood", "Felt details", 0.4f); WWFeltDetails.BuildAll();
                EditorUtility.DisplayProgressBar("Wickwood", "Storybook prefabs", 0.45f); WWStorybook.BuildAll();
                EditorUtility.DisplayProgressBar("Wickwood", "Landmarks", 0.6f); WWLandmarks.BuildAll();
                EditorUtility.DisplayProgressBar("Wickwood", "Village", 0.75f); WWVillage.Assemble();
                EditorUtility.DisplayProgressBar("Wickwood", "Player & HUD", 0.95f); Player();
            }
            finally { EditorUtility.ClearProgressBar(); }
        }
    }
}
