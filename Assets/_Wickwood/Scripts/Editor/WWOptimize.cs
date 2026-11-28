// Wickwood - art-independent performance pass. Runs after every build; also Wickwood > Phase 6 > Optimize Open Scene.
// 1) small objects stop casting shadows (invisible at this size, but each one costs a draw)
// 2) the camera stops drawing beyond the fog
// 3) distant LODs are culled once they are a speck on screen
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wickwood.EditorTools
{
    public static class WWOptimize
    {
        [MenuItem("Wickwood/Phase 6/Optimize Open Scene")]
        public static void Menu() { Debug.Log("[Wickwood] " + Apply()); EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); }

        [MenuItem("Wickwood/Phase 6/Optimize All Scenes")]
        public static void MenuAll()
        {
            foreach (var b in EditorBuildSettings.scenes)
            {
                var s = EditorSceneManager.OpenScene(b.path);
                Debug.Log("[Wickwood] " + s.name + ": " + Apply());
                EditorSceneManager.SaveScene(s);
            }
        }

        public static string Apply(float smallShadowSize = 1.3f)
        {
            int noShadow = 0, lods = 0;
            var env = GameObject.Find("Environment");
            if (env != null)
                foreach (var r in env.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is ParticleSystemRenderer) continue;
                    if (r.bounds.size.y < smallShadowSize && r.bounds.size.x < 2.5f && r.bounds.size.z < 2.5f && r.shadowCastingMode != ShadowCastingMode.Off)
                    { r.shadowCastingMode = ShadowCastingMode.Off; noShadow++; }
                }
            foreach (var lg in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var l = lg.GetLODs();
                if (l.Length == 0) continue;
                float cull = 0.012f;
                if (l[l.Length - 1].screenRelativeTransitionHeight < cull) { l[l.Length - 1].screenRelativeTransitionHeight = cull; lg.SetLODs(l); lods++; }
                // far LOD casts no shadow: it is only seen in the haze
                if (l.Length > 1) foreach (var r in l[l.Length - 1].renderers) if (r) r.shadowCastingMode = ShadowCastingMode.Off;
            }
            float far = RenderSettings.fog ? Mathf.Clamp(RenderSettings.fogEndDistance + 25f, 60f, 300f) : 120f;
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.farClipPlane = far;
            foreach (var cm in Object.FindObjectsByType<Unity.Cinemachine.CinemachineCamera>(FindObjectsSortMode.None)) { var lens = cm.Lens; lens.FarClipPlane = far; cm.Lens = lens; }
            return $"{noShadow} small objects no longer cast shadows, {lods} LOD groups cull at distance, camera draws to {far:F0} m";
        }
    }
}
