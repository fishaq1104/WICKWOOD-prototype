// Wickwood - storybook lighting & colour grading for the felt art direction.
// Applied automatically after every scene build; also Wickwood > Felt Look > Apply Lighting (open scene).
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Wickwood.EditorTools
{
    public static class WWLook
    {
        [MenuItem("Wickwood/Felt Look/Apply Lighting (open scene)")]
        public static void Menu() { Apply(EditorSceneManager.GetActiveScene().name); EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); }

        static T Get<T>(VolumeProfile p) where T : VolumeComponent { if (!p.TryGet<T>(out var c)) { c = p.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, p); } c.active = true; return c; }

        public static void SharedGrade()
        {
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(WWPaths.Root + "/Settings/VP_Village_GoldenHour.asset");
            if (p == null) return;
            var tm = Get<Tonemapping>(p); tm.mode.Override(TonemappingMode.Neutral);
            var ca = Get<ColorAdjustments>(p); ca.postExposure.Override(0.12f); ca.contrast.Override(4f); ca.saturation.Override(-6f); ca.colorFilter.Override(new Color(1f, 0.98f, 0.95f));
            var bl = Get<Bloom>(p); bl.threshold.Override(1.05f); bl.intensity.Override(0.32f); bl.scatter.Override(0.65f); bl.tint.Override(new Color(1f, 0.88f, 0.72f));
            var wb = Get<WhiteBalance>(p); wb.temperature.Override(12f); wb.tint.Override(2f);
            var vg = Get<Vignette>(p); vg.intensity.Override(0.18f); vg.smoothness.Override(0.5f); vg.color.Override(new Color(0.28f, 0.18f, 0.12f));
            // lift the shadows warm (no harsh black), soften highlights
            var smh = Get<ShadowsMidtonesHighlights>(p);
            smh.shadows.Override(new Vector4(1.04f, 0.98f, 0.94f, 0.06f)); smh.midtones.Override(new Vector4(1.01f, 1f, 0.97f, 0f)); smh.highlights.Override(new Vector4(1.02f, 1f, 0.95f, -0.04f));
            // gentle far blur: the "miniature diorama" depth, never touching gameplay distances
            var dof = Get<DepthOfField>(p); dof.mode.Override(DepthOfFieldMode.Gaussian); dof.gaussianStart.Override(38f); dof.gaussianEnd.Override(150f); dof.gaussianMaxRadius.Override(0.7f); dof.highQualitySampling.Override(true);
            EditorUtility.SetDirty(p);

            // softer, rounder ambient occlusion between wool shapes
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
            if (rd != null)
                foreach (var f in rd.rendererFeatures)
                    if (f != null && f.GetType().Name == "ScreenSpaceAmbientOcclusion")
                    {
                        var so = new SerializedObject(f); var s = so.FindProperty("m_Settings");
                        s.FindPropertyRelative("Intensity").floatValue = 1.1f; s.FindPropertyRelative("Radius").floatValue = 0.55f;
                        var fall = s.FindPropertyRelative("Falloff"); if (fall != null) fall.floatValue = 60f;
                        so.ApplyModifiedProperties();
                    }
            // warm cream-to-peach sky
            var sky = AssetDatabase.LoadAssetAtPath<Material>(WWPaths.Mats + "/M_Sky_GoldenHour.mat");
            if (sky != null)
            {
                sky.SetColor("_TopColor", new Color(0.62f, 0.70f, 0.80f)); sky.SetColor("_MidColor", new Color(0.97f, 0.86f, 0.72f));
                sky.SetColor("_HorizonColor", new Color(1f, 0.89f, 0.72f)); sky.SetColor("_BottomColor", new Color(0.62f, 0.60f, 0.46f));
                sky.SetColor("_SunColor", new Color(1f, 0.80f, 0.52f)); sky.SetFloat("_SunGlowIntensity", 0.7f);
                EditorUtility.SetDirty(sky);
            }
            AssetDatabase.SaveAssets();
        }

        public static void Apply(string scene)
        {
            SharedGrade();
            Light sun = null;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { sun = l; break; }
            bool woods = scene == "Forest_Area", interior = scene == "Cottage_Interior";
            if (sun != null)
            {
                sun.shadows = LightShadows.Soft; sun.shadowStrength = interior ? 0.5f : 0.62f; sun.shadowNormalBias = 0.5f;
                if (woods) { sun.color = new Color(0.92f, 0.86f, 0.98f); sun.intensity = 1.05f; }
                else if (interior) { sun.color = new Color(1f, 0.86f, 0.68f); sun.intensity = 0.6f; }
                else { sun.color = new Color(1f, 0.84f, 0.64f); sun.intensity = 1.55f; sun.transform.rotation = Quaternion.Euler(32f, -38f, 0f); }
                RenderSettings.sun = sun;
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            if (woods)
            {
                RenderSettings.ambientSkyColor = new Color(0.52f, 0.56f, 0.70f); RenderSettings.ambientEquatorColor = new Color(0.46f, 0.48f, 0.56f); RenderSettings.ambientGroundColor = new Color(0.24f, 0.24f, 0.26f);
                RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = new Color(0.60f, 0.62f, 0.74f); RenderSettings.fogStartDistance = 12f; RenderSettings.fogEndDistance = 95f;
            }
            else if (interior)
            {
                RenderSettings.ambientSkyColor = new Color(0.82f, 0.72f, 0.62f); RenderSettings.ambientEquatorColor = new Color(0.72f, 0.60f, 0.50f); RenderSettings.ambientGroundColor = new Color(0.44f, 0.36f, 0.30f);
                RenderSettings.fog = false;
            }
            else
            {
                RenderSettings.ambientSkyColor = new Color(0.74f, 0.74f, 0.78f); RenderSettings.ambientEquatorColor = new Color(0.80f, 0.70f, 0.57f); RenderSettings.ambientGroundColor = new Color(0.44f, 0.40f, 0.30f);
                RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = new Color(0.94f, 0.85f, 0.72f); RenderSettings.fogStartDistance = 45f; RenderSettings.fogEndDistance = 240f;
            }
            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(WWPaths.Mats + "/M_Sky_GoldenHour.mat");
            // lantern light: warm golden pools with soft falloff
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Point && l.name == "Light") { l.color = new Color(1f, 0.76f, 0.46f); if (l.intensity > 1.9f) l.intensity = 1.9f; }
            // the main menu gets a soft storybook bokeh instead of the far blur
            if (scene == "MainMenu") MenuDof();
        }

        static void MenuDof()
        {
            string path = WWPaths.Root + "/Settings/VP_MenuBokeh.asset";
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (p == null) { p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, path); }
            var dof = Get<DepthOfField>(p); dof.mode.Override(DepthOfFieldMode.Bokeh); dof.focusDistance.Override(14f); dof.aperture.Override(4.5f); dof.focalLength.Override(60f); dof.bladeCount.Override(6);
            var bl = Get<Bloom>(p); bl.intensity.Override(0.5f); bl.threshold.Override(0.95f);
            EditorUtility.SetDirty(p); AssetDatabase.SaveAssets();
            var pp = GameObject.Find("Post_Processing");
            if (pp == null) return;
            var t = pp.transform.Find("Menu_Bokeh");
            if (t == null) { t = new GameObject("Menu_Bokeh").transform; t.SetParent(pp.transform, false); }
            var v = t.GetComponent<Volume>() ?? t.gameObject.AddComponent<Volume>();
            v.isGlobal = true; v.priority = 4; v.sharedProfile = p;
        }
    }
}
