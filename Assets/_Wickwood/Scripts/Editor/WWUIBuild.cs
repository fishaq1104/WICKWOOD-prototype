// Wickwood - felt storybook UI: art import, fonts, character portraits, map capture and shared UI helpers.
// Screens are built in WWUIScreens.cs. Menu: Wickwood > UI > ...
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace Wickwood.EditorTools
{
    public static partial class WWUI
    {
        public const string Art = WWPaths.Root + "/Art/UI";
        public const string FontDir = WWPaths.Root + "/Art/Fonts";
        public static readonly Color InkC = new Color(0.36f, 0.22f, 0.15f), CreamC = new Color(0.99f, 0.95f, 0.87f), PlumC = new Color(0.52f, 0.30f, 0.38f), LeafC = new Color(0.32f, 0.43f, 0.2f);

        // ------------------------------------------------------------------ art import
        static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
        {
            { "UI_FeltButton", new Vector4(92, 88, 92, 88) }, { "UI_FeltButtonGreen", new Vector4(92, 88, 92, 88) },
            { "UI_NameTag", new Vector4(68, 66, 68, 66) }, { "UI_FeltPanel", new Vector4(106, 106, 106, 106) },
            { "UI_FeltPanelDark", new Vector4(106, 106, 106, 106) },
            { "J_Cover", new Vector4(120, 120, 120, 120) }, { "J_Page", new Vector4(80, 80, 80, 80) }, { "J_Tab", new Vector4(80, 70, 80, 70) }, { "J_RoundMask", new Vector4(48, 48, 48, 48) }, { "UI_MapTag", new Vector4(70, 68, 70, 68) },
        };

        [MenuItem("Wickwood/UI/1. Import Art + Fonts")]
        public static void ImportAll() { ImportArt(); Fonts(); }

        public static void ImportArt()
        {
            AssetDatabase.Refresh();
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Art }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(p) as TextureImporter; if (imp == null) continue;
                string n = Path.GetFileNameWithoutExtension(p);
                imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single;
                imp.mipmapEnabled = false; imp.alphaIsTransparency = true; imp.sRGBTexture = true; imp.wrapMode = TextureWrapMode.Clamp;
                imp.maxTextureSize = 4096; imp.filterMode = FilterMode.Bilinear;
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                bool mult4 = tex != null && tex.width % 4 == 0 && tex.height % 4 == 0 && tex.width * tex.height > 600000;
                imp.textureCompression = mult4 ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
                imp.spriteBorder = Borders.TryGetValue(n, out var b) ? b : Vector4.zero;
                imp.SaveAndReimport();
            }
        }

        public static Sprite S(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + "/" + name + ".png");

        // ------------------------------------------------------------------ fonts (OFL, see Art/Fonts/FONTS_LICENSE.txt)
        public static TMP_FontAsset Lora => Font("Lora-Bold");
        public static TMP_FontAsset Poppins => Font("Poppins-Medium");
        public static TMP_FontAsset Comic => Font("ComicRelief-Bold");
        /// The one display font for headings, plaques and buttons on every screen (the title screen's hand-lettered look).
        /// Reading text uses Poppins. Change this one line to restyle every screen at once.
        public static TMP_FontAsset Display => Comic;

        public static void Fonts() { Font("Lora-Bold"); Font("Poppins-Medium"); Font("ComicRelief-Bold"); }

        public static TMP_FontAsset Font(string file)
        {
            string path = FontDir + "/" + file + " SDF.asset";
            var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (fa != null) return fa;
            var src = AssetDatabase.LoadAssetAtPath<Font>(FontDir + "/" + file + ".ttf");
            fa = TMP_FontAsset.CreateFontAsset(src, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            fa.name = file + " SDF";
            AssetDatabase.CreateAsset(fa, path);
            fa.atlasTextures[0].name = file + " Atlas"; AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
            fa.material.name = file + " Material"; AssetDatabase.AddObjectToAsset(fa.material, fa);
            // pre-fill the common characters so text never pops in
            fa.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,;:!?'\"()-/&’‘“”—–…•+%");
            EditorUtility.SetDirty(fa); AssetDatabase.SaveAssets();
            return fa;
        }

        /// A text material with a soft shadow underlay + thin outline, for text drawn straight over the 3D world.
        public static Material ShadowMat(TMP_FontAsset fa, Color outline, float width)
        {
            string path = FontDir + "/" + fa.name.Replace(" SDF", "") + " Shadow.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(fa.material); AssetDatabase.CreateAsset(m, path); }
            m.shader = fa.material.shader; m.SetTexture("_MainTex", fa.atlasTexture);
            m.SetFloat("_OutlineWidth", width); m.SetColor("_OutlineColor", outline); m.EnableKeyword("OUTLINE_ON");
            m.EnableKeyword("UNDERLAY_ON"); m.SetColor("_UnderlayColor", new Color(0.2f, 0.1f, 0.05f, 0.6f));
            m.SetFloat("_UnderlayOffsetX", 0.3f); m.SetFloat("_UnderlayOffsetY", -0.6f); m.SetFloat("_UnderlayDilate", 0.3f); m.SetFloat("_UnderlaySoftness", 0.4f);
            EditorUtility.SetDirty(m); return m;
        }

        // ------------------------------------------------------------------ portraits for the dialogue box
        public static readonly (string prefab, string speaker, float top, float zoom)[] Cast =
        {
            ("Wick", "Wick", 0.48f, 0.44f), ("Hero_Placeholder", "The Mender", 0.3f, 0.34f), ("Bramble", "Bramble", 0.3f, 0.36f),
            ("Fen", "Fen", 0.34f, 0.38f), ("Pip", "Pip", 0.3f, 0.34f), ("Rook", "Rook", 0.42f, 0.5f),
            ("Res_Gardener", "Concerned Gardener", 0.3f, 0.36f), ("Res_BeeGold", "Bee Supporter", 0.3f, 0.36f),
            ("Res_PathPlum", "Worried Neighbour", 0.3f, 0.36f), ("Res_BeeBlue", "Path Helper", 0.3f, 0.36f),
        };

        [MenuItem("Wickwood/UI/2. Render Portraits")]
        public static string Portraits()
        {
            string back = EditorSceneManager.GetActiveScene().path;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.85f, 0.82f, 0.8f); RenderSettings.ambientEquatorColor = new Color(0.8f, 0.7f, 0.6f); RenderSettings.ambientGroundColor = new Color(0.45f, 0.38f, 0.3f);
            var key = new GameObject("Key").AddComponent<Light>(); key.type = LightType.Directional; key.color = new Color(1f, 0.9f, 0.76f); key.intensity = 1.25f; key.transform.rotation = Quaternion.Euler(35, 30, 0); key.shadows = LightShadows.Soft;
            var fill = new GameObject("Fill").AddComponent<Light>(); fill.type = LightType.Directional; fill.color = new Color(0.8f, 0.85f, 1f); fill.intensity = 0.35f; fill.transform.rotation = Quaternion.Euler(20, -140, 0);
            var cam = new GameObject("PortraitCam").AddComponent<Camera>();
            cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.96f, 0.91f, 0.82f, 1f); cam.nearClipPlane = 0.05f; cam.farClipPlane = 20f;
            var ucd = cam.GetUniversalAdditionalCameraData(); ucd.renderPostProcessing = false; ucd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var rt = new RenderTexture(512, 512, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            WWPaths.Ensure(Art + "/Portraits"); int n = 0;
            foreach (var c in Cast)
            {
                var pf = WWAssets.LoadPrefab("Characters/" + c.prefab); if (pf == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf); go.transform.rotation = Quaternion.Euler(0, -18f, 0);
                var b = new Bounds(go.transform.position, Vector3.zero); foreach (var r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                float cy = b.max.y - b.size.y * c.top;
                cam.orthographicSize = b.size.y * c.zoom;
                cam.transform.position = new Vector3(b.center.x, cy, b.center.z - 6f); cam.transform.rotation = Quaternion.identity;
                cam.Render();
                RenderTexture.active = rt; var t = new Texture2D(512, 512, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, 512, 512), 0, 0); t.Apply(); RenderTexture.active = null;
                string p = Art + "/Portraits/Portrait_" + c.prefab + ".png"; File.WriteAllBytes(p, t.EncodeToPNG());
                Object.DestroyImmediate(t); Object.DestroyImmediate(go); n++;
                AssetDatabase.ImportAsset(p);
                var imp = (TextureImporter)AssetImporter.GetAtPath(p); imp.textureType = TextureImporterType.Sprite; imp.mipmapEnabled = false; imp.textureCompression = TextureImporterCompression.Uncompressed; imp.SaveAndReimport();
            }
            cam.targetTexture = null; Object.DestroyImmediate(rt);
            if (!string.IsNullOrEmpty(back)) EditorSceneManager.OpenScene(back);
            return "portraits: " + n;
        }
        public static Sprite Portrait(string prefab) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + "/Portraits/Portrait_" + prefab + ".png");

        // ------------------------------------------------------------------ map capture (top-down of Village_Main)
        public static readonly Vector2 MapMin = new Vector2(-83, -45), MapSize = new Vector2(150, 100);

        [MenuItem("Wickwood/UI/3. Capture Village Map")]
        public static string CaptureMap()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Wickwood/Scenes/Village_Main.unity");
            bool fog = RenderSettings.fog; RenderSettings.fog = false;
            var cam = new GameObject("MapCam").AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = MapSize.y * 0.5f; cam.aspect = MapSize.x / MapSize.y;
            cam.transform.position = new Vector3(MapMin.x + MapSize.x * 0.5f, 220f, MapMin.y + MapSize.y * 0.5f); cam.transform.rotation = Quaternion.Euler(90, 0, 0);
            cam.nearClipPlane = 1f; cam.farClipPlane = 400f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.62f, 0.4f);
            var ucd = cam.GetUniversalAdditionalCameraData(); ucd.renderPostProcessing = false; ucd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var rt = new RenderTexture(1800, 1200, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam.targetTexture = rt;
            cam.useOcclusionCulling = false;
            var lods = Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None);
            foreach (var g in lods) g.ForceLOD(0);
            cam.Render();
            foreach (var g in lods) g.ForceLOD(-1);
            RenderTexture.active = rt; var t = new Texture2D(1800, 1200, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1800, 1200), 0, 0); t.Apply(); RenderTexture.active = null;
            WWPaths.Ensure(WWPaths.Root + "/Art/UI/Source");
            string p = WWPaths.Root + "/Art/UI/Source/Map_Village_Raw.png"; File.WriteAllBytes(p, t.EncodeToPNG());
            cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(t); Object.DestroyImmediate(cam.gameObject);
            RenderSettings.fog = fog;
            EditorSceneManager.OpenScene(scene.path); // reload: nothing in the scene is kept from the capture
            return p;
        }

        // ------------------------------------------------------------------ shared UI helpers
        public static RectTransform R(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform)); var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false); rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size; return rt;
        }
        public static RectTransform Stretch(Transform parent, string name)
        {
            var rt = R(parent, name, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; return rt;
        }
        public static Image Img(Transform parent, string name, string sprite, Vector2 anchor, Vector2 pos, Vector2 size, Color? c = null, bool raycast = false)
        {
            var rt = R(parent, name, anchor, new Vector2(0.5f, 0.5f), pos, size);
            var img = rt.gameObject.AddComponent<Image>(); img.sprite = sprite != null ? S(sprite) : null; img.color = c ?? Color.white; img.raycastTarget = raycast;
            if (img.sprite != null && img.sprite.border != Vector4.zero) img.type = Image.Type.Sliced; else img.preserveAspect = true;
            return img;
        }
        public static TextMeshProUGUI T(Transform parent, string name, string text, TMP_FontAsset font, float size, Color c, Vector2 pos, Vector2 box, TextAlignmentOptions al = TextAlignmentOptions.Center)
        {
            var rt = R(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, box);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>(); t.font = font; t.text = text; t.fontSize = size; t.color = c; t.alignment = al; t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal; t.overflowMode = TextOverflowModes.Overflow; return t;
        }
        /// Felt pill button with a Display label and optional little icons either side.
        public static Button FeltButton(Transform parent, string label, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction action, float fontSize = 46, string icon = null, bool green = false)
        {
            var img = Img(parent, "Button_" + label.Replace(" ", ""), green ? "UI_FeltButtonGreen" : "UI_FeltButton", new Vector2(0.5f, 0.5f), pos, size, Color.white, true);
            var b = img.gameObject.AddComponent<Button>(); b.targetGraphic = img;
            var cb = b.colors; cb.normalColor = Color.white; cb.highlightedColor = new Color(1f, 0.93f, 0.78f); cb.selectedColor = new Color(1f, 0.9f, 0.72f); cb.pressedColor = new Color(0.9f, 0.8f, 0.66f); cb.fadeDuration = 0.08f; b.colors = cb;
            img.gameObject.AddComponent<Wickwood.WWButtonFX>();
            T(img.transform, "Label", label, Display, fontSize, green ? CreamC : InkC, new Vector2(0, 3), new Vector2(size.x - 160, size.y));
            if (icon != null)
                foreach (float sx in new[] { -1f, 1f })
                    Img(img.transform, "Icon", icon, new Vector2(0.5f, 0.5f), new Vector2(sx * (size.x * 0.5f - 92), 4), new Vector2(46, 46));
            if (action != null) UnityEditor.Events.UnityEventTools.AddPersistentListener(b.onClick, action);
            return b;
        }
        public static Button CircleButton(Transform parent, string name, string icon, Vector2 anchor, Vector2 pos, float size, UnityEngine.Events.UnityAction action)
        {
            var img = Img(parent, name, "UI_FeltCircle", anchor, pos, new Vector2(size, size), Color.white, true);
            var b = img.gameObject.AddComponent<Button>(); b.targetGraphic = img;
            var cb = b.colors; cb.highlightedColor = new Color(1f, 0.93f, 0.78f); cb.selectedColor = new Color(1f, 0.93f, 0.78f); b.colors = cb;
            img.gameObject.AddComponent<Wickwood.WWButtonFX>();
            Img(img.transform, "Icon", icon, new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(size * 0.5f, size * 0.5f));
            if (action != null) UnityEditor.Events.UnityEventTools.AddPersistentListener(b.onClick, action);
            return b;
        }
    }
}
