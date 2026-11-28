// Wickwood - captures a frame WITH the UI even when the Game view is in the background (QA screenshots).
// Renders the main camera, then the overlay canvases through a temporary UI camera, and composites them.
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Wickwood.EditorTools
{
    public static class WWUICapture
    {
        public static string Capture(string path, int w = 1920, int h = 1080)
        {
            var cam = Camera.main; if (cam == null) return "no camera";
            var sceneRT = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
            var prev = cam.targetTexture; cam.targetTexture = sceneRT; cam.Render(); cam.targetTexture = prev;

            var uiCamGo = new GameObject("UICaptureCam"); var ui = uiCamGo.AddComponent<Camera>();
            ui.clearFlags = CameraClearFlags.SolidColor; ui.backgroundColor = new Color(0, 0, 0, 0); ui.cullingMask = 1 << 31;
            ui.orthographic = true; ui.nearClipPlane = 0.1f; ui.farClipPlane = 100f; ui.transform.position = new Vector3(0, -5000, 0);
            var ud = ui.GetUniversalAdditionalCameraData(); ud.renderPostProcessing = false; ud.antialiasing = AntialiasingMode.None;
            var uiRT = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32); ui.targetTexture = uiRT; ui.aspect = (float)w / h;
            var changed = new List<(Canvas c, RenderMode m, int layer, Camera cam)>();
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas || !c.isActiveAndEnabled || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                changed.Add((c, c.renderMode, c.gameObject.layer, c.worldCamera));
                c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = ui; c.planeDistance = 10f; c.gameObject.layer = 31;
            }
            Canvas.ForceUpdateCanvases(); ui.Render();
            foreach (var x in changed) { x.c.renderMode = x.m; x.c.worldCamera = x.cam; x.c.gameObject.layer = x.layer; }

            Texture2D Read(RenderTexture rt) { RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = null; return t; }
            var a = Read(sceneRT); var b = Read(uiRT);
            var pa = a.GetPixels32(); var pb = b.GetPixels32();
            for (int i = 0; i < pa.Length; i++)
            {
                float k = pb[i].a / 255f; if (k <= 0f) continue;
                pa[i] = new Color32((byte)Mathf.Min(255, pb[i].r + pa[i].r * (1 - k)), (byte)Mathf.Min(255, pb[i].g + pa[i].g * (1 - k)), (byte)Mathf.Min(255, pb[i].b + pa[i].b * (1 - k)), 255);
            }
            a.SetPixels32(pa); a.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, a.EncodeToJPG(88));
            Object.DestroyImmediate(a); Object.DestroyImmediate(b); Object.DestroyImmediate(uiCamGo);
            sceneRT.Release(); uiRT.Release(); Object.DestroyImmediate(sceneRT); Object.DestroyImmediate(uiRT);
            return path;
        }
    }
}
