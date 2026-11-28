// Wickwood - puts the hand-made Wick lantern (ArtSource/Wick_Lantern.blend, exported to
// Art/Models/Characters/Wick_Lantern.fbx) into the Wick prefab, so every scene, the companion, the portraits and the
// journal all use it. The model gets the project's felt shader (Wickwood/StylizedLit) in the Blender colours.
// Menu: Wickwood > Characters > Use Wick Lantern Model   (safe to re-run; then Wickwood > UI > 2. Render Portraits)
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Wickwood.EditorTools
{
    public static class WWWickModel
    {
        const string Fbx = "Assets/_Wickwood/Art/Models/Characters/Wick_Lantern.fbx";
        const string Prefab = "Assets/_Wickwood/Prefabs/Characters/Wick.prefab";
        const string MatDir = "Assets/_Wickwood/Art/Models/Characters/Wick_Materials";
        const float Height = 0.72f; // same height as the old lantern, so Wick still floats at the Mender's shoulder

        // Blender colours (linear) -> felt materials. Emission makes the lantern glow.
        struct Part { public string mat; public Color baseLinear, emitLinear; public float emit; }
        static readonly Dictionary<string, Part> Parts = new Dictionary<string, Part>
        {
            { "Glass",     new Part { mat = "M_WickLantern_Glass",     baseLinear = new Color(1f, 0.479f, 0.074f),  emitLinear = new Color(1f, 0.479f, 0.074f), emit = 0.45f } },
            { "InnerGlow", new Part { mat = "M_WickLantern_InnerGlow", baseLinear = new Color(0.922f, 0.68f, 0.323f), emitLinear = new Color(1f, 0.539f, 0.107f), emit = 1.2f } },
            { "Frame",     new Part { mat = "M_WickLantern_Frame",     baseLinear = new Color(0.784f, 0.584f, 0.381f) } },
            { "Handle",    new Part { mat = "M_WickLantern_Frame",     baseLinear = new Color(0.784f, 0.584f, 0.381f) } },
            { "Highlight", new Part { mat = "M_WickLantern_Sparkle",   baseLinear = new Color(1f, 1f, 1f), emitLinear = new Color(1f, 1f, 1f), emit = 0.6f } },
            { "Eye",       new Part { mat = "M_WickLantern_Eyes",      baseLinear = new Color(0.024f, 0.008f, 0.002f) } },
            { "Cheek",     new Part { mat = "M_WickLantern_Cheeks",    baseLinear = new Color(1f, 0.462f, 0.462f) } },
            { "Mouth",     new Part { mat = "M_WickLantern_Mouth",     baseLinear = new Color(0.068f, 0.018f, 0.005f) } },
        };
        static Part PartFor(string objectName)
        {
            // most specific first (Eye_L_Highlight is a highlight, not an eye)
            foreach (var k in new[] { "Highlight", "InnerGlow", "Glass", "Handle", "Frame", "Cheek", "Mouth", "Eye" }) if (objectName.Contains(k)) return Parts[k];
            return Parts["Frame"];
        }

        [MenuItem("Wickwood/Characters/Use Wick Lantern Model")]
        public static void Menu() { Debug.Log("[Wickwood] " + Apply()); }

        public static string Apply()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx); if (model == null) return "Wick_Lantern.fbx not found at " + Fbx;
            var root = PrefabUtility.LoadPrefabContents(Prefab);
            try
            {
                var body = root.transform.Find("Body"); if (body == null) return "Wick prefab has no Body";
                var template = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Wickwood/Art/Materials/M_Wick_Glass.mat");
                var old = body.Find("Lantern");
                if (template == null && old) template = old.GetComponent<Renderer>() ? old.GetComponent<Renderer>().sharedMaterial : null;
                if (old) Object.DestroyImmediate(old.gameObject);

                var lantern = (GameObject)PrefabUtility.InstantiatePrefab(model, body); lantern.name = "Lantern";
                // the Blender model faces +Z in Unity; Wickwood characters face -Z
                lantern.transform.localRotation = Quaternion.Euler(0, 180f, 0);
                var b = LocalBounds(lantern.transform, body); float k = Height / Mathf.Max(0.01f, b.size.y);
                lantern.transform.localScale = Vector3.one * k;
                b = LocalBounds(lantern.transform, body);
                lantern.transform.localPosition += new Vector3(-b.center.x, -b.min.y, -b.center.z); // bottom of the lantern on the Body's origin, centred

                WWPaths.Ensure(MatDir);
                int n = 0;
                foreach (var r in lantern.GetComponentsInChildren<Renderer>(true))
                {
                    var mat = Material(PartFor(r.name), template); var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                    r.sharedMaterials = mats; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; n++;
                }
                var glow = body.Find("Glow"); if (glow) glow.localPosition = new Vector3(0, Height * 0.45f, 0); // the light sits inside the glass
                var col = root.GetComponent<SphereCollider>(); if (col) { col.center = new Vector3(0, body.localPosition.y + Height * 0.45f, 0); col.radius = 0.32f; }
                PrefabUtility.SaveAsPrefabAsset(root, Prefab);
                return "Wick prefab now uses Wick_Lantern (" + n + " parts, scale " + k.ToString("F2") + ")";
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static Bounds LocalBounds(Transform model, Transform space)
        {
            bool any = false; var b = new Bounds();
            foreach (var f in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!f.sharedMesh) continue; var mb = f.sharedMesh.bounds;
                var m = space.worldToLocalMatrix * f.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = m.MultiplyPoint3x4(c); if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            return b;
        }

        static Material Material(Part part, Material template)
        {
            string path = MatDir + "/" + part.mat + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = template ? new Material(template) : new Material(Shader.Find("Wickwood/StylizedLit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", part.baseLinear.gamma); // Blender stores linear colours; Unity materials take sRGB
            var e = part.emitLinear.gamma * part.emit; e.a = 1f;
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", part.emit > 0 ? e : Color.black);
            if (m.HasProperty("_RimStrength")) m.SetFloat("_RimStrength", part.emit > 0 ? 0.5f : 0.3f);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
