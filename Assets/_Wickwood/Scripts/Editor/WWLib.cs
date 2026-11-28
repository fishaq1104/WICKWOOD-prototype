// Wickwood editor toolkit - shared library: paths, colour palette, materials, model combining, asset saving.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wickwood.EditorTools
{
    public static class WWPaths
    {
        public const string Root = "Assets/_Wickwood";
        public const string Mats = Root + "/Art/Materials";
        public const string Tex = Root + "/Art/Textures";
        public const string Models = Root + "/Art/Models";
        public const string Terrain = Root + "/Art/Terrain";
        public const string Prefabs = Root + "/Prefabs";

        public static void Ensure(string path)
        {
            path = path.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            Ensure(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }

    /// <summary>
    /// A small gradient palette texture. Each colour is a vertical column that goes from a
    /// shaded tone (bottom) to a sunlit tone (top) so models get soft colour depth for free.
    /// </summary>
    public static class WWPalette
    {
        static readonly (string name, Color c)[] Entries =
        {
            ("leaf_green", new Color(0.47f, 0.58f, 0.33f)),
            ("leaf_green2", new Color(0.63f, 0.68f, 0.37f)),
            ("leaf_olive", new Color(0.56f, 0.57f, 0.31f)),
            ("leaf_deep", new Color(0.34f, 0.46f, 0.31f)),
            ("pine", new Color(0.31f, 0.43f, 0.34f)),
            ("blossom_pink", new Color(0.87f, 0.63f, 0.62f)),
            ("blossom_rose", new Color(0.79f, 0.53f, 0.54f)),
            ("blossom_light", new Color(0.95f, 0.79f, 0.74f)),
            ("trunk", new Color(0.52f, 0.36f, 0.25f)),
            ("trunk_dark", new Color(0.40f, 0.28f, 0.20f)),
            ("wood", new Color(0.68f, 0.49f, 0.32f)),
            ("wood_light", new Color(0.80f, 0.64f, 0.46f)),
            ("wood_dark", new Color(0.47f, 0.32f, 0.22f)),
            ("stone", new Color(0.76f, 0.72f, 0.65f)),
            ("stone_dark", new Color(0.58f, 0.55f, 0.50f)),
            ("stone_warm", new Color(0.79f, 0.70f, 0.58f)),
            ("terracotta", new Color(0.78f, 0.49f, 0.35f)),
            ("terracotta_dk", new Color(0.64f, 0.39f, 0.28f)),
            ("soil", new Color(0.45f, 0.32f, 0.23f)),
            ("mud", new Color(0.42f, 0.30f, 0.21f)),
            ("stem", new Color(0.40f, 0.52f, 0.30f)),
            ("stem_light", new Color(0.55f, 0.64f, 0.36f)),
            ("sun_petal", new Color(0.96f, 0.76f, 0.32f)),
            ("sun_petal2", new Color(0.92f, 0.64f, 0.26f)),
            ("sun_center", new Color(0.45f, 0.30f, 0.19f)),
            ("sun_seed", new Color(0.34f, 0.22f, 0.15f)),
            ("cheek", new Color(0.92f, 0.58f, 0.55f)),
            ("ink",          new Color(0.10f, 0.07f, 0.06f)),
            ("white", new Color(0.97f, 0.94f, 0.87f)),
            ("cream", new Color(0.96f, 0.90f, 0.77f)),
            ("roof_red", new Color(0.74f, 0.45f, 0.38f)),
            ("roof_green", new Color(0.53f, 0.62f, 0.50f)),
            ("roof_plum", new Color(0.68f, 0.54f, 0.60f)),
            ("flower_red", new Color(0.87f, 0.45f, 0.40f)),
            ("flower_pink", new Color(0.93f, 0.65f, 0.69f)),
            ("flower_yellow", new Color(0.97f, 0.84f, 0.46f)),
            ("flower_purple", new Color(0.70f, 0.59f, 0.79f)),
            ("flower_orange", new Color(0.95f, 0.65f, 0.40f)),
            ("flower_blue", new Color(0.60f, 0.70f, 0.85f)),
            ("mush_red", new Color(0.82f, 0.35f, 0.30f)),
            ("mush_brown", new Color(0.66f, 0.48f, 0.34f)),
            ("hive", new Color(0.88f, 0.69f, 0.38f)),
            ("hive_dark", new Color(0.74f, 0.54f, 0.29f)),
            ("water_deep",   new Color(0.25f, 0.45f, 0.52f)),
            ("lily", new Color(0.50f, 0.64f, 0.36f)),
            ("metal",        new Color(0.42f, 0.42f, 0.44f)),
            ("rope", new Color(0.82f, 0.72f, 0.52f)),
            ("glow_frame",   new Color(0.95f, 0.90f, 0.78f)),
            ("grass_blade", new Color(0.52f, 0.64f, 0.34f)),
            ("grass_blade2", new Color(0.63f, 0.70f, 0.38f)),
            ("grass_dry", new Color(0.76f, 0.72f, 0.47f)),
            ("bee_yellow",   new Color(0.98f, 0.78f, 0.20f)),
            ("hay", new Color(0.88f, 0.78f, 0.50f)),
            ("sign_board", new Color(0.97f, 0.93f, 0.84f)),
            ("flag", new Color(0.94f, 0.66f, 0.36f)),
            ("tool_red", new Color(0.77f, 0.42f, 0.36f)),
            ("leaf_lavender", new Color(0.71f, 0.63f, 0.78f)),
            ("leaf_peach", new Color(0.95f, 0.76f, 0.60f)),
            ("leaf_teal", new Color(0.44f, 0.60f, 0.56f)),
            ("leaf_gold", new Color(0.89f, 0.76f, 0.42f)),
            ("leaf_mint", new Color(0.63f, 0.76f, 0.61f)),
            ("leaf_night", new Color(0.40f, 0.46f, 0.57f)),
            ("leaf_plum", new Color(0.60f, 0.48f, 0.61f)),
            ("bark_grey", new Color(0.50f, 0.44f, 0.43f)),
            ("bark_purple", new Color(0.44f, 0.34f, 0.38f)),
            ("moss", new Color(0.46f, 0.58f, 0.32f)),
            ("ruin_stone", new Color(0.74f, 0.72f, 0.68f)),
            ("ruin_dark", new Color(0.54f, 0.53f, 0.54f)),
            ("mush_teal",    new Color(0.30f, 0.70f, 0.72f)),
            ("mush_purple",  new Color(0.62f, 0.42f, 0.80f)),
            ("mush_stem",    new Color(0.94f, 0.90f, 0.80f)),
            ("fur_grey",     new Color(0.66f, 0.66f, 0.70f)),
            ("fur_light",    new Color(0.93f, 0.91f, 0.88f)),
            ("cloak_plum", new Color(0.64f, 0.47f, 0.58f)),
            ("nose_pink", new Color(0.93f, 0.62f, 0.64f)),
            ("chest_gold", new Color(0.93f, 0.77f, 0.40f)),
            ("cave_dark",    new Color(0.08f, 0.07f, 0.10f)),
            ("bridge_wood", new Color(0.70f, 0.52f, 0.36f)),
            ("bear_tan",     new Color(0.80f, 0.62f, 0.44f)),
            ("bear_brown",   new Color(0.56f, 0.38f, 0.26f)),
            ("bear_belly",   new Color(0.93f, 0.84f, 0.70f)),
            ("fox_orange",   new Color(0.90f, 0.52f, 0.28f)),
            ("leaf_autumn",  new Color(0.86f, 0.55f, 0.32f)),
            ("leaf_brown",   new Color(0.62f, 0.42f, 0.28f)),
            ("pinecone",     new Color(0.50f, 0.34f, 0.24f)),
            ("scarf_teal", new Color(0.42f, 0.62f, 0.62f)),
            // ---- character sheet colours (appended: existing indices never move)
            ("mender_skin", new Color(1.0f, 0.87f, 0.75f)),
            ("hair_brown",  new Color(0.47f, 0.29f, 0.18f)),
            ("cloak_leaf",  new Color(0.53f, 0.58f, 0.31f)),
            ("cloak_leaf2", new Color(0.64f, 0.67f, 0.38f)),
            ("tunic_cream", new Color(0.93f, 0.86f, 0.70f)),
            ("satchel",     new Color(0.63f, 0.40f, 0.24f)),
            ("boot",        new Color(0.42f, 0.27f, 0.18f)),
            ("metal_beige", new Color(0.90f, 0.79f, 0.64f)),
            ("hog_fur",     new Color(0.83f, 0.66f, 0.45f)),
            ("hog_spine",   new Color(0.48f, 0.30f, 0.19f)),
            ("hog_belly",   new Color(0.95f, 0.82f, 0.60f)),
            ("sage",        new Color(0.62f, 0.68f, 0.42f)),
            ("fen_leaf",    new Color(0.50f, 0.68f, 0.42f)),
            ("fen_moss",    new Color(0.62f, 0.76f, 0.48f)),
            ("sprite_face", new Color(0.99f, 0.95f, 0.80f)),
            ("pip_moss",    new Color(0.55f, 0.60f, 0.26f)),
            ("pip_moss2",   new Color(0.68f, 0.70f, 0.38f)),
            ("bag_teal",    new Color(0.24f, 0.42f, 0.44f)),
            ("rook_body",   new Color(0.36f, 0.60f, 0.58f)),
            ("rook_leaf",   new Color(0.50f, 0.62f, 0.32f)),
            ("petal_red",   new Color(0.90f, 0.47f, 0.46f)),
            ("bee_gold",    new Color(0.95f, 0.70f, 0.20f)),
            ("bee_brown",   new Color(0.42f, 0.27f, 0.17f)),
            ("hat_plum",    new Color(0.70f, 0.42f, 0.58f)),
            ("hat_blue",    new Color(0.52f, 0.62f, 0.75f)),
            ("wing",        new Color(0.94f, 0.92f, 0.90f)),
            ("sun_face",    new Color(1.00f, 0.84f, 0.40f)),
            ("canopy_pink", new Color(0.95f, 0.60f, 0.76f)),
            ("canopy_purple", new Color(0.72f, 0.57f, 0.90f)),
            ("canopy_teal", new Color(0.24f, 0.43f, 0.40f)),
            ("canopy_lime", new Color(0.66f, 0.82f, 0.48f)),
        };

        public const int Columns = 128;
        const int ColWidth = 4;
        const int Height = 32;
        static Dictionary<string, int> _map;

        public static int Index(string name)
        {
            if (_map == null)
            {
                _map = new Dictionary<string, int>();
                for (int i = 0; i < Entries.Length; i++) _map[Entries[i].name] = i;
            }
            if (!_map.TryGetValue(name, out int idx))
            {
                Debug.LogWarning("[Wickwood] Unknown palette colour '" + name + "', using leaf_green");
                return 0;
            }
            return idx;
        }

        public static Vector2 UV(int index, float t)
        {
            // t: 0 = shaded bottom, 1 = sunlit top. Neutral (~1.0 brightness) at t = 0.75
            return new Vector2((index + 0.5f) / Columns, Mathf.Lerp(0.06f, 0.94f, Mathf.Clamp01(t)));
        }

        static float Brightness(float v) { return Mathf.Lerp(0.80f, 1.06f, v); } // gentle: wool is soft, the shader adds the rest

        public static Texture2D BuildTexture()
        {
            string path = WWPaths.Tex + "/T_Palette.png";
            WWPaths.Ensure(WWPaths.Tex);
            var tex = new Texture2D(Columns * ColWidth, Height, TextureFormat.RGBA32, false);
            for (int x = 0; x < Columns * ColWidth; x++)
            {
                int ci = x / ColWidth;
                Color baseC = ci < Entries.Length ? Entries[ci].c : Color.magenta;
                for (int y = 0; y < Height; y++)
                {
                    float v = (y + 0.5f) / Height;
                    Color c = baseC * Brightness(v);
                    // warm the lit side slightly, cool the shade side
                    c = Color.Lerp(c, new Color(c.r * 1.03f, c.g, c.b * 0.96f), v);
                    c.a = 1;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.mipmapEnabled = false;
            imp.filterMode = FilterMode.Bilinear;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.sRGBTexture = true;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }

    public static class WWMat
    {
        static Shader Lit => Shader.Find("Universal Render Pipeline/Lit");

        public static Material Get(string name) =>
            AssetDatabase.LoadAssetAtPath<Material>(WWPaths.Mats + "/" + name + ".mat");

        public static Material Make(string name, Color color, float smooth = 0.15f, Texture tex = null,
            Vector2? tiling = null, Color? emission = null, bool transparent = false, float metallic = 0f)
        {
            WWPaths.Ensure(WWPaths.Mats);
            string path = WWPaths.Mats + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool isNew = m == null;
            if (isNew) m = new Material(Lit);
            m.shader = Lit;
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metallic);
            if (tex != null)
            {
                m.SetTexture("_BaseMap", tex);
                m.SetTextureScale("_BaseMap", tiling ?? Vector2.one);
            }
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.black);
            }
            if (transparent)
            {
                m.SetFloat("_Surface", 1);
                m.SetFloat("_Blend", 0);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                m.SetFloat("_Surface", 0);
                m.SetFloat("_SrcBlend", (float)BlendMode.One);
                m.SetFloat("_DstBlend", (float)BlendMode.Zero);
                m.SetFloat("_ZWrite", 1);
                m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Opaque");
                m.renderQueue = -1;
            }
            m.enableInstancing = true;
            if (isNew) AssetDatabase.CreateAsset(m, path);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material Palette => Get("M_Palette");

        static Shader Stylized => Shader.Find("Wickwood/StylizedLit");

        /// Material using the Wickwood stylized shader (soft wrap light, rim glow, optional wind).
        public static Material MakeS(string name, Color color, Texture tex = null, Vector2? tiling = null, float wind = 0f,
            Color? emission = null, float smooth = 0.12f, float rim = 0.18f, float windMaxHeight = 10f)
        {
            WWPaths.Ensure(Mats);
            string path = Mats + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool isNew = m == null;
            if (isNew) m = new Material(Stylized);
            m.shader = Stylized;
            m.SetColor("_BaseColor", color);
            m.SetTexture("_BaseMap", tex);
            m.SetTextureScale("_BaseMap", tiling ?? Vector2.one);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_RimStrength", rim);
            m.SetFloat("_WindStrength", wind);
            m.SetFloat("_WindMaxHeight", windMaxHeight);
            m.SetColor("_EmissionColor", emission ?? Color.black);
            var felt = AssetDatabase.LoadAssetAtPath<Texture2D>(WWPaths.Tex + "/T_FeltFibers.png");
            if (felt != null) m.SetTexture("_FeltMap", felt); // shared wool-fibre detail used by the felt shader
            m.enableInstancing = true;
            m.renderQueue = -1;
            if (isNew) AssetDatabase.CreateAsset(m, path);
            EditorUtility.SetDirty(m);
            return m;
        }

        const string Mats = WWPaths.Mats;

        /// Felt look per material. fuzz = shell length in metres (0 = no fuzzy shell).
        public static Material Felt(Material m, float strength, float fuzz = 0f, float cutoff = 0.65f, float scale = 22f, float mottling = 0.08f, float sheen = 0.35f)
        {
            if (m == null) return null;
            m.SetFloat("_FeltStrength", strength); m.SetFloat("_FuzzLength", fuzz); m.SetFloat("_FuzzCutoff", cutoff);
            m.SetFloat("_FeltScale", scale); m.SetFloat("_ColorVariation", mottling); m.SetFloat("_RimStrength", sheen);
            m.SetFloat("_Wrap", 0.45f);
            if (m.GetFloat("_Smoothness") > 0.1f) m.SetFloat("_Smoothness", 0.05f);
            m.SetShaderPassEnabled("SRPDefaultUnlit", fuzz > 0f);
            EditorUtility.SetDirty(m);
            return m;
        }
    }

    /// <summary>Collects mesh parts and combines them into one mesh (one sub-mesh per material).</summary>
    public class WWModel
    {
        struct Part { public Mesh mesh; public Matrix4x4 m; public Material mat; public int pal; public bool grad; }
        readonly List<Part> parts = new List<Part>();

        /// Palette material used by Add(); set to a wind material while building vegetation.
        public static Material DefaultPalette;
        public Material palette = DefaultPalette != null ? DefaultPalette : WWMat.Palette;

        public WWModel Add(Mesh mesh, Vector3 pos, Vector3 euler, Vector3 scale, string color, bool gradient = true)
        {
            parts.Add(new Part { mesh = mesh, m = Matrix4x4.TRS(pos, Quaternion.Euler(euler), scale), mat = palette, pal = WWPalette.Index(color), grad = gradient });
            return this;
        }
        public WWModel Add(Mesh mesh, Matrix4x4 m, string color, bool gradient = true)
        {
            parts.Add(new Part { mesh = mesh, m = m, mat = palette, pal = WWPalette.Index(color), grad = gradient });
            return this;
        }
        public WWModel AddMat(Mesh mesh, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
        {
            parts.Add(new Part { mesh = mesh, m = Matrix4x4.TRS(pos, Quaternion.Euler(euler), scale), mat = mat, pal = -1 });
            return this;
        }
        public WWModel AddMat(Mesh mesh, Matrix4x4 m, Material mat)
        {
            parts.Add(new Part { mesh = mesh, m = m, mat = mat, pal = -1 });
            return this;
        }
        public int Count => parts.Count;

        public Mesh Combine(string name, out Material[] mats)
        {
            var matOrder = new List<Material>();
            foreach (var p in parts) if (!matOrder.Contains(p.mat)) matOrder.Add(p.mat);
            var verts = new List<Vector3>(); var norms = new List<Vector3>(); var uvs = new List<Vector2>();
            var subTris = new List<List<int>>();
            foreach (var _ in matOrder) subTris.Add(new List<int>());
            foreach (var p in parts)
            {
                var sv = p.mesh.vertices; var sn = p.mesh.normals; var su = p.mesh.uv; var st = p.mesh.triangles;
                if (sn == null || sn.Length != sv.Length) { p.mesh.RecalculateNormals(); sn = p.mesh.normals; }
                var nm = p.m.inverse.transpose;
                float minY = float.MaxValue, maxY = float.MinValue;
                if (p.pal >= 0 && p.grad) foreach (var v in sv) { minY = Mathf.Min(minY, v.y); maxY = Mathf.Max(maxY, v.y); }
                int baseIdx = verts.Count;
                for (int i = 0; i < sv.Length; i++)
                {
                    verts.Add(p.m.MultiplyPoint3x4(sv[i]));
                    norms.Add(nm.MultiplyVector(sn[i]).normalized);
                    if (p.pal >= 0)
                    {
                        float t = p.grad ? Mathf.InverseLerp(minY, maxY, sv[i].y) : 0.75f;
                        uvs.Add(WWPalette.UV(p.pal, p.grad ? Mathf.Lerp(0.15f, 1f, t) : t));
                    }
                    else uvs.Add(su != null && su.Length == sv.Length ? su[i] : Vector2.zero);
                }
                var list = subTris[matOrder.IndexOf(p.mat)];
                bool flip = p.m.determinant < 0;
                for (int i = 0; i < st.Length; i += 3)
                {
                    if (flip) { list.Add(baseIdx + st[i]); list.Add(baseIdx + st[i + 2]); list.Add(baseIdx + st[i + 1]); }
                    else { list.Add(baseIdx + st[i]); list.Add(baseIdx + st[i + 1]); list.Add(baseIdx + st[i + 2]); }
                }
            }
            var mesh = new Mesh { name = name };
            if (verts.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.SetUVs(0, uvs);
            mesh.subMeshCount = matOrder.Count;
            for (int i = 0; i < matOrder.Count; i++) mesh.SetTriangles(subTris[i], i);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            mats = matOrder.ToArray();
            return mesh;
        }

        /// <summary>Combines, saves mesh asset and returns a new scene GameObject using it.</summary>
        public GameObject Build(string name, string meshFolder, ColliderKind collider = ColliderKind.None)
        {
            var mesh = Combine(name, out var mats);
            mesh = WWAssets.SaveMesh(mesh, meshFolder + "/" + name + ".asset");
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            switch (collider)
            {
                case ColliderKind.Box: go.AddComponent<BoxCollider>(); break;
                case ColliderKind.Mesh: go.AddComponent<MeshCollider>().sharedMesh = mesh; break;
                case ColliderKind.Capsule:
                    var b = mesh.bounds; var cc = go.AddComponent<CapsuleCollider>();
                    cc.center = new Vector3(b.center.x, b.center.y, b.center.z);
                    cc.height = b.size.y; cc.radius = Mathf.Min(b.extents.x, b.extents.z) * 0.35f; break;
            }
            return go;
        }
    }

    public enum ColliderKind { None, Box, Mesh, Capsule }

    public static class WWAssets
    {
        public static Mesh SaveMesh(Mesh m, string path)
        {
            WWPaths.Ensure(Path.GetDirectoryName(path));
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                existing.Clear();
                EditorUtility.CopySerialized(m, existing);
                existing.name = Path.GetFileNameWithoutExtension(path);
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(m);
                return existing;
            }
            m.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        public static GameObject SavePrefab(GameObject go, string path, bool destroySource = true)
        {
            WWPaths.Ensure(Path.GetDirectoryName(path));
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            if (destroySource) Object.DestroyImmediate(go);
            return prefab;
        }

        public static GameObject LoadPrefab(string relPath) =>
            AssetDatabase.LoadAssetAtPath<GameObject>(WWPaths.Prefabs + "/" + relPath + ".prefab");

        /// Marks scenery static. Moving things (sway, particles, creatures) and wind-animated
        /// vegetation (batching would break the wind) are handled separately.
        public static void SetStaticRecursive(GameObject go, bool isStatic, bool batching = true)
        {
            var flags = isStatic ? (StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic) : 0;
            if (isStatic && batching) flags |= StaticEditorFlags.BatchingStatic;
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                if (t.GetComponent<Light>() != null || t.GetComponent<ParticleSystem>() != null) continue;
                if (t.GetComponentInParent<Wickwood.WWSway>(true) != null || t.GetComponentInParent<Wickwood.WWOrbiter>(true) != null ||
                    t.GetComponentInParent<Wickwood.WWButterfly>(true) != null || t.GetComponentInParent<Wickwood.WWPulse>(true) != null ||
                    t.GetComponentInParent<Wickwood.WWInteractable>(true) != null) { GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0); continue; }
                var f = flags;
                var r = t.GetComponent<Renderer>();
                if (r != null && r.sharedMaterials != null)
                    foreach (var m in r.sharedMaterials)
                        if (m != null && m.HasProperty("_WindStrength") && m.GetFloat("_WindStrength") > 0f) { f &= ~StaticEditorFlags.BatchingStatic; f &= ~StaticEditorFlags.OccluderStatic; break; }
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, f);
            }
        }
    }
}
