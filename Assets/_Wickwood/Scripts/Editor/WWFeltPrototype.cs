// Wickwood - needle-felt visual PROTOTYPE.
// Copies MainMenu into Felt_Prototype.unity (not in the build) and transforms only four objects:
// one tree, the ground, one flower and one prop (Threadwell). Each gets its own FeltPro materials.
// Nothing in the real game scenes is changed. Menu: Wickwood > Felt Prototype > Build Prototype Scene.
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wickwood.EditorTools
{
    public static class WWFeltPrototype
    {
        public const string ScenePath = "Assets/_Wickwood/Scenes/Felt_Prototype.unity";
        static string MatDir => WWPaths.Mats + "/FeltPro";
        static string MeshDir => WWPaths.Models + "/FeltPro";
        public static readonly Vector3 CamPos = new Vector3(-4.8f, 6.8f, -13.2f), CamLook = new Vector3(0, 3.4f, 0);
        static Texture2D felt, strands;

        // ------------------------------------------------------------------ textures
        public static Texture2D StrandTexture()
        {
            const int S = 128;
            var h = new float[S * S];
            var r = new System.Random(77);
            float R() => (float)r.NextDouble();
            for (int k = 0; k < 3000; k++)
            {
                float x = R() * S, y = R() * S, rad = 0.9f + R() * 1.4f, ht = 0.3f + R() * 0.7f;
                for (int oy = -3; oy <= 3; oy++)
                    for (int ox = -3; ox <= 3; ox++)
                    {
                        int ix = Mathf.FloorToInt(x) + ox, iy = Mathf.FloorToInt(y) + oy;
                        float d = new Vector2(ix + 0.5f - x, iy + 0.5f - y).magnitude;
                        float f = Mathf.Clamp01(1f - d / rad); if (f <= 0) continue;
                        int px = ((ix % S) + S) % S, py = ((iy % S) + S) % S;
                        h[py * S + px] = Mathf.Max(h[py * S + px], ht * Mathf.Sqrt(f));
                    }
            }
            var px2 = new Color[S * S];
            for (int i = 0; i < px2.Length; i++) px2[i] = new Color(h[i], h[i], h[i], 1);
            WWPaths.Ensure(WWPaths.Tex);
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true, true);
            tex.SetPixels(px2); tex.Apply();
            string path = WWPaths.Tex + "/T_FeltStrands.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.sRGBTexture = false; imp.mipmapEnabled = true; imp.wrapMode = TextureWrapMode.Repeat; imp.filterMode = FilterMode.Bilinear;
            imp.textureCompression = TextureImporterCompression.Uncompressed; imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ------------------------------------------------------------------ materials
        public class Look
        {
            public float fibreScale = 1f, bump = 1f, contrast = 0.35f, jitter = 0.3f, sheen = 0.6f, baseAO = 0.15f;
            public float shellLen = 0f, strandScale = 12f, density = 0.6f; public int shells = 0;
            public Color warm = new Color(1f, 0.88f, 0.55f), cool = new Color(0.8f, 0.9f, 0.84f), tint = Color.white;
            public Texture baseTex; public Vector2? tiling;
        }

        static Material FP(string name, Material src, Look k)
        {
            WWPaths.Ensure(MatDir);
            string path = MatDir + "/" + name + ".mat";
            var sh = Shader.Find("Wickwood/FeltPro");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool isNew = m == null;
            if (isNew) m = new Material(sh);
            m.shader = sh;
            var tex = k.baseTex != null ? k.baseTex : (src != null && src.HasProperty("_BaseMap") ? src.GetTexture("_BaseMap") : null);
            m.SetTexture("_BaseMap", tex);
            m.SetTextureScale("_BaseMap", k.tiling ?? (src != null && src.HasProperty("_BaseMap") ? src.GetTextureScale("_BaseMap") : Vector2.one));
            Color bc = src != null && src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : Color.white;
            m.SetColor("_BaseColor", bc * k.tint);
            if (src != null && src.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", src.GetColor("_EmissionColor"));
            foreach (var p in new[] { "_WindStrength", "_WindSpeed", "_WindMaxHeight" })
                if (src != null && src.HasProperty(p)) m.SetFloat(p, src.GetFloat(p));
            m.SetTexture("_FeltMap", felt); m.SetTexture("_StrandMap", strands);
            m.SetFloat("_FibreScale", k.fibreScale); m.SetFloat("_FibreBump", k.bump); m.SetFloat("_FibreContrast", k.contrast);
            m.SetFloat("_HueJitter", k.jitter); m.SetFloat("_SheenStrength", k.sheen); m.SetFloat("_BaseAO", k.baseAO);
            m.SetColor("_WarmTint", k.warm); m.SetColor("_CoolTint", k.cool);
            m.SetFloat("_ShellIndex", 0); m.SetFloat("_ShellCount", Mathf.Max(1, k.shells)); m.SetFloat("_ShellLength", k.shells > 0 ? k.shellLen : 0f);
            m.SetFloat("_StrandScale", k.strandScale); m.SetFloat("_ShellDensity", k.density);
            m.enableInstancing = true; m.renderQueue = -1;
            if (isNew) AssetDatabase.CreateAsset(m, path);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material[] Shells(Material baseMat, int n)
        {
            var list = new Material[n];
            for (int i = 1; i <= n; i++)
            {
                string path = MatDir + "/" + baseMat.name + "_Shell" + i + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                bool isNew = m == null;
                if (isNew) m = new Material(baseMat.shader);
                m.CopyPropertiesFromMaterial(baseMat);
                m.SetFloat("_ShellIndex", i);
                m.renderQueue = 2450; // alpha-tested, after opaque
                if (isNew) AssetDatabase.CreateAsset(m, path);
                EditorUtility.SetDirty(m);
                list[i - 1] = m;
            }
            return list;
        }

        // ------------------------------------------------------------------ applying
        static Renderer AddShellRenderer(Transform parent, Mesh mesh, string meshName, Material[] shells, float shellLen)
        {
            mesh.bounds = new Bounds(mesh.bounds.center, mesh.bounds.size + Vector3.one * shellLen * 2.5f);
            mesh = WWAssets.SaveMesh(mesh, MeshDir + "/" + meshName + ".asset");
            var go = new GameObject("FeltFuzz"); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = shells;
            mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = true;
            return mr;
        }

        static Mesh SubMesh(Mesh src, int sub)
        {
            var m = new Mesh { indexFormat = src.indexFormat };
            m.vertices = src.vertices; m.normals = src.normals; m.uv = src.uv;
            m.SetTriangles(src.GetTriangles(sub), 0);
            m.RecalculateBounds();
            return m;
        }

        /// Replace each material on the renderer via 'map' (null = keep) and give fuzz shells to the ones that want them.
        static List<Renderer> Transform(Renderer r, System.Func<Material, Material> map, string tag)
        {
            var added = new List<Renderer>();
            var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) return added;
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                var nm = map(mats[i]); if (nm == null) continue;
                mats[i] = nm;
                int n = Mathf.RoundToInt(nm.GetFloat("_ShellCount")); float len = nm.GetFloat("_ShellLength");
                if (len > 0f && n > 0 && i < mf.sharedMesh.subMeshCount)
                    added.Add(AddShellRenderer(r.transform, SubMesh(mf.sharedMesh, i), tag + "_" + mf.sharedMesh.name + "_sub" + i, Shells(nm, n), len));
            }
            r.sharedMaterials = mats;
            return added;
        }

        static void Unstatic(GameObject g) { foreach (var t in g.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0); }

        static GameObject Root(GameObject g) { var r = PrefabUtility.GetNearestPrefabInstanceRoot(g); return r != null ? r : g; }

        static GameObject PickVisible(Camera cam, string prefix, System.Func<GameObject, float> score)
        {
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            var env = GameObject.Find("Environment");
            GameObject best = null; float bestS = float.MaxValue;
            var seen = new HashSet<GameObject>();
            foreach (var r in env.GetComponentsInChildren<Renderer>())
            {
                var root = Root(r.gameObject);
                if (!seen.Add(root) || !root.name.StartsWith(prefix)) continue;
                if (!GeometryUtility.TestPlanesAABB(planes, r.bounds)) continue;
                float s = score(root); if (s < bestS) { bestS = s; best = root; }
            }
            return best;
        }

        static Mesh Annulus(float r0, float r1, int seg, int rings, System.Func<Vector2, bool> skip)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int j = 0; j <= rings; j++)
                for (int i = 0; i <= seg; i++)
                {
                    float rr = Mathf.Lerp(r0, r1, Mathf.Pow(j / (float)rings, 1.6f)), a = i / (float)seg * Mathf.PI * 2f;
                    var p = new Vector3(Mathf.Cos(a) * rr, 0.004f, Mathf.Sin(a) * rr);
                    v.Add(p); n.Add(Vector3.up); uv.Add(new Vector2(p.x + 70f, p.z + 70f)); // same UVs as the menu ground's top face
                }
            int row = seg + 1;
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < seg; i++)
                {
                    int A = j * row + i, B = A + 1, C = A + row, D = C + 1;
                    var mid = (v[A] + v[D]) * 0.5f;
                    if (skip(new Vector2(mid.x, mid.z))) continue;
                    t.AddRange(new[] { A, C, D, A, D, B });
                }
            var m = new Mesh { indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }

        // ------------------------------------------------------------------ build
        [MenuItem("Wickwood/Felt Prototype/Build Prototype Scene")]
        public static void Menu() { Debug.Log("[Wickwood] " + Build()); }

        public static string Build()
        {
            var log = new StringBuilder();
            WWPaths.Ensure(MatDir); WWPaths.Ensure(MeshDir);
            felt = AssetDatabase.LoadAssetAtPath<Texture2D>(WWPaths.Tex + "/T_FeltFibers.png");
            strands = StrandTexture();
            if (felt == null) return "missing T_FeltFibers";

            if (File.Exists(ScenePath)) AssetDatabase.DeleteAsset(ScenePath);
            AssetDatabase.CopyAsset("Assets/_Wickwood/Scenes/MainMenu.unity", ScenePath);
            var scene = EditorSceneManager.OpenScene(ScenePath);

            // fixed menu framing for judging the look; UI hidden so the art is visible
            var cam = Camera.main;
            var orbit = cam.GetComponent<Wickwood.WWMenuCamera>(); if (orbit) orbit.enabled = false;
            cam.transform.position = CamPos; cam.transform.LookAt(CamLook);
            var canvas = GameObject.Find("Menu_Canvas"); if (canvas) canvas.SetActive(false);

            // ---- 1. TREE: fluffy wool crowns, felted trunk
            var tree = PickVisible(cam, "Tree_", g => { var v = cam.WorldToViewportPoint(g.transform.position + Vector3.up * 3f);
                    if (v.z < 0 || v.x < 0.12f || v.x > 0.88f) return float.MaxValue; return Mathf.Abs(v.x - 0.62f) * 30f + v.z * 0.4f; });
            if (tree != null)
            {
                var treeLook = new Look { fibreScale = 0.85f, bump = 1.3f, contrast = 0.42f, jitter = 0.4f, sheen = 0.75f, shells = 10, shellLen = 0.07f, strandScale = 14f, density = 0.78f, baseAO = 0.18f,
                                          warm = new Color(1f, 0.9f, 0.5f), cool = new Color(0.78f, 0.9f, 0.82f) };
                var treeFar = new Look { fibreScale = 0.85f, bump = 1.3f, contrast = 0.42f, jitter = 0.4f, sheen = 0.75f };
                var lod = tree.GetComponent<LODGroup>();
                Unstatic(tree);
                var lods = lod != null ? lod.GetLODs() : null;
                for (int li = 0; li < (lods != null ? lods.Length : 1); li++)
                {
                    var rs = lods != null ? lods[li].renderers : tree.GetComponentsInChildren<Renderer>();
                    var extra = new List<Renderer>();
                    foreach (var r in rs)
                    {
                        if (r == null) continue;
                        extra.AddRange(Transform(r, m => m != null && m.name.StartsWith("M_Palette") ? FP(li == 0 ? "M_FP_Tree" : "M_FP_Tree_Far", m, li == 0 ? treeLook : treeFar) : null, "Tree"));
                    }
                    if (lods != null && extra.Count > 0) { var list = new List<Renderer>(lods[li].renderers); list.AddRange(extra); lods[li].renderers = list.ToArray(); }
                }
                if (lod != null) lod.SetLODs(lods);
                log.Append("tree=" + tree.name + " at " + tree.transform.position.ToString("F1") + "; ");
            }

            // ---- 2. GROUND: patchwork moss felt + a fuzzy moss layer (kept off the paths)
            var ground = GameObject.Find("Menu_Ground");
            if (ground != null)
            {
                Unstatic(ground);
                var gr = ground.GetComponent<MeshRenderer>();
                var mossLook = new Look { fibreScale = 0.7f, bump = 1.5f, contrast = 0.45f, jitter = 0.55f, sheen = 0.5f, baseAO = 0.2f, shells = 8, shellLen = 0.035f, strandScale = 20f, density = 0.82f,
                                          warm = new Color(1f, 0.86f, 0.45f), cool = new Color(0.72f, 0.88f, 0.76f) };
                Material moss = null;
                Transform(gr, m => { if (m != null && m.name == "M_Felt_Ground") { moss = FP("M_FP_Moss", m, new Look { fibreScale = mossLook.fibreScale, bump = mossLook.bump, contrast = mossLook.contrast, jitter = mossLook.jitter, sheen = mossLook.sheen, warm = mossLook.warm, cool = mossLook.cool }); return moss; } return null; }, "Ground");
                // paths: felt them too (warm earthy wool, short nap)
                var pathLook = new Look { fibreScale = 1.1f, bump = 1.1f, contrast = 0.35f, jitter = 0.3f, sheen = 0.35f, warm = new Color(1f, 0.85f, 0.6f), cool = new Color(0.9f, 0.85f, 0.8f) };
                var mats = gr.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) if (mats[i] != null && mats[i].name == "M_Palette") mats[i] = FP("M_FP_Path", mats[i], pathLook);
                gr.sharedMaterials = mats;
                if (moss != null)
                {
                    var mossFuzz = FP("M_FP_MossFuzz", moss, mossLook);
                    mossFuzz.SetTexture("_BaseMap", moss.GetTexture("_BaseMap")); mossFuzz.SetTextureScale("_BaseMap", moss.GetTextureScale("_BaseMap"));
                    bool OnPath(Vector2 p)
                    {
                        if (p.magnitude < 6.8f) return true;
                        for (int s = 0; s < 3; s++)
                        {
                            var l = Quaternion.Euler(0, -s * 60f, 0) * new Vector3(p.x, 0, p.y + 12f);
                            if (Mathf.Abs(l.x) < 1.5f && Mathf.Abs(l.z) < 9.2f) return true;
                        }
                        return false;
                    }
                    var ann = Annulus(6.6f, 36f, 160, 46, OnPath);
                    AddShellRenderer(ground.transform, ann, "Ground_MossFuzz", Shells(mossFuzz, 8), 0.035f);
                }
                log.Append("ground=Menu_Ground; ");
            }

            // ---- 3. FLOWER: one handmade felt flower in front of the pot
            var flower = PickVisible(cam, "Flower_", g => g.name.Contains("Giant") ? 999f : Vector3.Distance(g.transform.position, new Vector3(-1.4f, 0, -2.2f)));
            if (flower != null)
            {
                Unstatic(flower);
                var flLook = new Look { fibreScale = 7f, bump = 1.1f, contrast = 0.38f, jitter = 0.3f, sheen = 0.7f, shells = 6, shellLen = 0.007f, strandScale = 150f, density = 0.7f, baseAO = 0.1f };
                foreach (var r in flower.GetComponentsInChildren<Renderer>()) Transform(r, m => m != null && m.name.StartsWith("M_Palette") ? FP("M_FP_Flower", m, flLook) : null, "Flower");
                log.Append("flower=" + flower.name + " at " + flower.transform.position.ToString("F1") + "; ");
            }

            // ---- 4. PROP: Threadwell - felt-ball stones, woolly roof, felted wood
            var well = GameObject.Find("Threadwell");
            if (well != null)
            {
                Unstatic(well);
                var stoneLook = new Look { fibreScale = 2.2f, bump = 1.2f, contrast = 0.4f, jitter = 0.3f, sheen = 0.6f, shells = 6, shellLen = 0.014f, strandScale = 60f, density = 0.6f };
                var roofLook = new Look { fibreScale = 1.2f, bump = 0.9f, contrast = 0.3f, jitter = 0.25f, sheen = 0.25f, shells = 8, shellLen = 0.025f, strandScale = 22f, density = 0.7f, warm = new Color(1f, 0.82f, 0.6f), cool = new Color(0.85f, 0.8f, 0.78f) };
                var woodLook = new Look { fibreScale = 2.6f, bump = 0.9f, contrast = 0.3f, jitter = 0.2f, sheen = 0.35f, shells = 4, shellLen = 0.006f, strandScale = 90f, density = 0.4f };
                foreach (var r in well.GetComponentsInChildren<Renderer>())
                    Transform(r, m =>
                    {
                        if (m == null) return null;
                        if (m.name == "M_Palette") return FP("M_FP_Prop", m, stoneLook);
                        if (m.name.StartsWith("M_Roof")) return FP("M_FP_Roof", m, roofLook);
                        if (m.name.StartsWith("M_Wood")) return FP("M_FP_Wood", m, woodLook);
                        return null; // water and glows stay as they are
                    }, "Well");
                log.Append("prop=Threadwell; ");
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return log.ToString();
        }
    }
}
