// Wickwood editor toolkit - Phase 5: MainMenu, Garden, Greenhouse, Forest and Cottage interior scenes,
// plus the travel arch / props they need. Every scene shares the same palette, shaders and lighting style.
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using G = Wickwood.EditorTools.WWMeshGen;

namespace Wickwood.EditorTools
{
    public static class WWScenes
    {
        const string SceneDir = "Assets/_Wickwood/Scenes/";
        static string PropM => WWPaths.Models + "/Props";
        static string AreaM => WWPaths.Models + "/Areas";
        static Material Static => WWMat.Get("M_Palette");
        static Material Plant => WWMat.Get("M_Palette_Plant");
        public static readonly string[] Order = { "MainMenu", "Village_Main", "Garden_Area", "Greenhouse_Area", "Forest_Area", "Cottage_Interior" };

        // =====================================================================================  menu entry points
        [MenuItem("Wickwood/Phase 5/1. Build Area Prefabs")] public static void Prefabs() { BuildPrefabs(); }
        [MenuItem("Wickwood/Phase 5/2. Build Main Menu")] public static void Menu() { BuildMainMenu(); }
        [MenuItem("Wickwood/Phase 5/3. Build Garden Area")] public static void Garden() { BuildGarden(); }
        [MenuItem("Wickwood/Phase 5/4. Build Greenhouse Area")] public static void Greenhouse() { BuildGreenhouse(); }
        [MenuItem("Wickwood/Phase 5/5. Build Forest Area")] public static void Forest() { BuildForest(); }
        [MenuItem("Wickwood/Phase 5/6. Build Cottage Interior")] public static void Cottage() { BuildCottage(); }
        [MenuItem("Wickwood/Phase 5/Build All Scenes")]
        public static void All()
        {
            BuildPrefabs(); BuildMainMenu(); BuildGarden(); BuildGreenhouse(); BuildForest(); BuildCottage();
            EditorSceneManager.OpenScene(SceneDir + "Village_Main.unity");
        }

        public static void SetBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene>();
            foreach (var n in Order) if (System.IO.File.Exists(SceneDir + n + ".unity")) list.Add(new EditorBuildSettingsScene(SceneDir + n + ".unity", true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        // =====================================================================================  scene scaffolding
        static Transform Root(string name, Transform parent = null) { var t = new GameObject(name).transform; if (parent) t.SetParent(parent, false); return t; }

        static Scene NewScene(out Transform env)
        {
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            env = Root("Environment");
            foreach (var n in new[] { "Terrain", "Buildings", "Landmarks", "Vegetation", "Props", "Decorations", "Interactables", "Zones" }) Root(n, env);
            var l = Root("Lighting"); Root("Post_Processing", l); Root("Probes", l);
            Root("VFX");
            var g = Root("Gameplay"); Root("Spawns", g);
            Root("UI");
            return s;
        }

        static void Save(Scene s, string name)
        {
            WWLook.Apply(name);
            WWOptimize.Apply();
            EditorSceneManager.SaveScene(s, SceneDir + name + ".unity");
            SetBuildSettings();
        }

        enum Mood { Golden, Woods, Interior, Bright }

        static void Lighting(Mood mood)
        {
            var lt = GameObject.Find("Lighting").transform;
            var sunGo = new GameObject("Sun_Directional"); sunGo.transform.SetParent(lt, false);
            var sun = sunGo.AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.75f;
            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(WWPaths.Mats + "/M_Sky_GoldenHour.mat");
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.fogMode = FogMode.Linear;
            switch (mood)
            {
                case Mood.Golden:
                case Mood.Bright:
                    sun.color = new Color(1f, 0.8f, 0.58f); sun.intensity = mood == Mood.Bright ? 1.9f : 1.7f; sunGo.transform.rotation = Quaternion.Euler(30, -35, 0);
                    RenderSettings.ambientSkyColor = new Color(0.66f, 0.66f, 0.76f) * (mood == Mood.Bright ? 1.1f : 1f);
                    RenderSettings.ambientEquatorColor = new Color(0.70f, 0.60f, 0.48f); RenderSettings.ambientGroundColor = new Color(0.32f, 0.30f, 0.22f);
                    RenderSettings.fog = true; RenderSettings.fogColor = new Color(0.90f, 0.76f, 0.60f); RenderSettings.fogStartDistance = 35f; RenderSettings.fogEndDistance = 200f;
                    break;
                case Mood.Woods:
                    sun.color = new Color(0.85f, 0.82f, 1f); sun.intensity = 1.0f; sunGo.transform.rotation = Quaternion.Euler(38, -60, 0);
                    RenderSettings.ambientSkyColor = new Color(0.42f, 0.48f, 0.66f); RenderSettings.ambientEquatorColor = new Color(0.36f, 0.4f, 0.52f); RenderSettings.ambientGroundColor = new Color(0.15f, 0.16f, 0.2f);
                    RenderSettings.fog = true; RenderSettings.fogColor = new Color(0.50f, 0.54f, 0.70f); RenderSettings.fogStartDistance = 6f; RenderSettings.fogEndDistance = 85f;
                    break;
                case Mood.Interior:
                    sun.color = new Color(1f, 0.85f, 0.65f); sun.intensity = 0.6f; sunGo.transform.rotation = Quaternion.Euler(40, -30, 0);
                    RenderSettings.ambientSkyColor = new Color(0.78f, 0.66f, 0.56f); RenderSettings.ambientEquatorColor = new Color(0.66f, 0.52f, 0.42f); RenderSettings.ambientGroundColor = new Color(0.36f, 0.28f, 0.22f);
                    RenderSettings.fog = false;
                    break;
            }
            var ppT = GameObject.Find("Post_Processing").transform;
            var v = ppT.gameObject.AddComponent<Volume>(); v.isGlobal = true; v.priority = 1;
            v.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(WWPaths.Root + "/Settings/VP_Village_GoldenHour.asset");
            string extra = mood == Mood.Woods ? "VP_WhisperingWoods" : mood == Mood.Interior ? "VP_Interior" : null;
            if (mood == Mood.Interior) MakeInteriorProfile();
            if (extra != null)
            {
                var g = new GameObject("Mood_Volume"); g.transform.SetParent(ppT, false);
                var v2 = g.AddComponent<Volume>(); v2.isGlobal = true; v2.priority = 3; v2.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(WWPaths.Root + "/Settings/" + extra + ".asset");
            }
            var probeGo = new GameObject("Reflection_Area"); probeGo.transform.SetParent(GameObject.Find("Probes").transform, false); probeGo.transform.position = new Vector3(0, 5, 0);
            var probe = probeGo.AddComponent<ReflectionProbe>(); probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce; probe.size = new Vector3(140, 50, 140); probe.resolution = 128; probe.hdr = true;
        }

        static void MakeInteriorProfile()
        {
            string path = WWPaths.Root + "/Settings/VP_Interior.asset";
            var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (prof == null) { prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, path); }
            for (int i = prof.components.Count - 1; i >= 0; i--) { var c = prof.components[i]; prof.components.RemoveAt(i); Object.DestroyImmediate(c, true); }
            var b = prof.Add<Bloom>(); b.intensity.Override(0.9f); b.threshold.Override(0.9f);
            var vg = prof.Add<Vignette>(); vg.intensity.Override(0.3f);
            var wb = prof.Add<WhiteBalance>(); wb.temperature.Override(12f);
            var ca = prof.Add<ColorAdjustments>(); ca.postExposure.Override(0.25f);
            foreach (var c in prof.components) { c.name = c.GetType().Name; if (!AssetDatabase.Contains(c)) AssetDatabase.AddObjectToAsset(c, prof); }
            EditorUtility.SetDirty(prof); AssetDatabase.SaveAssets();
        }

        // ---- ground height for the current scene (terrain or flat floor)
        static System.Func<float, float, float> Ground = (x, z) => 0f;

        static GameObject Place(string prefabRel, Transform parent, float x, float z, float rotY, float scale = 1f, float yOff = 0f, string rename = null)
        {
            var pf = WWAssets.LoadPrefab(prefabRel);
            if (pf == null) { Debug.LogWarning("[Wickwood] missing prefab " + prefabRel); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            go.transform.position = new Vector3(x, Ground(x, z) + yOff, z);
            go.transform.rotation = Quaternion.Euler(0, rotY, 0);
            go.transform.localScale = Vector3.one * scale;
            if (rename != null) go.name = rename;
            return go;
        }

        static float Face(Vector2 from, Vector2 to) { Vector2 d = to - from; return Mathf.Atan2(-d.x, -d.y) * Mathf.Rad2Deg; }
        static float Toward(Vector2 from, Vector2 to) { Vector2 d = to - from; return Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; }

        static void Spawn(string id, Vector3 pos, float yaw)
        {
            var go = new GameObject("Spawn_" + id); go.transform.SetParent(GameObject.Find("Spawns").transform, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            go.AddComponent<Wickwood.WWSpawnPoint>().id = id;
        }

        static void Zone(string name, Vector3 pos, float r, string desc, int prio = 1)
        {
            var go = new GameObject("Zone_" + name.Replace(" ", "_").Replace("'", "")); go.transform.SetParent(GameObject.Find("Zones").transform, false); go.transform.position = pos;
            var z = go.AddComponent<Wickwood.WWZone>(); z.displayName = name; z.description = desc; z.radius = r; z.priority = prio;
        }

        static Wickwood.WWInteractable Interact(string name, Vector3 pos, string prompt, string msg, Wickwood.WWInteractable.Kind kind = Wickwood.WWInteractable.Kind.Message, Transform anim = null, float radius = 2.2f, string scene = null, string spawn = null)
        {
            var go = new GameObject("Interact_" + name); go.transform.SetParent(GameObject.Find("Interactables").transform, false); go.transform.position = pos;
            var it = go.AddComponent<Wickwood.WWInteractable>(); it.prompt = prompt; it.message = msg; it.kind = kind; it.animated = anim; it.radius = radius; it.targetScene = scene; it.targetSpawn = spawn;
            var fx = WWAssets.LoadPrefab("VFX/VFX_SparkleBurst");
            if (fx != null && kind != Wickwood.WWInteractable.Kind.Travel) { var f = (GameObject)PrefabUtility.InstantiatePrefab(fx, go.transform); f.transform.localPosition = Vector3.up * 1.2f; it.effect = f.GetComponent<ParticleSystem>(); }
            return it;
        }

        static void Fx(string n, Vector3 p, float scale = 1f)
        {
            var pf = WWAssets.LoadPrefab("VFX/" + n); if (pf == null) return;
            var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, GameObject.Find("VFX").transform);
            g.transform.position = p; g.transform.localScale = Vector3.one * scale;
        }

        static void Butterflies(Vector2 c, float spread, int n, System.Random r)
        {
            for (int i = 0; i < n; i++)
            {
                float x = c.x + ((float)r.NextDouble() - 0.5f) * spread, z = c.y + ((float)r.NextDouble() - 0.5f) * spread;
                var b = Place("Props/Butterfly_" + "ABCD"[i % 4], GameObject.Find("VFX").transform, x, z, (float)r.NextDouble() * 360, 1.6f, 0.8f + (float)r.NextDouble());
                if (b) b.GetComponent<Wickwood.WWButterfly>().radius = 3f + (float)r.NextDouble() * 2f;
            }
        }

        static void Player(Vector3 spawnPos, float yaw, bool interior = false)
        {
            Spawn("Default", spawnPos, yaw);
            WWGameplay.Build(spawnPos + Vector3.up * 0.1f, yaw, interior);
        }

        // ---- small reusable terrain for the outdoor areas
        static Terrain AreaTerrain(string name, float size, System.Func<float, float, float> H, System.Func<float, float, float[]> W, float grassDensity, float flowerChance)
        {
            WWPaths.Ensure(WWPaths.Terrain);
            string tdPath = WWPaths.Terrain + "/TD_" + name + ".asset";
            var td = AssetDatabase.LoadAssetAtPath<TerrainData>(tdPath);
            if (td == null) { td = new TerrainData(); AssetDatabase.CreateAsset(td, tdPath); }
            float th = 40f;
            td.heightmapResolution = 257; td.size = new Vector3(size, th, size); td.alphamapResolution = 256; td.SetDetailResolution(512, 32);
            Vector3 o = new Vector3(-size * 0.5f, 0, -size * 0.5f);
            int hr = td.heightmapResolution; var hs = new float[hr, hr];
            for (int y = 0; y < hr; y++) for (int x = 0; x < hr; x++) hs[y, x] = Mathf.Clamp01(H(o.x + x / (float)(hr - 1) * size, o.z + y / (float)(hr - 1) * size) / th);
            td.SetHeights(0, 0, hs);
            string[] ln = { "TL_Grass", "TL_GrassDark", "TL_Dirt", "TL_Soil", "TL_Stone", "TL_Moss" };
            var layers = new TerrainLayer[6];
            for (int i = 0; i < 6; i++) layers[i] = AssetDatabase.LoadAssetAtPath<TerrainLayer>(WWPaths.Terrain + "/" + ln[i] + ".terrainlayer");
            td.terrainLayers = layers;
            int ar = td.alphamapResolution; var al = new float[ar, ar, 6];
            for (int y = 0; y < ar; y++) for (int x = 0; x < ar; x++)
                {
                    var w = W(o.x + (x + 0.5f) / ar * size, o.z + (y + 0.5f) / ar * size);
                    float sum = 0; for (int k = 0; k < 6; k++) sum += w[k];
                    for (int k = 0; k < 6; k++) al[y, x, k] = w[k] / Mathf.Max(sum, 1e-4f);
                }
            td.SetAlphamaps(0, 0, al);
            string[] details = { "Grass_Tuft_A", "Grass_Tuft_B", "Grass_Tuft_Dry", "Detail_Flower_Red", "Detail_Flower_Yellow", "Detail_Flower_White", "Detail_Flower_Purple", "Detail_Flower_Pink" };
            var protos = new List<DetailPrototype>();
            foreach (var dn in details)
                protos.Add(new DetailPrototype { prototype = WWAssets.LoadPrefab("Vegetation/" + dn), usePrototypeMesh = true, renderMode = DetailRenderMode.VertexLit, useInstancing = true, minWidth = 0.7f, maxWidth = 1.25f, minHeight = 0.6f, maxHeight = 1.2f, noiseSpread = 0.4f, healthyColor = Color.white, dryColor = Color.white, alignToGround = 0.6f, density = 1f });
            td.detailPrototypes = protos.ToArray();
            td.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
            int dr = td.detailResolution; var dl = new int[details.Length][,];
            for (int i = 0; i < details.Length; i++) dl[i] = new int[dr, dr];
            var rnd = new System.Random(name.Length * 31);
            for (int y = 0; y < dr; y++) for (int x = 0; x < dr; x++)
                {
                    int ax = Mathf.Min(ar - 1, x * ar / dr), ay = Mathf.Min(ar - 1, y * ar / dr);
                    if (al[ay, ax, 0] + al[ay, ax, 1] + al[ay, ax, 5] < 0.75f) continue;
                    float r = (float)rnd.NextDouble();
                    if (r < grassDensity) dl[r < grassDensity * 0.5f ? 0 : r < grassDensity * 0.94f ? 1 : 2][y, x] = 1;
                    else if ((float)rnd.NextDouble() < flowerChance) dl[3 + rnd.Next(5)][y, x] = 1;
                }
            for (int i = 0; i < details.Length; i++) td.SetDetailLayer(0, 0, i, dl[i]);
            EditorUtility.SetDirty(td);
            var go = Terrain.CreateTerrainGameObject(td); go.name = name + "_Terrain";
            go.transform.SetParent(GameObject.Find("Environment/Terrain").transform, false); go.transform.position = o;
            var t = go.GetComponent<Terrain>(); t.materialTemplate = WWMat.Get("M_Terrain"); t.detailObjectDistance = 90f; t.heightmapPixelError = 3f; t.drawInstanced = true;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.BatchingStatic);
            Ground = (x, z) => t.SampleHeight(new Vector3(x, 0, z)) + t.transform.position.y;
            return t;
        }

        static float SegDist(Vector2 q, Vector3[] c)
        {
            float best = 999;
            for (int i = 0; i < c.Length - 1; i++)
            {
                Vector2 a = new Vector2(c[i].x, c[i].z), b = new Vector2(c[i + 1].x, c[i + 1].z), ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-5f));
                best = Mathf.Min(best, Vector2.Distance(q, a + ab * t));
            }
            return best;
        }
        static float PD(List<Vector3[]> curves, float x, float z) { float b = 999; foreach (var c in curves) b = Mathf.Min(b, SegDist(new Vector2(x, z), c)); return b; }
        static float Soft(float d, float r0, float r1) => Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(r0, r1, d));

        static void Finish(Transform env)
        {
            WWGroundSnap.SnapScene();
            WWAssets.SetStaticRecursive(env.gameObject, true);
        }

        // =====================================================================================  prefabs used by the areas
        public static void BuildPrefabs()
        {
            TravelArch();
            Pumpkin("Pumpkin", 5, "flower_orange");
            Pumpkin("Pumpkin_Gold", 7, "leaf_gold");
            Scarecrow(); Wheelbarrow(); Fountain(); Hedge(); Picnic();
            StandingStone(); Shrine(); HangingPlant(); PottingTable(); Pedestal();
            AssetDatabase.SaveAssets();
        }

        static void TravelArch()
        {
            var md = new WWModel { palette = Static };
            var post = G.Tube(G.Curve(new[] { Vector3.zero, new Vector3(0.1f, 1.5f, 0), new Vector3(-0.05f, 3.1f, 0) }, 4), G.Taper(9, 0.22f, 0.16f), 9, true, true);
            md.Add(post, new Vector3(-1.8f, 0, 0), Vector3.zero, Vector3.one, "trunk");
            md.Add(post, new Vector3(1.8f, 0, 0), new Vector3(0, 180, 0), Vector3.one, "trunk");
            md.Add(G.Torus(1.85f, 0.2f, 30, 8, 180f), new Vector3(0, 3.0f, 0), Vector3.zero, Vector3.one, "trunk");
            var leaf = G.Blob(19, 2, 0.12f, 2f);
            for (int i = 0; i <= 12; i++)
            {
                float a = i / 12f * Mathf.PI;
                md.Add(leaf, new Vector3(Mathf.Cos(a) * 1.85f, 3.0f + Mathf.Sin(a) * 1.85f, -0.15f), new Vector3(0, 0, i * 40), new Vector3(0.32f, 0.2f, 0.22f), i % 3 == 0 ? "leaf_lavender" : "leaf_green");
            }
            md.Add(G.RoundedBox(new Vector3(2.4f, 0.6f, 0.1f), 0.05f), new Vector3(0, 4.15f, -0.25f), Vector3.zero, Vector3.one, "wood");
            md.Add(G.Box(new Vector3(2.2f, 0.48f, 0.02f)), new Vector3(0, 4.15f, -0.31f), Vector3.zero, Vector3.one, "sign_board", false);
            md.AddMat(G.Torus(1.3f, 0.06f, 40, 6), new Vector3(0, 0.08f, 0), new Vector3(90, 0, 0), Vector3.one, WWMat.Get("M_Glow_Purple"));
            var go = md.Build("Travel_Arch", PropM);
            foreach (float x in new[] { -1.8f, 1.8f }) { var b = go.AddComponent<BoxCollider>(); b.center = new Vector3(x, 1.5f, 0); b.size = new Vector3(0.45f, 3f, 0.45f); }
            var txt = new GameObject("SignText"); txt.transform.SetParent(go.transform, false); txt.transform.localPosition = new Vector3(0, 4.15f, -0.33f);
            var t = txt.AddComponent<TextMeshPro>(); t.text = "Somewhere"; t.fontSize = 3; t.fontStyle = FontStyles.Bold; t.alignment = TextAlignmentOptions.Center;
            t.color = new Color(0.55f, 0.25f, 0.4f); t.rectTransform.sizeDelta = new Vector2(2.1f, 0.5f); t.enableAutoSizing = true; t.fontSizeMin = 0.5f; t.fontSizeMax = 3f; t.textWrappingMode = TextWrappingModes.NoWrap;
            var lp = WWAssets.LoadPrefab("Props/Lantern_Hanging");
            foreach (float x in new[] { -1.3f, 1.3f }) { var l = (GameObject)PrefabUtility.InstantiatePrefab(lp); l.transform.SetParent(go.transform, false); l.transform.localPosition = new Vector3(x, 4.35f, 0); }
            var ring = new GameObject("PortalGlow"); ring.transform.SetParent(go.transform, false); ring.transform.localPosition = new Vector3(0, 0.6f, 0);
            var light = ring.AddComponent<Light>(); light.type = LightType.Point; light.color = new Color(0.72f, 0.5f, 1f); light.range = 4.5f; light.intensity = 1.6f; light.shadows = LightShadows.None;
            var pulse = ring.AddComponent<Wickwood.WWPulse>(); pulse.targetLight = light; pulse.lightMin = 0.8f; pulse.lightMax = 2f; pulse.speed = 1.8f;
            var it = go.AddComponent<Wickwood.WWInteractable>(); it.kind = Wickwood.WWInteractable.Kind.Travel; it.prompt = "Go through"; it.radius = 2.4f;
            WWAssets.SavePrefab(go, WWPaths.Prefabs + "/Props/Travel_Arch.prefab");
        }

        static void Pumpkin(string name, int seed, string col)
        {
            var md = new WWModel { palette = Static };
            var lobe = G.Icosphere(3);
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * 360f;
                md.Add(lobe, Quaternion.Euler(0, a, 0) * new Vector3(0, 0.36f, 0.16f), new Vector3(0, a, 0), new Vector3(0.24f, 0.36f, 0.34f), col);
            }
            md.Add(G.Tube(new[] { new Vector3(0, 0.66f, 0), new Vector3(0.03f, 0.8f, 0), new Vector3(0.1f, 0.86f, 0) }, new[] { 0.05f, 0.04f, 0.03f }, 6), Vector3.zero, Vector3.zero, Vector3.one, "stem");
            md.Add(G.Blob(seed, 2, 0.1f, 2f), new Vector3(-0.15f, 0.7f, 0.05f), new Vector3(0, 0, 20), new Vector3(0.2f, 0.03f, 0.13f), "leaf_green");
            Save(md.Build(name, PropM, ColliderKind.Box), "Props/" + name);
        }

        static void Scarecrow()
        {
            var md = new WWModel { palette = Plant };
            md.Add(G.Box(new Vector3(0.12f, 2.4f, 0.12f), 0.02f), new Vector3(0, 1.2f, 0), Vector3.zero, Vector3.one, "wood_dark");
            md.Add(G.Box(new Vector3(1.8f, 0.1f, 0.1f), 0.02f), new Vector3(0, 1.75f, 0), Vector3.zero, Vector3.one, "wood_dark");
            md.Add(G.RoundedBox(new Vector3(0.75f, 0.85f, 0.42f), 0.15f), new Vector3(0, 1.45f, 0), Vector3.zero, Vector3.one, "scarf_teal");
            md.Add(G.Tube(new[] { new Vector3(-0.35f, 1.75f, 0), new Vector3(-0.85f, 1.73f, 0) }, new[] { 0.14f, 0.12f }, 8), Vector3.zero, Vector3.zero, Vector3.one, "scarf_teal");
            md.Add(G.Tube(new[] { new Vector3(0.35f, 1.75f, 0), new Vector3(0.85f, 1.73f, 0) }, new[] { 0.14f, 0.12f }, 8), Vector3.zero, Vector3.zero, Vector3.one, "scarf_teal");
            var straw = G.Cone(0.09f, 0.25f, 6);
            foreach (float sx in new[] { -1f, 1f }) for (int k = 0; k < 3; k++) md.Add(straw, new Vector3(sx * 0.95f, 1.73f, (k - 1) * 0.06f), new Vector3(0, 0, sx * -90 + (k - 1) * 15), Vector3.one, "hay");
            for (int k = 0; k < 5; k++) md.Add(straw, new Vector3((k - 2) * 0.12f, 1.05f, 0), new Vector3(180, 0, (k - 2) * 8), Vector3.one, "hay");
            md.Add(G.Icosphere(3), new Vector3(0, 2.2f, 0), Vector3.zero, new Vector3(0.32f, 0.34f, 0.3f), "hay");
            var e = G.Icosphere(1);
            md.Add(e, new Vector3(-0.11f, 2.26f, -0.27f), Vector3.zero, new Vector3(0.05f, 0.06f, 0.03f), "ink", false);
            md.Add(e, new Vector3(0.11f, 2.26f, -0.27f), Vector3.zero, new Vector3(0.05f, 0.06f, 0.03f), "ink", false);
            md.Add(G.Tube(new[] { new Vector3(-0.12f, 2.12f, -0.28f), new Vector3(0, 2.07f, -0.3f), new Vector3(0.12f, 2.12f, -0.28f) }, new[] { 0.015f, 0.015f, 0.015f }, 4), Vector3.zero, Vector3.zero, Vector3.one, "ink", false);
            md.Add(G.Icosphere(1), new Vector3(-0.2f, 2.15f, -0.24f), Vector3.zero, new Vector3(0.06f, 0.04f, 0.02f), "cheek", false);
            md.Add(G.Icosphere(1), new Vector3(0.2f, 2.15f, -0.24f), Vector3.zero, new Vector3(0.06f, 0.04f, 0.02f), "cheek", false);
            md.Add(G.Cylinder(0.55f, 0.55f, 0.04f, 18), new Vector3(0, 2.45f, 0), Vector3.zero, Vector3.one, "hay");
            md.Add(G.Cone(0.3f, 0.45f, 14), new Vector3(0, 2.47f, 0), Vector3.zero, Vector3.one, "hay");
            md.Add(G.Torus(0.3f, 0.04f, 18, 5), new Vector3(0, 2.52f, 0), new Vector3(90, 0, 0), Vector3.one, "flower_red");
            md.Add(G.Icosphere(1), new Vector3(0.28f, 2.55f, -0.1f), Vector3.zero, Vector3.one * 0.08f, "flower_yellow", false);
            var go = md.Build("Scarecrow", PropM);
            var b = go.AddComponent<BoxCollider>(); b.center = new Vector3(0, 1.2f, 0); b.size = new Vector3(0.5f, 2.4f, 0.5f);
            Save(go, "Props/Scarecrow");
        }

        static void Wheelbarrow()
        {
            var md = new WWModel { palette = Static };
            md.Add(G.Lathe(new[] { new Vector2(0, 0), new Vector2(0.45f, 0), new Vector2(0.45f, 0), new Vector2(0.62f, 0.4f), new Vector2(0.62f, 0.4f), new Vector2(0.56f, 0.4f), new Vector2(0.56f, 0.4f), new Vector2(0.4f, 0.06f) }, 4), new Vector3(0, 0.45f, 0), new Vector3(0, 45, 0), new Vector3(0.9f, 1, 1.25f), "roof_green");
            md.Add(G.Blob(3, 2, 0.2f, 2f), new Vector3(0, 0.82f, 0), Vector3.zero, new Vector3(0.42f, 0.16f, 0.6f), "soil");
            md.Add(G.Torus(0.22f, 0.06f, 18, 6), new Vector3(0, 0.25f, -0.85f), new Vector3(0, 90, 0), Vector3.one, "ink");
            md.Add(G.Cylinder(0.16f, 0.16f, 0.1f, 14), new Vector3(-0.05f, 0.25f, -0.85f), new Vector3(0, 0, -90), Vector3.one, "metal");
            foreach (float sx in new[] { -1f, 1f })
            {
                md.Add(G.Tube(new[] { new Vector3(sx * 0.12f, 0.25f, -0.85f), new Vector3(sx * 0.3f, 0.45f, 0), new Vector3(sx * 0.35f, 0.6f, 0.95f) }, new[] { 0.035f, 0.035f, 0.035f }, 6), Vector3.zero, Vector3.zero, Vector3.one, "wood_dark");
                md.Add(G.Box(new Vector3(0.05f, 0.45f, 0.05f)), new Vector3(sx * 0.28f, 0.22f, 0.45f), Vector3.zero, Vector3.one, "wood_dark");
            }
            Save(md.Build("Wheelbarrow", PropM, ColliderKind.Box), "Props/Wheelbarrow");
        }

        static void Fountain()
        {
            var md = new WWModel { palette = Static };
            md.Add(G.Lathe(new[] { new Vector2(0, 0), new Vector2(3.2f, 0), new Vector2(3.2f, 0), new Vector2(3.25f, 0.6f), new Vector2(3.0f, 0.75f), new Vector2(2.8f, 0.65f), new Vector2(2.8f, 0.65f), new Vector2(2.8f, 0.2f), new Vector2(2.8f, 0.2f), new Vector2(0, 0.2f) }, 36), Vector3.zero, Vector3.zero, Vector3.one, "stone_warm");
            md.Add(G.Lathe(new[] { new Vector2(0, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.35f, 0.8f), new Vector2(0.3f, 1.6f), new Vector2(1.3f, 1.75f), new Vector2(1.35f, 1.95f), new Vector2(1.35f, 1.95f), new Vector2(1.15f, 1.95f), new Vector2(1.15f, 1.95f), new Vector2(0, 1.85f) }, 28), Vector3.zero, Vector3.zero, Vector3.one, "stone");
            md.Add(G.Lathe(new[] { new Vector2(0, 1.9f), new Vector2(0.18f, 1.9f), new Vector2(0.15f, 2.5f), new Vector2(0.6f, 2.6f), new Vector2(0.62f, 2.75f), new Vector2(0.62f, 2.75f), new Vector2(0, 2.7f) }, 20), Vector3.zero, Vector3.zero, Vector3.one, "stone_warm");
            md.Add(G.Icosphere(2), new Vector3(0, 2.95f, 0), Vector3.zero, new Vector3(0.22f, 0.3f, 0.22f), "chest_gold");
            md.AddMat(G.Disc(2.85f, 36), new Vector3(0, 0.55f, 0), Vector3.zero, Vector3.one, WWMat.Get("M_Water"));
            md.AddMat(G.Disc(1.2f, 24), new Vector3(0, 1.9f, 0), Vector3.zero, Vector3.one, WWMat.Get("M_Water"));
            var go = md.Build("Fountain", PropM);
            var cc = go.AddComponent<CapsuleCollider>(); cc.center = new Vector3(0, 0.6f, 0); cc.radius = 3.2f; cc.height = 1.2f;
            var cc2 = go.AddComponent<CapsuleCollider>(); cc2.center = new Vector3(0, 1.5f, 0); cc2.radius = 0.6f; cc2.height = 3f;
            // water spray
            var ps = new GameObject("Spray"); ps.transform.SetParent(go.transform, false); ps.transform.localPosition = new Vector3(0, 3.1f, 0);
            var p = ps.AddComponent<ParticleSystem>();
            var main = p.main; main.startLifetime = 1.1f; main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 2.4f); main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f); main.gravityModifier = 0.9f; main.maxParticles = 200; main.startColor = new Color(0.85f, 0.95f, 1f, 0.8f);
            var em = p.emission; em.rateOverTime = 70;
            var sh = p.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 30; sh.radius = 0.05f; sh.rotation = new Vector3(-90, 0, 0);
            var r = ps.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = WWMat.Get("M_P_Pollen"); r.shadowCastingMode = ShadowCastingMode.Off;
            Save(go, "Props/Fountain");
        }

        static void Hedge()
        {
            var md = new WWModel { palette = Plant };
            md.Add(G.RoundedBox(new Vector3(2.1f, 1.2f, 0.9f), 0.35f), new Vector3(0, 0.6f, 0), Vector3.zero, Vector3.one, "leaf_deep");
            for (int i = 0; i < 5; i++) md.Add(G.Blob(60 + i, 2, 0.18f, 2f), new Vector3(-0.8f + i * 0.4f, 1.05f + (i % 2) * 0.06f, 0), Vector3.zero, new Vector3(0.35f, 0.28f, 0.42f), i % 2 == 0 ? "leaf_green" : "leaf_deep");
            for (int i = 0; i < 4; i++) md.Add(G.Icosphere(1), new Vector3(-0.7f + i * 0.45f, 0.75f + (i % 2) * 0.25f, -0.46f), Vector3.zero, Vector3.one * 0.07f, i % 2 == 0 ? "flower_pink" : "white", false);
            var go = md.Build("Hedge_Segment", PropM, ColliderKind.Box);
            Save(go, "Props/Hedge_Segment");
        }

        static void Picnic()
        {
            var md = new WWModel { palette = Static };
            for (int x = 0; x < 6; x++) for (int z = 0; z < 6; z++)
                    md.Add(G.Box(new Vector3(0.4f, 0.02f, 0.4f)), new Vector3(-1f + x * 0.4f, 0.02f, -1f + z * 0.4f), Vector3.zero, Vector3.one, (x + z) % 2 == 0 ? "flower_red" : "cream", false);
            md.Add(G.Lathe(new[] { new Vector2(0, 0), new Vector2(0.25f, 0), new Vector2(0.25f, 0), new Vector2(0.3f, 0.28f), new Vector2(0.3f, 0.28f), new Vector2(0, 0.26f) }, 14), new Vector3(0.6f, 0.03f, 0.5f), Vector3.zero, new Vector3(1.3f, 1, 1), "hay");
            md.Add(G.Torus(0.3f, 0.025f, 16, 4, 180f), new Vector3(0.6f, 0.3f, 0.5f), Vector3.zero, Vector3.one, "hay");
            for (int i = 0; i < 4; i++) md.Add(G.Icosphere(1), new Vector3(0.5f + (i % 2) * 0.15f, 0.33f, 0.45f + (i / 2) * 0.12f), Vector3.zero, Vector3.one * 0.07f, i % 2 == 0 ? "flower_red" : "leaf_gold", false);
            md.Add(G.Lathe(new[] { new Vector2(0, 0), new Vector2(0.28f, 0), new Vector2(0.3f, 0.05f), new Vector2(0.3f, 0.05f), new Vector2(0.28f, 0.1f), new Vector2(0, 0.1f) }, 18), new Vector3(-0.4f, 0.03f, -0.3f), Vector3.zero, Vector3.one, "leaf_gold");
            md.Add(G.Blob(4, 2, 0.1f, 3f), new Vector3(-0.4f, 0.14f, -0.3f), Vector3.zero, new Vector3(0.25f, 0.04f, 0.25f), "flower_purple");
            Save(md.Build("Picnic_Blanket", PropM), "Props/Picnic_Blanket");
        }

        static void StandingStone()
        {
            // the blob's flattened base sits ~0.64 m below its centre, so the centre is at 0.7 to sit on the ground
            var md = new WWModel { palette = Static };
            md.Add(G.Blob(91, 3, 0.15f, 1.4f, 0.4f), new Vector3(0, 0.7f, 0), Vector3.zero, new Vector3(0.7f, 1.6f, 0.5f), "ruin_stone");
            md.Add(G.Blob(93, 2, 0.2f, 2f, 0.3f), new Vector3(0, 2.2f, 0), Vector3.zero, new Vector3(0.5f, 0.18f, 0.4f), "moss");
            md.AddMat(G.Torus(0.18f, 0.035f, 18, 5), new Vector3(0, 1.15f, -0.47f), Vector3.zero, Vector3.one, WWMat.Get("M_Glow_Purple"));
            md.AddMat(G.Box(new Vector3(0.04f, 0.4f, 0.04f)), new Vector3(0, 1.15f, -0.48f), Vector3.zero, Vector3.one, WWMat.Get("M_Glow_Purple"));
            var go = md.Build("Standing_Stone", AreaM);
            var b = go.AddComponent<CapsuleCollider>(); b.center = new Vector3(0, 1.1f, 0); b.radius = 0.55f; b.height = 2.2f;
            Save(go, "Landmarks/Standing_Stone");
        }

        static void Shrine()
        {
            var md = new WWModel { palette = Static };
            md.Add(G.Lathe(new[] { new Vector2(0, 0), new Vector2(1.5f, 0), new Vector2(1.5f, 0), new Vector2(1.25f, 0.25f), new Vector2(1.1f, 0.9f), new Vector2(1.15f, 1.05f), new Vector2(1.15f, 1.05f), new Vector2(0, 1.05f) }, 24), Vector3.zero, Vector3.zero, Vector3.one, "bark_purple");
            md.Add(G.Disc(1.05f, 24), new Vector3(0, 1.06f, 0), Vector3.zero, Vector3.one, "wood_light", false);
            for (int i = 0; i < 4; i++) md.Add(G.Torus(0.25f * (i + 1), 0.015f, 24, 3), new Vector3(0, 1.07f, 0), new Vector3(90, 0, 0), Vector3.one, "wood", false);
            for (int i = 0; i < 6; i++) { float a = i / 6f * 360f; md.Add(G.Tube(new[] { Vector3.zero, Quaternion.Euler(0, a, 0) * new Vector3(0, 0.1f, 1.7f), Quaternion.Euler(0, a, 0) * new Vector3(0, -0.2f, 2.4f) }, new[] { 0.3f, 0.18f, 0.06f }, 7), new Vector3(0, 0.4f, 0), Vector3.zero, Vector3.one, "bark_purple"); }
            var go = md.Build("Shrine_Stump", AreaM);
            var cc = go.AddComponent<CapsuleCollider>(); cc.center = new Vector3(0, 0.5f, 0); cc.radius = 1.3f; cc.height = 1.2f;
            var crystal = new WWModel { palette = Static };
            crystal.AddMat(G.Cone(0.35f, 0.7f, 6), Vector3.zero, Vector3.zero, Vector3.one, WWMat.Get("M_Glow_Purple"));
            crystal.AddMat(G.Cone(0.35f, 0.5f, 6), Vector3.zero, new Vector3(180, 0, 0), Vector3.one, WWMat.Get("M_Glow_Purple"));
            var cg = crystal.Build("Shrine_Crystal", AreaM); cg.transform.SetParent(go.transform, false); cg.transform.localPosition = new Vector3(0, 2.0f, 0);
            var pulse = cg.AddComponent<Wickwood.WWPulse>(); pulse.bobHeight = 0.25f; pulse.spin = 30f; pulse.speed = 1.2f;
            var l = new GameObject("CrystalGlow"); l.transform.SetParent(cg.transform, false);
            var li = l.AddComponent<Light>(); li.type = LightType.Point; li.color = new Color(0.72f, 0.5f, 1f); li.range = 9f; li.intensity = 2.5f; li.shadows = LightShadows.None;
            pulse.targetLight = li; pulse.lightMin = 1.6f; pulse.lightMax = 3f;
            var fx = WWAssets.LoadPrefab("VFX/VFX_Magic");
            if (fx) { var f = (GameObject)PrefabUtility.InstantiatePrefab(fx); f.transform.SetParent(go.transform, false); f.transform.localPosition = new Vector3(0, 1.1f, 0); }
            Save(go, "Landmarks/Shrine_Stump");
        }

        static void HangingPlant()
        {
            var root = new GameObject("Hanging_Plant");
            var sw = root.AddComponent<Wickwood.WWSway>(); sw.amplitude = new Vector3(3, 0, 3); sw.speed = 0.8f;
            var md = new WWModel { palette = Static };
            md.Add(G.Tube(new[] { Vector3.zero, new Vector3(0, -0.8f, 0), new Vector3(0, -1.6f, 0) }, new[] { 0.012f, 0.012f, 0.012f }, 4, false, false), Vector3.zero, Vector3.zero, Vector3.one, "rope");
            md.Add(G.Lathe(new[] { new Vector2(0, 0), new Vector2(0.15f, 0), new Vector2(0.15f, 0), new Vector2(0.22f, 0.25f), new Vector2(0.22f, 0.25f), new Vector2(0, 0.24f) }, 12), new Vector3(0, -1.85f, 0), Vector3.zero, Vector3.one, "terracotta");
            var leaf = G.Blob(5, 2, 0.15f, 2f);
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.PI * 2;
                Vector3 s = new Vector3(Mathf.Cos(a) * 0.2f, -1.6f, Mathf.Sin(a) * 0.2f);
                md.Add(G.Tube(G.Curve(new[] { s, s + new Vector3(Mathf.Cos(a) * 0.2f, 0.05f, Mathf.Sin(a) * 0.2f), s + new Vector3(Mathf.Cos(a) * 0.3f, -0.5f - (i % 3) * 0.2f, Mathf.Sin(a) * 0.3f) }, 3), G.Taper(7, 0.02f, 0.01f), 4, false, false), Vector3.zero, Vector3.zero, Vector3.one, "stem");
                for (int k = 0; k < 3; k++) md.Add(leaf, s + new Vector3(Mathf.Cos(a) * (0.25f + k * 0.03f), -0.1f - k * 0.25f - (i % 3) * 0.07f, Mathf.Sin(a) * (0.25f + k * 0.03f)), new Vector3(0, i * 40, 0), new Vector3(0.09f, 0.06f, 0.07f), k == 2 && i % 2 == 0 ? "flower_pink" : "leaf_green2");
            }
            var m = md.Build("Hanging_Plant_Model", PropM); m.transform.SetParent(root.transform, false);
            Save(root, "Props/Hanging_Plant");
        }

        static void PottingTable()
        {
            var md = new WWModel { palette = Static };
            md.Add(G.Box(new Vector3(2.4f, 0.08f, 0.9f), 0.02f), new Vector3(0, 0.95f, 0), Vector3.zero, Vector3.one, "wood_light");
            md.Add(G.Box(new Vector3(2.3f, 0.06f, 0.8f), 0.02f), new Vector3(0, 0.3f, 0), Vector3.zero, Vector3.one, "wood");
            for (int k = 0; k < 4; k++) md.Add(G.Box(new Vector3(0.08f, 0.95f, 0.08f)), new Vector3(k % 2 == 0 ? -1.1f : 1.1f, 0.47f, k < 2 ? -0.38f : 0.38f), Vector3.zero, Vector3.one, "wood_dark");
            var pot = G.Lathe(new[] { new Vector2(0, 0), new Vector2(0.09f, 0), new Vector2(0.09f, 0), new Vector2(0.12f, 0.16f), new Vector2(0.12f, 0.16f), new Vector2(0, 0.15f) }, 10);
            var sprout = G.Blob(2, 1, 0.2f, 2f);
            for (int i = 0; i < 8; i++)
            {
                float x = -0.95f + i * 0.27f;
                md.Add(pot, new Vector3(x, 0.99f, (i % 2) * 0.2f - 0.1f), Vector3.zero, Vector3.one, "terracotta");
                md.Add(sprout, new Vector3(x, 1.2f, (i % 2) * 0.2f - 0.1f), new Vector3(0, i * 50, 0), new Vector3(0.1f, 0.09f, 0.1f), i % 3 == 0 ? "flower_pink" : "leaf_green2");
                md.Add(pot, new Vector3(x + 0.1f, 0.34f, 0.15f), Vector3.zero, Vector3.one * 0.9f, "terracotta_dk");
            }
            md.Add(G.Lathe(new[] { new Vector2(0, 0), new Vector2(0.15f, 0), new Vector2(0.15f, 0), new Vector2(0.15f, 0.28f), new Vector2(0.15f, 0.28f), new Vector2(0, 0.3f) }, 12), new Vector3(0.7f, 0.34f, -0.2f), Vector3.zero, Vector3.one, "roof_green");
            Save(md.Build("Potting_Table", PropM, ColliderKind.Box), "Props/Potting_Table");
        }

        static void Pedestal()
        {
            var md = new WWModel { palette = Static };
            md.Add(G.Lathe(new[] { new Vector2(0, 0), new Vector2(0.6f, 0), new Vector2(0.6f, 0), new Vector2(0.6f, 0.15f), new Vector2(0.35f, 0.25f), new Vector2(0.28f, 0.9f), new Vector2(0.5f, 1.0f), new Vector2(0.5f, 1.08f), new Vector2(0.5f, 1.08f), new Vector2(0, 1.08f) }, 20), Vector3.zero, Vector3.zero, Vector3.one, "stone_warm");
            var go = md.Build("Seed_Pedestal", PropM, ColliderKind.Capsule);
            var seed = new WWModel { palette = Static };
            seed.AddMat(G.Icosphere(3), Vector3.zero, Vector3.zero, new Vector3(0.18f, 0.24f, 0.18f), WWMat.Get("M_Glow_Gold"));
            seed.Add(G.Blob(3, 1, 0.1f, 2f), new Vector3(0.05f, 0.26f, 0), new Vector3(0, 0, -30), new Vector3(0.12f, 0.03f, 0.07f), "leaf_green2");
            var sg = seed.Build("Sunseed", PropM); sg.transform.SetParent(go.transform, false); sg.transform.localPosition = new Vector3(0, 1.45f, 0);
            var pulse = sg.AddComponent<Wickwood.WWPulse>(); pulse.bobHeight = 0.15f; pulse.spin = 40f;
            var l = new GameObject("SeedGlow"); l.transform.SetParent(sg.transform, false);
            var li = l.AddComponent<Light>(); li.type = LightType.Point; li.color = new Color(1f, 0.8f, 0.4f); li.range = 5f; li.intensity = 2f; li.shadows = LightShadows.None;
            pulse.targetLight = li; pulse.lightMin = 1.4f; pulse.lightMax = 2.6f;
            Save(go, "Props/Seed_Pedestal");
        }

        static void Save(GameObject go, string rel) => WWAssets.SavePrefab(go, WWPaths.Prefabs + "/" + rel + ".prefab");

        static GameObject TravelArch(Transform parent, Vector2 p, float faceYaw, string sign, string scene, string spawn)
        {
            var a = Place("Props/Travel_Arch", parent, p.x, p.y, faceYaw, 1f, -0.05f, "Travel_" + scene);
            if (a == null) return null;
            a.transform.Find("SignText").GetComponent<TextMeshPro>().text = sign;
            var it = a.GetComponent<Wickwood.WWInteractable>(); it.targetScene = scene; it.targetSpawn = spawn; it.prompt = "Go to " + sign;
            return a;
        }

        // =====================================================================================  MAIN MENU
        public static void BuildMainMenu()
        {
            var s = NewScene(out var env);
            Lighting(Mood.Golden);
            Ground = (x, z) => 0f;
            var r = new System.Random(3);
            float R() => (float)r.NextDouble();
            // ground island (big enough that fog hides the edge)
            var md = new WWModel { palette = Static };
            // mossy felt ground, same wool texture as the game's meadows
            var groundMat = WWMat.MakeS("M_Felt_Ground", Color.white, AssetDatabase.LoadAssetAtPath<Texture2D>(WWPaths.Tex + "/T_Ground_Grass.png"), new Vector2(1f / 9f, 1f / 9f));
            WWMat.Felt(groundMat, 0.6f, 0f, 0.7f, 22f, 0.08f, 0.25f);
            md.AddMat(G.Box(new Vector3(140f, 1f, 140f)), new Vector3(0, -0.5f, 0), Vector3.zero, Vector3.one, groundMat);
            md.Add(G.Disc(6.5f, 40), new Vector3(0, 0.01f, 0), Vector3.zero, Vector3.one, "bridge_wood", false);
            for (int i = 0; i < 3; i++) md.Add(G.Box(new Vector3(2.6f, 0.02f, 18f)), new Vector3(0, 0.012f, -12 - i * 0.01f), new Vector3(0, i * 60, 0), Vector3.one, "bridge_wood", false);
            var ground = md.Build("Menu_Ground", AreaM, ColliderKind.Mesh); ground.transform.SetParent(env.Find("Terrain"), false);
            Place("Landmarks/Big_Sun", env.Find("Landmarks"), 0, 0, 200);
            Place("Buildings/Menders_Home", env.Find("Buildings"), -9, 9, 150);
            Place("Landmarks/Threadwell", env.Find("Landmarks"), 8, 6, -30);
            string[] trees = { "Tree_Twisted_Lantern", "Tree_Twisted_Pink", "Tree_Blossom_A", "Tree_Twisted_Mint", "Tree_Round_B", "Tree_Twisted_Peach", "Tree_Twisted_Lavender", "Tree_Twisted_Gold", "Tree_Blossom_B" };
            for (int i = 0; i < 30; i++) { float a = i / 30f * Mathf.PI * 2 + R() * 0.2f, d = 21 + R() * 16; Place("Vegetation/" + trees[i % trees.Length], env.Find("Vegetation"), Mathf.Cos(a) * d, Mathf.Sin(a) * d, R() * 360, 1f + R() * 0.4f); }
            string[] fl = { "Flower_Daisy_White", "Flower_Tulip_Red", "Flower_Cluster_Pink", "Flower_Tulip_Yellow", "Flower_Daisy_Pink", "Flower_Cluster_Blue", "Flower_Tulip_Purple" };
            for (int i = 0; i < 70; i++) { float a = R() * Mathf.PI * 2, d = 2.2f + R() * 11; Place("Vegetation/" + fl[i % fl.Length], env.Find("Vegetation"), Mathf.Cos(a) * d, Mathf.Sin(a) * d, R() * 360, 1.3f + R() * 0.5f); }
            for (int i = 0; i < 8; i++) { float a = i / 8f * Mathf.PI * 2; Place("Props/Lantern_Post", env.Find("Decorations"), Mathf.Cos(a) * 7.5f, Mathf.Sin(a) * 7.5f, 0); }
            Place("Vegetation/Mushroom_Giant_Red", env.Find("Vegetation"), 9, -16, 30, 1.1f);
            Place("Vegetation/Mushroom_Giant_Purple_Glow", env.Find("Vegetation"), -10, -16, 0, 0.9f);
            Place("Vegetation/Flower_Giant_Pink", env.Find("Vegetation"), 9, -1, 0, 1f);
            Place("Vegetation/Flower_Giant_Daisy", env.Find("Vegetation"), -9.5f, -1, 0, 1.1f);
            Place("Landmarks/Beehive", env.Find("Landmarks"), 4, 11, 180, 0.9f);
            WWFeltDetails.FriendsGroup(env.Find("Props"), new Vector3(-4.2f, 0f, 9.6f), 205f, false);
            for (int i = 0; i < 40; i++) { float a = R() * Mathf.PI * 2, d = 7 + R() * 9; Place("Felt/Leaves_Fallen_" + "ABCD"[i % 4], env.Find("Decorations"), Mathf.Cos(a) * d, Mathf.Sin(a) * d, R() * 360, 1.2f); }
            for (int i = 0; i < 10; i++) { float a = R() * Mathf.PI * 2, d = 8 + R() * 8; Place("Felt/Mossy_Stone_" + (i % 2 == 0 ? "A" : "B"), env.Find("Decorations"), Mathf.Cos(a) * d, Mathf.Sin(a) * d, R() * 360, 1f + R()); }
            Fx("VFX_Fireflies_Warm", Vector3.zero); Fx("VFX_Pollen", Vector3.zero, 0.5f);
            Butterflies(Vector2.zero, 16f, 10, r);
            Finish(env);
            // camera
            var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera"; camGo.transform.SetParent(GameObject.Find("Gameplay").transform, false);
            var cam = camGo.AddComponent<Camera>(); cam.fieldOfView = 45; cam.farClipPlane = 500; camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            var orbit = camGo.AddComponent<Wickwood.WWMenuCamera>(); orbit.center = new Vector3(0, 3.4f, 0); orbit.radius = 14f; orbit.height = 3.4f; orbit.speed = 3f;
            camGo.transform.position = new Vector3(-6, 6.8f, -16); camGo.transform.LookAt(new Vector3(0, 3.6f, 0));
            var sys = new GameObject("Systems"); sys.transform.SetParent(GameObject.Find("Gameplay").transform, false); sys.AddComponent<Wickwood.WWInput>();
            BuildMenuUI();
            Save(s, "MainMenu");
        }

        // ---- UI helpers (cream rounded panels, plum ink)
        static readonly Color Cream = new Color(0.995f, 0.97f, 0.92f, 0.96f), Ink = new Color(0.30f, 0.20f, 0.24f), Plum = new Color(0.58f, 0.30f, 0.46f);
        static Sprite Rounded => AssetDatabase.LoadAssetAtPath<Sprite>(WWPaths.Tex + "/UI_Rounded.png");
        static Sprite Circle => AssetDatabase.LoadAssetAtPath<Sprite>(WWPaths.Tex + "/UI_Circle.png");

        static RectTransform Rect(Transform p, string n, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(n, typeof(RectTransform)); var rt = go.GetComponent<RectTransform>();
            rt.SetParent(p, false); rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = pos; rt.sizeDelta = size; return rt;
        }
        static TextMeshProUGUI Label(Transform p, string txt, float size, Color c, Vector2 pos, Vector2 sz, FontStyles st = FontStyles.Normal, TextAlignmentOptions al = TextAlignmentOptions.Center)
        {
            var rt = Rect(p, "Text", new Vector2(0.5f, 0.5f), pos, sz);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>(); t.text = txt; t.fontSize = size; t.color = c; t.fontStyle = st; t.alignment = al; t.raycastTarget = false; return t;
        }
        static Image Card(Transform p, string n, Vector2 anchor, Vector2 pos, Vector2 size, Color c)
        {
            var rt = Rect(p, n, anchor, pos, size); var img = rt.gameObject.AddComponent<Image>(); img.sprite = Rounded; img.type = Image.Type.Sliced; img.color = c;
            var sh = rt.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0.25f, 0.12f, 0.2f, 0.2f); sh.effectDistance = new Vector2(0, -5); return img;
        }
        public static Button MenuButton(Transform p, string label, Vector2 pos, Vector2 size, UnityAction action, float fontSize = 40)
        {
            var img = Card(p, "Button_" + label.Replace(" ", ""), new Vector2(0.5f, 0.5f), pos, size, Color.white);
            var b = img.gameObject.AddComponent<Button>(); b.targetGraphic = img;
            var cb = b.colors; cb.normalColor = Cream; cb.highlightedColor = new Color(1f, 0.88f, 0.62f); cb.selectedColor = new Color(1f, 0.85f, 0.55f); cb.pressedColor = new Color(0.95f, 0.72f, 0.45f); b.colors = cb;
            Label(img.transform, label, fontSize, Ink, Vector2.zero, size, FontStyles.Bold);
            if (action != null) UnityEventTools.AddPersistentListener(b.onClick, action);
            return b;
        }
        static Slider MakeSlider(Transform p, string label, Vector2 pos, float min, float max, float val)
        {
            Label(p, label, 30, Ink, pos + new Vector2(-170, 0), new Vector2(300, 50), FontStyles.Bold, TextAlignmentOptions.Left);
            var go = DefaultControls.CreateSlider(new DefaultControls.Resources()); go.transform.SetParent(p, false);
            var rt = go.GetComponent<RectTransform>(); rt.anchoredPosition = pos + new Vector2(150, 0); rt.sizeDelta = new Vector2(300, 30);
            var s = go.GetComponent<Slider>(); s.minValue = min; s.maxValue = max; s.value = val;
            foreach (var img in go.GetComponentsInChildren<Image>()) { img.sprite = img.name == "Handle" ? Circle : Rounded; img.type = img.name == "Handle" ? Image.Type.Simple : Image.Type.Sliced; img.color = img.name == "Background" ? new Color(0.86f, 0.8f, 0.74f) : img.name == "Fill" ? new Color(0.95f, 0.66f, 0.25f) : Plum; }
            var h = go.transform.Find("Handle Slide Area/Handle") as RectTransform; if (h) h.sizeDelta = new Vector2(44, 0);
            return s;
        }
        static Toggle MakeToggle(Transform p, string label, Vector2 pos, bool on)
        {
            var go = DefaultControls.CreateToggle(new DefaultControls.Resources()); go.transform.SetParent(p, false);
            var rt = go.GetComponent<RectTransform>(); rt.anchoredPosition = pos + new Vector2(-30, 0); rt.sizeDelta = new Vector2(520, 50);
            var bg = go.transform.Find("Background") as RectTransform; bg.sizeDelta = new Vector2(44, 44); bg.anchoredPosition = new Vector2(22, -22);
            var bgi = bg.GetComponent<Image>(); bgi.sprite = Rounded; bgi.type = Image.Type.Sliced; bgi.color = new Color(0.86f, 0.8f, 0.74f);
            var ck = bg.Find("Checkmark").GetComponent<Image>(); ck.sprite = Circle; ck.color = Plum; (ck.transform as RectTransform).sizeDelta = new Vector2(-14, -14);
            var old = go.transform.Find("Label"); if (old) Object.DestroyImmediate(old.gameObject);
            var t = Label(go.transform, label, 30, Ink, new Vector2(40, 0), new Vector2(420, 50), FontStyles.Bold, TextAlignmentOptions.Left);
            var trt = t.rectTransform; trt.anchorMin = new Vector2(0, 0.5f); trt.anchorMax = new Vector2(0, 0.5f); trt.pivot = new Vector2(0, 0.5f); trt.anchoredPosition = new Vector2(64, 0);
            var tg = go.GetComponent<Toggle>(); tg.isOn = on; return tg;
        }

        static void BuildMenuUI()
        {
            var ui = GameObject.Find("UI").transform;
            WWUI.BuildTitleUI(ui); return; // felt title screen (WWUIScreens.cs)
#pragma warning disable CS0162
            var cgo = new GameObject("Menu_Canvas", typeof(RectTransform)); cgo.transform.SetParent(ui, false);
            var c = cgo.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = cgo.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.6f;
            cgo.AddComponent<GraphicRaycaster>();
            var menu = cgo.AddComponent<Wickwood.WWMainMenu>();
            // title
            var title = Label(cgo.transform, "WICKWOOD", 150, new Color(1f, 0.97f, 0.9f), new Vector2(-420, 330), new Vector2(1000, 180), FontStyles.Bold);
            title.textWrappingMode = TextWrappingModes.NoWrap; title.enableAutoSizing = true; title.fontSizeMin = 60; title.fontSizeMax = 150;
            // soft plum outline + drop shadow so the title reads over any background (like stitched felt lettering)
            string tmPath = WWPaths.Mats + "/TMP_Title_Felt.mat";
            var tm = AssetDatabase.LoadAssetAtPath<Material>(tmPath);
            if (tm == null) { tm = new Material(title.fontSharedMaterial); AssetDatabase.CreateAsset(tm, tmPath); }
            tm.shader = title.fontSharedMaterial.shader; tm.SetTexture("_MainTex", title.fontSharedMaterial.GetTexture("_MainTex"));
            tm.SetFloat("_OutlineWidth", 0.14f); tm.SetColor("_OutlineColor", new Color(0.36f, 0.20f, 0.24f));
            tm.EnableKeyword("UNDERLAY_ON"); tm.SetColor("_UnderlayColor", new Color(0.25f, 0.12f, 0.16f, 0.55f));
            tm.SetFloat("_UnderlayOffsetX", 0.4f); tm.SetFloat("_UnderlayOffsetY", -0.7f); tm.SetFloat("_UnderlayDilate", 0.2f); tm.SetFloat("_UnderlaySoftness", 0.5f);
            EditorUtility.SetDirty(tm);
            title.fontSharedMaterial = tm;
            var sub = Label(cgo.transform, "A cosy garden adventure", 46, new Color(1f, 0.95f, 0.85f), new Vector2(-420, 215), new Vector2(1000, 70), FontStyles.Italic);
            sub.fontSharedMaterial = tm; sub.fontStyle = FontStyles.Italic | FontStyles.Bold;
            var veil = Rect(cgo.transform, "LeftVeil", new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(1500, 1300));
            veil.pivot = new Vector2(0, 0.5f); veil.anchoredPosition = new Vector2(-300, 0);
            var vimg = veil.gameObject.AddComponent<Image>(); vimg.sprite = Circle; vimg.color = new Color(0.35f, 0.16f, 0.24f, 0.32f); vimg.raycastTarget = false;
            veil.SetAsFirstSibling();
            // main panel
            var main = Rect(cgo.transform, "MainPanel", new Vector2(0.5f, 0.5f), new Vector2(-420, -110), new Vector2(520, 520));
            var play = MenuButton(main, "Play", new Vector2(0, 180), new Vector2(440, 100), menu.Play, 48);
            MenuButton(main, "Settings", new Vector2(0, 60), new Vector2(440, 90), menu.OpenSettings);
            MenuButton(main, "Credits", new Vector2(0, -50), new Vector2(440, 90), menu.OpenCredits);
            MenuButton(main, "Quit", new Vector2(0, -160), new Vector2(440, 90), menu.Quit);
            // settings
            var set = Card(cgo.transform, "SettingsPanel", new Vector2(0.5f, 0.5f), new Vector2(-380, -60), new Vector2(760, 720), Cream);
            Label(set.transform, "Settings", 56, Ink, new Vector2(0, 290), new Vector2(600, 80), FontStyles.Bold);
            menu.volume = MakeSlider(set.transform, "Volume", new Vector2(0, 190), 0, 1, 0.8f);
            menu.sensitivity = MakeSlider(set.transform, "Camera speed", new Vector2(0, 110), 0.3f, 2f, 1f);
            menu.invertY = MakeToggle(set.transform, "Invert camera up / down", new Vector2(0, 30), false);
            menu.touchControls = MakeToggle(set.transform, "Always show touch controls", new Vector2(0, -50), false);
            menu.beautiful = MakeToggle(set.transform, "Beautiful graphics (off = faster)", new Vector2(0, -130), true);
            var back1 = MenuButton(set.transform, "Back", new Vector2(0, -260), new Vector2(300, 84), menu.Back);
            // credits
            var cr = Card(cgo.transform, "CreditsPanel", new Vector2(0.5f, 0.5f), new Vector2(-380, -60), new Vector2(760, 720), Cream);
            Label(cr.transform, "Credits", 56, Ink, new Vector2(0, 290), new Vector2(600, 80), FontStyles.Bold);
            Label(cr.transform, "<b>Wickwood</b>\nA university capstone project\n\n<b>Team</b>\n(add your names here)\n\n<b>Made with</b>\nUnity 6.3 LTS, URP & Cinemachine\nWorld built with the Wickwood toolkit\n\nThank you for playing!", 32, Ink, new Vector2(0, 0), new Vector2(680, 460));
            var back2 = MenuButton(cr.transform, "Back", new Vector2(0, -260), new Vector2(300, 84), menu.Back);
            Label(cgo.transform, "Capstone build  •  v0.5", 22, new Color(1f, 0.95f, 0.88f, 0.85f), new Vector2(760, -500), new Vector2(400, 40), FontStyles.Normal, TextAlignmentOptions.Right);
            menu.mainPanel = main.gameObject; menu.settingsPanel = set.gameObject; menu.creditsPanel = cr.gameObject;
            menu.firstMain = play; menu.firstSettings = menu.volume; menu.firstCredits = back2;
            set.gameObject.SetActive(false); cr.gameObject.SetActive(false);
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)); es.transform.SetParent(ui, false);
            es.GetComponent<EventSystem>().firstSelectedGameObject = play.gameObject;
        }

        // =====================================================================================  GARDEN
        public static void BuildGarden()
        {
            var s = NewScene(out var env);
            Lighting(Mood.Golden);
            var r = new System.Random(11); float R() => (float)r.NextDouble();
            var paths = new List<Vector3[]> {
                G.Curve(new[] { new Vector3(0, 0, -48), new Vector3(0, 0, -30), new Vector3(0, 0, -8) }, 6),
                G.Curve(new[] { new Vector3(0, 0, 8), new Vector3(1, 0, 22), new Vector3(0, 0, 34) }, 6),
                G.Curve(new[] { new Vector3(-34, 0, 0), new Vector3(-8, 0, 0) }, 4),
                G.Curve(new[] { new Vector3(8, 0, 0), new Vector3(34, 0, 0) }, 4) };
            var ring = new Vector3[41]; for (int i = 0; i <= 40; i++) { float a = i / 40f * Mathf.PI * 2; ring[i] = new Vector3(Mathf.Cos(a) * 14f, 0, Mathf.Sin(a) * 14f); }
            paths.Add(ring);
            var t = AreaTerrain("Garden", 120f, (x, z) =>
            {
                float d = new Vector2(x, z).magnitude;
                return 2f + (Mathf.PerlinNoise(x * 0.05f + 3, z * 0.05f + 9) - 0.5f) * 0.5f + Mathf.SmoothStep(0, 1, Mathf.InverseLerp(40f, 58f, d)) * (6f + 8f * Mathf.PerlinNoise(x * 0.04f, z * 0.04f));
            }, (x, z) =>
            {
                float pd = PD(paths, x, z), wob = (Mathf.PerlinNoise(x * 0.4f, z * 0.4f) - 0.5f) * 0.4f;
                float dirt = Soft(pd, 1.2f + wob, 1.9f + wob);
                float plaza = Soft(new Vector2(x, z).magnitude, 5.5f, 6.5f);
                float stone = Soft(new Vector2(x, z).magnitude, 4.2f, 4.8f);
                float soil = 0;
                if (x < -8 && x > -32 && z > 8 && z < 30) { float row = Mathf.Repeat(z - 8f, 3.2f); soil = row < 1.6f ? 1 : 0; }
                if (x > 10 && x < 30 && z > 8 && z < 28) soil = Mathf.Max(soil, 0.85f * Mathf.SmoothStep(0.3f, 0.6f, Mathf.PerlinNoise(x * 0.3f, z * 0.3f)));
                if (x < -10 && x > -30 && z < -8 && z > -26) soil = Mathf.Max(soil, 0.6f);
                float g = Mathf.PerlinNoise(x * 0.07f, z * 0.07f);
                float rest = 1 - Mathf.Max(Mathf.Max(dirt, plaza), Mathf.Max(soil, stone));
                return new[] { (1 - g) * rest, g * rest * 0.8f, Mathf.Max(dirt, plaza) * (1 - stone), soil * (1 - stone), stone, 0f };
            }, 0.06f, 0.012f);
            Transform veg = env.Find("Vegetation"), props = env.Find("Props"), deco = env.Find("Decorations"), land = env.Find("Landmarks");
            // centre: fountain + hedge ring
            var fountain = Place("Props/Fountain", land, 0, 0, 0, 1f, -0.05f);
            for (int i = 0; i < 28; i++)
            {
                float a = (i + 0.5f) / 28f * Mathf.PI * 2; float x = Mathf.Cos(a) * 9.5f, z = Mathf.Sin(a) * 9.5f;
                if (PD(paths, x, z) < 2.4f) continue;
                Place("Props/Hedge_Segment", deco, x, z, -a * Mathf.Rad2Deg + 90f, 1f, -0.05f);
            }
            for (int i = 0; i < 4; i++) { float a = (i * 90 + 45) * Mathf.Deg2Rad; Place("Props/Bench", props, Mathf.Cos(a) * 6.8f, Mathf.Sin(a) * 6.8f, Face(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 6.8f, Vector2.zero)); }
            for (int i = 0; i < 8; i++) { float a = (i * 45 + 22.5f) * Mathf.Deg2Rad; Place("Props/Lantern_Post", deco, Mathf.Cos(a) * 11.6f, Mathf.Sin(a) * 11.6f, 0); }
            // rainbow flower beds (north-west)
            string[][] beds = { new[] { "Flower_Tulip_Red" }, new[] { "Flower_Cluster_Orange" }, new[] { "Flower_Tulip_Yellow" }, new[] { "Flower_Daisy_White" }, new[] { "Flower_Daisy_Pink", "Flower_Cluster_Pink" }, new[] { "Flower_Tulip_Purple" }, new[] { "Flower_Cluster_Blue" } };
            for (int b = 0; b < 7; b++)
                for (int k = 0; k < 22; k++)
                {
                    float x = -31f + k * 1.05f + R() * 0.3f, z = 8.8f + b * 3.2f + (R() - 0.5f) * 0.6f;
                    Place("Vegetation/" + beds[b][k % beds[b].Length], veg, x, z, R() * 360, 1.5f + R() * 0.4f);
                }
            for (int b = 0; b < 8; b++) Place("Props/Fence_Segment", deco, -33f, 9f + b * 2.6f, 90f, 1.3f, -0.05f);
            // pumpkin patch + scarecrow (north-east)
            var scare = Place("Props/Scarecrow", props, 20, 18, 200);
            for (int i = 0; i < 40; i++) { float x = 11 + R() * 18, z = 9 + R() * 18; if (Vector2.Distance(new Vector2(x, z), new Vector2(20, 18)) < 1.6f) continue; Place(R() < 0.7f ? "Props/Pumpkin" : "Props/Pumpkin_Gold", veg, x, z, R() * 360, 0.6f + R() * 1.3f, -0.05f); }
            var big = Place("Props/Pumpkin", veg, 25.5f, 12.5f, 30, 3.2f, -0.2f, "Giant_Pumpkin");
            Place("Props/Wheelbarrow", props, 13f, 24f, 120);
            for (int b = 0; b < 10; b++) Place("Props/Fence_Segment", deco, 10f + b * 2.1f, 29.5f, 0f, 1f, -0.05f);
            // vegetable garden (south-west)
            for (int x = 0; x < 3; x++) for (int z = 0; z < 4; z++) Place(z % 2 == 0 ? "Props/Planter_Tomato" : "Props/Planter_Flowers", props, -26f + x * 6.5f, -24f + z * 4.2f, 0);
            Place("Props/Potting_Table", props, -29f, -6f, 90);
            var hive = Place("Landmarks/Beehive", land, -12f, -30f, 20);
            // picnic meadow (south-east) with giant flowers
            var picnic = Place("Props/Picnic_Blanket", props, 20, -16, 25);
            string[] giants = { "Flower_Giant_Daisy", "Flower_Giant_Pink", "Flower_Giant_Lilac", "Mushroom_Giant_Red", "Glow_Plant_Gold" };
            for (int i = 0; i < 16; i++) { float x = 11 + R() * 22, z = -30 + R() * 22; if (Vector2.Distance(new Vector2(x, z), new Vector2(20, -16)) < 3.5f || PD(paths, x, z) < 2.5f) continue; Place("Vegetation/" + giants[i % giants.Length], veg, x, z, R() * 360, 0.9f + R() * 0.5f); }
            // flowers along the paths + border forest
            string[] fl = { "Flower_Daisy_White", "Flower_Tulip_Red", "Flower_Cluster_Pink", "Flower_Tulip_Yellow", "Flower_Daisy_Pink", "Flower_Cluster_Blue" };
            for (int i = 0, n = 0; i < 3000 && n < 200; i++) { float x = -40 + R() * 80, z = -48 + R() * 82; float pd = PD(paths, x, z); if (pd < 1.9f || pd > 3f || new Vector2(x, z).magnitude < 10.5f) continue; Place("Vegetation/" + fl[r.Next(fl.Length)], veg, x, z, R() * 360, 1.2f + R() * 0.5f); n++; }
            string[] trees = { "Tree_Twisted_Pink", "Tree_Blossom_A", "Tree_Twisted_Peach", "Tree_Round_A", "Tree_Twisted_Mint", "Tree_Blossom_B", "Tree_Twisted_Gold", "Tree_Round_B", "Tree_Twisted_Lavender", "Tree_Twisted_Lantern" };
            var pts = new List<Vector2>();
            for (int i = 0; i < 4000 && pts.Count < 170; i++)
            {
                float a = R() * Mathf.PI * 2, d = 36 + R() * 22; float x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d;
                if (PD(paths, x, z) < 3.5f || Mathf.Abs(x) > 58 || Mathf.Abs(z) > 58) continue;
                bool ok = true; foreach (var q in pts) if ((q - new Vector2(x, z)).sqrMagnitude < 25) { ok = false; break; }
                if (!ok) continue; pts.Add(new Vector2(x, z));
                Place("Vegetation/" + trees[r.Next(trees.Length)], veg, x, z, R() * 360, 1.1f + R() * 0.5f, -0.1f);
            }
            for (int i = 0; i < 60; i++) { float a = R() * Mathf.PI * 2, d = 30 + R() * 10; float x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d; if (PD(paths, x, z) < 3f) continue; Place("Vegetation/" + (i % 3 == 0 ? "Bush_Flowering" : i % 3 == 1 ? "Bush_Pink" : "Bush_A"), veg, x, z, R() * 360, 1f + R() * 0.6f); }
            for (int i = 0, n = 0; i < 3000 && n < 120; i++) { float x = -45 + R() * 90, z = -45 + R() * 90; if (PD(paths, x, z) < 1.4f || new Vector2(x, z).magnitude < 10f) continue; Place(R() < 0.8f ? "Felt/Leaves_Fallen_" + "ABCD"[r.Next(4)] : "Felt/Mossy_Stone_" + (R() < 0.5f ? "A" : "B"), deco, x, z, R() * 360, 1f + R() * 0.6f); n++; }
            WWFeltDetails.FriendsGroup(props, new Vector3(17.5f, Ground(17.5f, -18.6f), -18.6f), 40f, true);
            // exit back to the village + spawn
            TravelArch(props, new Vector2(0, -40f), 180f, "Threadwell Green", "Village_Main", "GardenGate");
            Spawn("FromVillage", new Vector3(0, Ground(0, -36f), -36f), 0f);
            // life
            Fx("VFX_Pollen", new Vector3(0, Ground(0, 0), 0)); Fx("VFX_Fireflies_Warm", new Vector3(0, Ground(0, 0), 0));
            Butterflies(new Vector2(-20, 18), 18, 10, r); Butterflies(new Vector2(20, -16), 16, 8, r); Butterflies(Vector2.zero, 14, 6, r);
            if (hive) for (int i = 0; i < 5; i++) { var bee = (GameObject)PrefabUtility.InstantiatePrefab(WWAssets.LoadPrefab("Landmarks/Bee"), GameObject.Find("VFX").transform); bee.transform.position = hive.transform.position + Vector3.up * 1.5f; var o = bee.AddComponent<Wickwood.WWOrbiter>(); o.center = hive.transform.position; }
            // areas + interactions
            Zone("The Sunny Gardens", Vector3.zero, 60f, "Flowers as far as you can see", 0);
            Zone("Rainbow Beds", new Vector3(-20, 0, 19), 12f, "Every colour of the rainbow");
            Zone("Pumpkin Patch", new Vector3(20, 0, 18), 11f, "Some of these are HUGE!");
            Zone("Vegetable Garden", new Vector3(-20, 0, -18), 11f, "Tomatoes, beans and sunny snacks");
            Zone("Picnic Meadow", new Vector3(20, 0, -18), 11f, "The perfect spot for lunch");
            Zone("Wishing Fountain", Vector3.zero, 6.5f, "Sparkly water from deep underground", 2);
            Interact("Fountain", new Vector3(0, Ground(0, -4), -4f), "Toss a coin", "Plop! The fountain sparkles. A wish has been made!", Wickwood.WWInteractable.Kind.Bounce, fountain ? fountain.transform : null, 2.6f);
            if (scare) Interact("Scarecrow", scare.transform.position + new Vector3(0, 0, -1.4f), "Say hello", "\"Hello there! I'm Barnaby. I keep the crows away... mostly.\"", Wickwood.WWInteractable.Kind.Bounce, scare.transform, 2.4f);
            if (big) Interact("GiantPumpkin", big.transform.position + new Vector3(-1.6f, 0, -1.6f), "Knock knock", "Thunk thunk! That's the biggest pumpkin in all of Wickwood!", Wickwood.WWInteractable.Kind.Bounce, big.transform, 3f);
            if (picnic) Interact("Picnic", picnic.transform.position, "Have a snack", "Yum! Berry pie and honey sandwiches. Thank you, Fen!", Wickwood.WWInteractable.Kind.Message, null, 2.4f);
            Finish(env);
            Player(new Vector3(0, Ground(0, -36f), -36f), 0f);
            Save(s, "Garden_Area");
        }

        // =====================================================================================  GREENHOUSE
        static Mesh HalfTube(float radius, float length, int seg)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int side = 0; side < 2; side++)
            {
                int b = v.Count;
                for (int i = 0; i <= seg; i++)
                {
                    float a = i / (float)seg * Mathf.PI; Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                    foreach (float z in new[] { -length * 0.5f, length * 0.5f }) { v.Add(d * radius + new Vector3(0, 0, z)); n.Add(side == 0 ? d : -d); uv.Add(new Vector2(i / (float)seg, z)); }
                }
                for (int i = 0; i < seg; i++)
                {
                    int A = b + i * 2, B = A + 1, C = A + 2, D = A + 3;
                    if (side == 0) t.AddRange(new[] { A, C, B, B, C, D }); else t.AddRange(new[] { A, B, C, B, D, C });
                }
            }
            var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); G.FixWinding(m); m.RecalculateBounds(); return m;
        }

        static Mesh HalfDisc(float radius, int seg)
        {
            var v = new List<Vector3> { Vector3.zero }; var t = new List<int>();
            for (int i = 0; i <= seg; i++) { float a = i / (float)seg * Mathf.PI; v.Add(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * radius); }
            for (int i = 1; i <= seg; i++) { t.Add(0); t.Add(i); t.Add(i + 1); t.Add(0); t.Add(i + 1); t.Add(i); }
            var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); m.uv = new Vector2[v.Count]; return m;
        }

        public static void BuildGreenhouse()
        {
            var s = NewScene(out var env);
            Lighting(Mood.Bright);
            var r = new System.Random(21); float R() => (float)r.NextDouble();
            float W = 22f, L = 40f, H = 4f, Rr = W * 0.5f, floorY = 2.15f;
            AreaTerrain("Greenhouse", 110f, (x, z) => 2f + (Mathf.PerlinNoise(x * 0.06f, z * 0.06f) - 0.5f) * 0.4f * Mathf.InverseLerp(14f, 24f, Mathf.Max(Mathf.Abs(x) - 2, Mathf.Abs(z) - 12)) + Mathf.SmoothStep(0, 1, Mathf.InverseLerp(35f, 52f, new Vector2(x, z).magnitude)) * 8f,
                (x, z) => { bool inside = Mathf.Abs(x) < Rr + 1 && Mathf.Abs(z) < L * 0.5f + 1; float path = Mathf.Abs(x) < 1.6f && z < -L * 0.5f ? 1 : 0; return new[] { inside ? 0 : 0.7f, inside ? 0 : 0.3f, Mathf.Max(path, inside ? 1 : 0), 0, 0, 0 }; }, 0.08f, 0.01f);
            System.Func<float, float, float> outside = Ground;
            Ground = (x, z) => (Mathf.Abs(x) < Rr && Mathf.Abs(z) < L * 0.5f) ? floorY : outside(x, z);
            Transform land = env.Find("Landmarks"), veg = env.Find("Vegetation"), props = env.Find("Props");
            var glass = WWMat.Get("M_Glass");
            // ---- structure
            var shell = new WWModel { palette = Static };
            shell.AddMat(G.Box(new Vector3(W + 0.6f, 0.3f, L + 0.6f)), new Vector3(0, floorY - 0.15f, 0), Vector3.zero, Vector3.one, WWMat.Get("M_Stone_Cobble"));
            shell.Add(G.Box(new Vector3(W + 0.6f, 0.6f, 0.3f)), new Vector3(0, floorY + 0.15f, L * 0.5f), Vector3.zero, Vector3.one, "stone_warm");
            foreach (float sx in new[] { -1f, 1f }) shell.Add(G.Box(new Vector3(0.3f, 0.6f, L)), new Vector3(sx * Rr, floorY + 0.15f, 0), Vector3.zero, Vector3.one, "stone_warm");
            shell.Add(G.Box(new Vector3(Rr - 1.4f, 0.6f, 0.3f)), new Vector3(-(Rr + 1.4f) * 0.5f, floorY + 0.15f, -L * 0.5f), Vector3.zero, Vector3.one, "stone_warm");
            shell.Add(G.Box(new Vector3(Rr - 1.4f, 0.6f, 0.3f)), new Vector3((Rr + 1.4f) * 0.5f, floorY + 0.15f, -L * 0.5f), Vector3.zero, Vector3.one, "stone_warm");
            var shellGo = shell.Build("Greenhouse_Base", AreaM); shellGo.transform.SetParent(land, false);
            var floorCol = shellGo.AddComponent<BoxCollider>(); floorCol.center = new Vector3(0, floorY - 0.15f, 0); floorCol.size = new Vector3(W + 0.6f, 0.3f, L + 0.6f);
            var gl = new WWModel { palette = Static };
            foreach (float sx in new[] { -1f, 1f }) gl.AddMat(G.Box(new Vector3(0.04f, H - 0.45f, L)), new Vector3(sx * Rr, floorY + 0.45f + (H - 0.45f) * 0.5f, 0), Vector3.zero, Vector3.one, glass);
            gl.AddMat(G.Box(new Vector3(W, H - 0.45f, 0.04f)), new Vector3(0, floorY + 0.45f + (H - 0.45f) * 0.5f, L * 0.5f), Vector3.zero, Vector3.one, glass);
            foreach (float sx in new[] { -1f, 1f }) gl.AddMat(G.Box(new Vector3(Rr - 1.4f, H - 0.45f, 0.04f)), new Vector3(sx * (Rr + 1.4f) * 0.5f, floorY + 0.45f + (H - 0.45f) * 0.5f, -L * 0.5f), Vector3.zero, Vector3.one, glass);
            gl.AddMat(G.Box(new Vector3(2.8f, H - 3.2f, 0.04f)), new Vector3(0, floorY + 3.2f + (H - 3.2f) * 0.5f, -L * 0.5f), Vector3.zero, Vector3.one, glass);
            gl.AddMat(HalfTube(Rr, L, 32), new Vector3(0, floorY + H, 0), Vector3.zero, Vector3.one, glass);
            gl.AddMat(HalfDisc(Rr, 32), new Vector3(0, floorY + H, L * 0.5f), Vector3.zero, Vector3.one, glass);
            gl.AddMat(HalfDisc(Rr, 32), new Vector3(0, floorY + H, -L * 0.5f), Vector3.zero, Vector3.one, glass);
            var glassGo = gl.Build("Greenhouse_Glass", AreaM); glassGo.transform.SetParent(land, false);
            foreach (var bc in new[] { (new Vector3(-Rr, floorY + 2.5f, 0), new Vector3(0.3f, 5f, L)), (new Vector3(Rr, floorY + 2.5f, 0), new Vector3(0.3f, 5f, L)), (new Vector3(0, floorY + 2.5f, L * 0.5f), new Vector3(W, 5f, 0.3f)),
                                       (new Vector3(-(Rr + 1.4f) * 0.5f, floorY + 2.5f, -L * 0.5f), new Vector3(Rr - 1.4f, 5f, 0.3f)), (new Vector3((Rr + 1.4f) * 0.5f, floorY + 2.5f, -L * 0.5f), new Vector3(Rr - 1.4f, 5f, 0.3f)) })
            { var b = glassGo.AddComponent<BoxCollider>(); b.center = bc.Item1; b.size = bc.Item2; }
            var fr = new WWModel { palette = Static };
            for (int i = 0; i <= 10; i++)
            {
                float z = -L * 0.5f + i * L / 10f;
                fr.Add(G.Torus(Rr, 0.12f, 36, 6, 180f), new Vector3(0, floorY + H, z), Vector3.zero, Vector3.one, "white", false);
                foreach (float sx in new[] { -1f, 1f }) fr.Add(G.Box(new Vector3(0.2f, H, 0.2f)), new Vector3(sx * Rr, floorY + H * 0.5f, z), Vector3.zero, Vector3.one, "white", false);
            }
            for (int k = 1; k < 6; k++) { float a = k / 6f * Mathf.PI; fr.Add(G.Box(new Vector3(0.12f, 0.12f, L)), new Vector3(Mathf.Cos(a) * Rr, floorY + H + Mathf.Sin(a) * Rr, 0), new Vector3(0, 0, a * Mathf.Rad2Deg), Vector3.one, "white", false); }
            foreach (float sx in new[] { -1f, 1f }) fr.Add(G.Box(new Vector3(0.14f, 0.14f, L)), new Vector3(sx * Rr, floorY + H, 0), Vector3.zero, Vector3.one, "white", false);
            foreach (float sx in new[] { -1.4f, 1.4f }) fr.Add(G.Box(new Vector3(0.2f, 3.2f, 0.2f)), new Vector3(sx, floorY + 1.6f, -L * 0.5f), Vector3.zero, Vector3.one, "white", false);
            fr.Add(G.Box(new Vector3(3f, 0.2f, 0.2f)), new Vector3(0, floorY + 3.2f, -L * 0.5f), Vector3.zero, Vector3.one, "white", false);
            var frGo = fr.Build("Greenhouse_Frame", AreaM); frGo.transform.SetParent(land, false);
            // ---- interior: central pond, beds, tables, hanging plants, Sunseed
            var pond = new WWModel { palette = Static };
            pond.Add(G.Lathe(new[] { new Vector2(0, 0), new Vector2(4.2f, 0), new Vector2(4.2f, 0), new Vector2(4.2f, 0.5f), new Vector2(3.8f, 0.55f), new Vector2(3.7f, 0.45f), new Vector2(3.7f, 0.45f), new Vector2(3.7f, 0.05f), new Vector2(3.7f, 0.05f), new Vector2(0, 0.05f) }, 40), new Vector3(0, floorY, 0), Vector3.zero, Vector3.one, "stone");
            pond.Add(G.Disc(3.7f, 40), new Vector3(0, floorY + 0.06f, 0), Vector3.zero, Vector3.one, "water_deep", false);
            pond.AddMat(G.Disc(3.7f, 40), new Vector3(0, floorY + 0.38f, 0), Vector3.zero, Vector3.one, WWMat.Get("M_Water"));
            var pondGo = pond.Build("Greenhouse_Pond", AreaM); pondGo.transform.SetParent(land, false);
            var pc = pondGo.AddComponent<CapsuleCollider>(); pc.center = new Vector3(0, floorY + 0.3f, 0); pc.radius = 4.2f; pc.height = 0.6f;
            for (int i = 0; i < 7; i++) { float a = R() * Mathf.PI * 2, d = R() * 3f; var lp = Place(i % 2 == 0 ? "Vegetation/Lily_Pad_Flower" : "Vegetation/Lily_Pad", props, Mathf.Cos(a) * d, Mathf.Sin(a) * d, R() * 360, 1f, 0.4f); }
            Place("Vegetation/Reeds", props, -2.8f, 1.5f, 0, 1f, 0.06f);
            Place("Vegetation/Reeds", props, 2.6f, -1.9f, 90, 1f, 0.06f);
            // raised planting beds along both sides
            foreach (float sx in new[] { -1f, 1f })
                for (int seg = 0; seg < 3; seg++)
                {
                    float z0 = -12f + seg * 11f;
                    var bed = new WWModel { palette = Static };
                    bed.AddMat(G.Box(new Vector3(5f, 0.6f, 8f)), new Vector3(0, 0.3f, 0), Vector3.zero, Vector3.one, WWMat.Get("M_Wood"));
                    bed.Add(G.Box(new Vector3(4.7f, 0.06f, 7.7f)), new Vector3(0, 0.6f, 0), Vector3.zero, Vector3.one, "soil", false);
                    var bedGo = bed.Build("Planting_Bed", AreaM); bedGo.transform.SetParent(land, false);
                    bedGo.transform.position = new Vector3(sx * 6.8f, floorY, z0); bedGo.AddComponent<BoxCollider>();
                    string[] plants = { "Flower_Giant_Pink", "Flower_Giant_Lilac", "Glow_Plant_Cyan", "Bush_Flowering", "Flower_Giant_Daisy", "Glow_Plant_Pink", "Bush_Berry", "Flower_Cluster_Orange", "Flower_Tulip_Red" };
                    for (int k = 0; k < 9; k++)
                    {
                        float px = sx * 6.8f + ((k % 3) - 1) * 1.5f + (R() - 0.5f) * 0.4f, pz = z0 + (k / 3 - 1) * 2.4f + (R() - 0.5f) * 0.4f;
                        var name = plants[(k + seg * 2) % plants.Length];
                        Place("Vegetation/" + name, veg, px, pz, R() * 360, name.Contains("Giant") ? 0.7f + R() * 0.3f : 1.3f + R() * 0.5f, 0.62f);
                    }
                    if (seg == 1) Place("Vegetation/Tree_Twisted_Mint", veg, sx * 6.8f, z0, R() * 360, 0.55f, 0.6f);
                }
            Place("Props/Potting_Table", props, -8.8f, -17.5f, 0); Place("Props/Potting_Table", props, 8.8f, -17.5f, 0);
            Place("Props/Wheelbarrow", props, -4.5f, -16f, 60);
            for (int i = 0; i < 4; i++) Place("Props/Flowerpot_" + (i % 2 == 0 ? "Small" : "Purple"), props, (i < 2 ? -3.5f : 3.5f), -18.5f + (i % 2) * 0.8f, 0, 1.4f);
            for (int i = 0; i < 9; i++) { var hp = Place("Props/Hanging_Plant", props, (i % 3 - 1) * 5.5f, -14f + (i / 3) * 12f, R() * 360); if (hp) hp.transform.position = new Vector3(hp.transform.position.x, floorY + H + Rr * 0.75f, hp.transform.position.z); }
            var ped = Place("Props/Seed_Pedestal", land, 0, 15.5f, 180);
            Place("Props/Bench", props, -2.8f, 6.5f, 180); Place("Props/Bench", props, 2.8f, -6.5f, 0);
            // a few trees outside the glass
            string[] trees = { "Tree_Twisted_Pink", "Tree_Blossom_A", "Tree_Twisted_Peach", "Tree_Round_A", "Tree_Twisted_Lavender", "Tree_Twisted_Lantern" };
            for (int i = 0, n = 0; i < 2000 && n < 70; i++) { float x = -50 + R() * 100, z = -50 + R() * 100; if (Mathf.Abs(x) < Rr + 6 && Mathf.Abs(z) < L * 0.5f + 6) continue; if (Mathf.Abs(x) < 4 && z < -L * 0.5f) continue; Place("Vegetation/" + trees[r.Next(trees.Length)], veg, x, z, R() * 360, 1f + R() * 0.5f, -0.1f); n++; }
            TravelArch(props, new Vector2(0, -L * 0.5f - 0.8f), 180f, "Threadwell Green", "Village_Main", "Greenhouse");
            Spawn("FromVillage", new Vector3(0, floorY, -L * 0.5f + 2.5f), 0f);
            Fx("VFX_Pollen", new Vector3(0, floorY, 0), 0.35f);
            Butterflies(new Vector2(0, 0), 14, 12, r);
            Zone("The Great Greenhouse", new Vector3(0, floorY, 0), 24f, "Warm, green and full of surprises", 0);
            Zone("The Sunseed", new Vector3(0, floorY, 15.5f), 4f, "Something golden glows here...", 2);
            if (ped) Interact("Sunseed", new Vector3(0, floorY, 14f), "Look at the Sunseed", "A glowing Sunseed! Maybe it can help Big Sun feel better.", Wickwood.WWInteractable.Kind.Bounce, ped.transform.Find("Sunseed"), 2.4f);
            Interact("Pond", new Vector3(0, floorY, -4.6f), "Peek in the pond", "Tiny fish wiggle hello beneath the lily pads!", Wickwood.WWInteractable.Kind.Message, null, 2f);
            Finish(env);
            Player(new Vector3(0, floorY, -L * 0.5f + 2.5f), 0f);
            Save(s, "Greenhouse_Area");
        }

        // =====================================================================================  FOREST
        public static void BuildForest()
        {
            var s = NewScene(out var env);
            Lighting(Mood.Woods);
            var r = new System.Random(31); float R() => (float)r.NextDouble();
            var main = G.Curve(new[] { new Vector3(0, 0, -62), new Vector3(0, 0, -52), new Vector3(7, 0, -38), new Vector3(-5, 0, -24), new Vector3(5, 0, -8), new Vector3(-4, 0, 8), new Vector3(4, 0, 22), new Vector3(0, 0, 36) }, 8);
            var side = G.Curve(new[] { new Vector3(-4, 0, 8), new Vector3(-16, 0, 10), new Vector3(-26, 0, 12) }, 6);
            var side2 = G.Curve(new[] { new Vector3(5, 0, -8), new Vector3(16, 0, -10), new Vector3(26, 0, -6) }, 6);
            var paths = new List<Vector3[]> { main, side, side2 };
            Vector2 circle = new Vector2(0, 44), glade = new Vector2(-30, 13), ruins = new Vector2(30, -5);
            AreaTerrain("Forest", 140f, (x, z) =>
            {
                float d = new Vector2(x, z).magnitude;
                float h = 2f + (Mathf.PerlinNoise(x * 0.05f + 5, z * 0.05f + 1) - 0.5f) * 1.6f;
                float pd = PD(paths, x, z); h = Mathf.Lerp(h, 2f, Soft(pd, 2f, 5f) * 0.7f);
                foreach (var c in new[] { circle, glade, ruins }) h = Mathf.Lerp(h, 2f, Soft(Vector2.Distance(new Vector2(x, z), c), 8f, 12f));
                h -= Soft(Vector2.Distance(new Vector2(x, z), glade), 2.5f, 5.5f) * 1.2f;
                return h + Mathf.SmoothStep(0, 1, Mathf.InverseLerp(50f, 68f, d)) * 14f;
            }, (x, z) =>
            {
                float pd = PD(paths, x, z), wob = (Mathf.PerlinNoise(x * 0.4f, z * 0.4f) - 0.5f) * 0.5f;
                float dirt = Mathf.Max(Soft(pd, 1.0f + wob, 1.8f + wob), Soft(Vector2.Distance(new Vector2(x, z), circle), 8f, 9f));
                float stone = Soft(Vector2.Distance(new Vector2(x, z), circle), 2.5f, 3.2f) + Soft(Vector2.Distance(new Vector2(x, z), ruins), 5f, 7f) * Mathf.SmoothStep(0.4f, 0.6f, Mathf.PerlinNoise(x * 0.4f, z * 0.4f));
                float soil = Soft(Vector2.Distance(new Vector2(x, z), glade), 4.5f, 6f);
                float rest = 1 - Mathf.Clamp01(dirt + stone + soil);
                return new[] { 0, rest * 0.3f, dirt, soil, Mathf.Clamp01(stone), rest * 0.7f };
            }, 0.1f, 0.002f);
            Transform veg = env.Find("Vegetation"), land = env.Find("Landmarks"), props = env.Find("Props"), deco = env.Find("Decorations");
            // stone circle + shrine
            for (int i = 0; i < 9; i++) { float a = i / 9f * Mathf.PI * 2; Vector2 p = circle + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 6.5f; if (PD(paths, p.x, p.y) < 1.5f) continue; Place("Landmarks/Standing_Stone", land, p.x, p.y, Face(p, circle), 0.9f + R() * 0.3f, -0.1f); }
            var shrine = Place("Landmarks/Shrine_Stump", land, circle.x, circle.y, 0, 1f, -0.1f);
            // glade pond
            var pond = new WWModel { palette = Static };
            pond.AddMat(G.Disc(4.6f, 36), Vector3.zero, Vector3.zero, Vector3.one, WWMat.Get("M_Water"));
            var pg = pond.Build("Glade_Pond", AreaM); pg.transform.SetParent(land, false); pg.transform.position = new Vector3(glade.x, 1.55f, glade.y);
            WWWater.Barrier(land, "Glade_Bank", WWWater.Ellipse(new Vector3(glade.x, 0, glade.y), 4.6f, 4.6f, 20, (x, z) => Ground(x, z)), true);
            for (int i = 0; i < 14; i++) { float a = i / 14f * Mathf.PI * 2; Place("Vegetation/Rock_" + "ABC"[i % 3], deco, glade.x + Mathf.Cos(a) * 5.2f, glade.y + Mathf.Sin(a) * 5.2f, R() * 360, 0.8f + R() * 0.6f, -0.2f); }
            for (int i = 0; i < 5; i++) { float a = R() * Mathf.PI * 2, d = R() * 3; var lp = Place("Vegetation/Lily_Pad_Flower", deco, glade.x + Mathf.Cos(a) * d, glade.y + Mathf.Sin(a) * d, R() * 360); if (lp) lp.transform.position = new Vector3(lp.transform.position.x, 1.57f, lp.transform.position.z); }
            for (int i = 0; i < 6; i++) { float a = i / 6f * Mathf.PI * 2 + 0.4f; Place("Vegetation/Mushroom_Giant_" + (i % 2 == 0 ? "Teal_Glow" : "Purple_Glow"), veg, glade.x + Mathf.Cos(a) * 7.5f, glade.y + Mathf.Sin(a) * 7.5f, R() * 360, 1f + R() * 0.5f); }
            // ruins
            Place("Landmarks/Ruin_Arch", land, ruins.x, ruins.y, 60, 1f, -0.05f);
            Place("Landmarks/Ruin_Wall", land, ruins.x + 3f, ruins.y + 4f, 20, 1f, -0.05f);
            Place("Landmarks/Ruin_Pillar_Fallen", land, ruins.x - 3f, ruins.y - 3.5f, 70, 1f, -0.05f);
            Place("Landmarks/Ruin_Pillar", land, ruins.x + 4.5f, ruins.y - 3f, 0, 1f);
            Place("Props/Treasure_Chest", props, ruins.x + 1.2f, ruins.y + 2.2f, Face(new Vector2(ruins.x + 1.2f, ruins.y + 2.2f), new Vector2(26, -6)));
            // path dressing: glow plants, mushrooms, lantern trees
            int k = 0;
            foreach (var c in paths)
                for (int i = 2; i < c.Length - 1; i += 2)
                {
                    Vector3 dir = (c[i + 1] - c[i - 1]).normalized; Vector3 sd = Vector3.Cross(Vector3.up, dir) * (k % 2 == 0 ? 1 : -1);
                    Vector3 p = c[i] + sd * (2.4f + R());
                    Place("Vegetation/" + (k % 4 == 0 ? "Mushroom_Giant_Teal_Glow" : k % 4 == 1 ? "Glow_Plant_Cyan" : k % 4 == 2 ? "Glow_Plant_Pink" : "Mushroom_Giant_Purple_Glow"), veg, p.x, p.z, R() * 360, k % 4 == 0 || k % 4 == 3 ? 0.6f + R() * 0.4f : 1.2f + R() * 0.5f);
                    k++;
                }
            foreach (var p in new[] { new Vector2(4, -45), new Vector2(-8, -20), new Vector2(8, 2), new Vector2(-7, 26), new Vector2(6, 38) }) Place("Vegetation/Tree_Twisted_Lantern", veg, p.x, p.y, R() * 360, 1.1f, -0.1f);
            // dense woods
            string[] trees = { "Tree_Woods_Teal", "Tree_Woods_Night", "Tree_Woods_Plum", "Tree_Twisted_Lavender", "Tree_Pine_B", "Tree_Woods_Teal" };
            var pts = new List<Vector2>();
            for (int i = 0; i < 12000 && pts.Count < 330; i++)
            {
                float x = -66 + R() * 132, z = -66 + R() * 132;
                if (PD(paths, x, z) < 3.4f) continue;
                if (Vector2.Distance(new Vector2(x, z), circle) < 10 || Vector2.Distance(new Vector2(x, z), glade) < 9 || Vector2.Distance(new Vector2(x, z), ruins) < 8) continue;
                bool ok = true; foreach (var q in pts) if ((q - new Vector2(x, z)).sqrMagnitude < 18f) { ok = false; break; }
                if (!ok) continue; pts.Add(new Vector2(x, z));
                Place("Vegetation/" + trees[r.Next(trees.Length)], veg, x, z, R() * 360, 1.1f + R() * 0.6f, -0.1f);
                if (R() < 0.25f) Place("Vegetation/" + (R() < 0.5f ? "Bush_B" : "Glow_Plant_Cyan"), veg, x + (R() - 0.5f) * 4, z + (R() - 0.5f) * 4, R() * 360, 1f);
            }
            for (int i = 0, n = 0; i < 3000 && n < 90; i++) { float x = -60 + R() * 120, z = -60 + R() * 120; if (PD(paths, x, z) < 2.4f) continue; Place("Vegetation/" + (R() < 0.5f ? "Mushroom_Brown" : R() < 0.5f ? "Mushroom_Red" : "Rock_" + "ABC"[r.Next(3)]), deco, x, z, R() * 360, 0.8f + R() * 1.2f, -0.05f); n++; }
            for (int i = 0, n = 0; i < 4000 && n < 220; i++) { float x = -60 + R() * 120, z = -60 + R() * 120; if (PD(paths, x, z) < 1.2f) continue; Place(R() < 0.75f ? "Felt/Leaves_Fallen_" + "ABCD"[r.Next(4)] : (R() < 0.6f ? "Felt/Pinecone" : "Felt/Mossy_Stone_" + (R() < 0.5f ? "A" : "B")), deco, x, z, R() * 360, 1f + R() * 0.7f); n++; }
            // exit + spawn
            TravelArch(props, new Vector2(0, -56f), 180f, "Threadwell Green", "Village_Main", "Woods");
            Spawn("FromVillage", new Vector3(0, Ground(0, -51.5f), -51.5f), 0f);
            // atmosphere
            foreach (var p in new[] { new Vector3(0, 0, -30), new Vector3(0, 0, 10), new Vector3(-30, 0, 13), new Vector3(0, 0, 40), new Vector3(30, 0, -5) }) Fx("VFX_Fireflies_Cool", new Vector3(p.x, Ground(p.x, p.z), p.z));
            Butterflies(glade, 12, 5, r);
            Zone("Deep Whispering Woods", Vector3.zero, 70f, "Stay on the glowing path...", 0);
            Zone("The Stone Circle", new Vector3(circle.x, 0, circle.y), 9f, "An ancient place full of magic", 2);
            Zone("Moonlit Glade", new Vector3(glade.x, 0, glade.y), 9f, "The water here is perfectly still", 2);
            Zone("Old Ruins", new Vector3(ruins.x, 0, ruins.y), 8f, "Who lived here long ago?", 2);
            if (shrine) Interact("Crystal", new Vector3(circle.x, Ground(circle.x, circle.y - 2.6f), circle.y - 2.6f), "Touch the crystal", "The crystal hums warmly... the Whispering Woods feel calm again.", Wickwood.WWInteractable.Kind.Bounce, shrine.transform.Find("Shrine_Crystal"), 2.8f);
            Interact("GladePond", new Vector3(glade.x + 5.5f, Ground(glade.x + 5.5f, glade.y), glade.y), "Look at your reflection", "You see your reflection... and a tiny frog waving back!", Wickwood.WWInteractable.Kind.Message, null, 2.2f);
            Finish(env);
            Player(new Vector3(0, Ground(0, -51.5f), -51.5f), 0f);
            Save(s, "Forest_Area");
        }

        // =====================================================================================  COTTAGE INTERIOR
        static GameObject Piece(Transform parent, string name, WWModel md, bool collider)
        {
            var go = md.Build(name, AreaM, collider ? ColliderKind.Box : ColliderKind.None); go.transform.SetParent(parent, false); return go;
        }

        public static void BuildCottage()
        {
            var s = NewScene(out var env);
            Lighting(Mood.Interior);
            Ground = (x, z) => 0f;
            float W = 10f, D = 8f, H = 3.6f, t = 0.3f;
            Transform build = env.Find("Buildings"), props = env.Find("Props"), deco = env.Find("Decorations");
            var plaster = WWMat.Get("M_Plaster");
            // floor + ceiling
            var fl = new WWModel { palette = Static }; fl.AddMat(G.Box(new Vector3(W, 0.2f, D)), new Vector3(0, -0.1f, 0), Vector3.zero, Vector3.one, WWMat.Get("M_Wood_Light")); Piece(build, "Floor", fl, true);
            var ce = new WWModel { palette = Static }; ce.AddMat(G.Box(new Vector3(W, 0.2f, D)), new Vector3(0, H + 0.1f, 0), Vector3.zero, Vector3.one, WWMat.Get("M_Wood_Dark"));
            for (int i = 0; i < 6; i++) ce.Add(G.Box(new Vector3(0.22f, 0.26f, D)), new Vector3(-W * 0.5f + 0.9f + i * 1.65f, H - 0.12f, 0), Vector3.zero, Vector3.one, "wood_dark");
            ce.Add(G.Box(new Vector3(W, 0.3f, 0.3f)), new Vector3(0, H - 0.2f, 0), Vector3.zero, Vector3.one, "wood_dark");
            Piece(build, "Ceiling", ce, true);
            // walls (door gap in the south wall)
            void Wall(string n, Vector3 c, Vector3 size) { var w = new WWModel { palette = Static }; w.AddMat(G.Box(size), c, Vector3.zero, Vector3.one, plaster); Piece(build, n, w, true); }
            Wall("Wall_North", new Vector3(0, H * 0.5f, D * 0.5f), new Vector3(W, H, t));
            Wall("Wall_West", new Vector3(-W * 0.5f, H * 0.5f, 0), new Vector3(t, H, D));
            Wall("Wall_East", new Vector3(W * 0.5f, H * 0.5f, 0), new Vector3(t, H, D));
            Wall("Wall_South_L", new Vector3(-(W * 0.5f + 0.8f) * 0.5f, H * 0.5f, -D * 0.5f), new Vector3(W * 0.5f - 0.8f, H, t));
            Wall("Wall_South_R", new Vector3((W * 0.5f + 0.8f) * 0.5f, H * 0.5f, -D * 0.5f), new Vector3(W * 0.5f - 0.8f, H, t));
            Wall("Wall_South_Top", new Vector3(0, (H + 2.4f) * 0.5f, -D * 0.5f), new Vector3(1.6f, H - 2.4f, t));
            // skirting + door + windows
            var trim = new WWModel { palette = Static };
            foreach (var (c, sz) in new[] { (new Vector3(0, 0.1f, D * 0.5f - 0.17f), new Vector3(W, 0.2f, 0.06f)), (new Vector3(-W * 0.5f + 0.17f, 0.1f, 0), new Vector3(0.06f, 0.2f, D)), (new Vector3(W * 0.5f - 0.17f, 0.1f, 0), new Vector3(0.06f, 0.2f, D)) }) trim.Add(G.Box(sz), c, Vector3.zero, Vector3.one, "wood_dark");
            trim.AddMat(G.Box(new Vector3(1.62f, 2.4f, 0.12f)), new Vector3(0, 1.2f, -D * 0.5f), Vector3.zero, Vector3.one, WWMat.Get("M_Wood_Door"));
            trim.Add(G.Icosphere(1), new Vector3(0.5f, 1.15f, -D * 0.5f + 0.08f), Vector3.zero, Vector3.one * 0.07f, "chest_gold");
            trim.Add(G.Box(new Vector3(1.8f, 0.18f, 0.12f), 0.03f), new Vector3(0, 2.48f, -D * 0.5f + 0.16f), Vector3.zero, Vector3.one, "wood_dark");
            foreach (var (pos, rot) in new[] { (new Vector3(-2.5f, 2.0f, D * 0.5f - 0.15f), 0f), (new Vector3(2.5f, 2.0f, D * 0.5f - 0.15f), 0f), (new Vector3(-W * 0.5f + 0.15f, 2.0f, 1.5f), 90f) })
            {
                trim.AddMat(G.Cylinder(0.55f, 0.55f, 0.05f, 22), pos, new Vector3(90, rot, 0), Vector3.one, WWMat.Get("M_WindowGlow"));
                trim.Add(G.Torus(0.58f, 0.07f, 22, 6), pos, new Vector3(0, rot, 0), Vector3.one, "white");
                trim.Add(G.Box(new Vector3(0.05f, 1.1f, 0.06f)), pos, new Vector3(0, rot, 0), Vector3.one, "white");
                trim.Add(G.Box(new Vector3(1.1f, 0.05f, 0.06f)), pos, new Vector3(0, rot, 0), Vector3.one, "white");
            }
            Piece(build, "Trim_Door_Windows", trim, false);
            // fireplace (east wall)
            var fp = new WWModel { palette = Static };
            for (int row = 0; row < 7; row++) for (int c = 0; c < 4; c++)
                {
                    if (row < 3 && (c == 1 || c == 2)) continue;
                    fp.Add(G.RoundedBox(new Vector3(0.6f, 0.5f, 0.55f), 0.08f), new Vector3(W * 0.5f - 0.45f, 0.25f + row * 0.5f, -0.9f + c * 0.6f + (row % 2) * 0.1f), new Vector3(0, (row * 7 + c * 13) % 9 - 4, 0), Vector3.one, (row + c) % 3 == 0 ? "stone_warm" : "stone");
                }
            fp.AddMat(G.Box(new Vector3(0.1f, 1.4f, 1.15f)), new Vector3(W * 0.5f - 0.2f, 0.7f, 0), Vector3.zero, Vector3.one, WWMat.Get("M_Cave_Dark"));
            fp.Add(G.Box(new Vector3(0.8f, 0.16f, 2.6f), 0.04f), new Vector3(W * 0.5f - 0.5f, 1.55f, 0), Vector3.zero, Vector3.one, "wood_dark");
            fp.Add(G.Box(new Vector3(1.2f, 0.1f, 2.0f), 0.03f), new Vector3(W * 0.5f - 0.85f, 0.05f, 0), Vector3.zero, Vector3.one, "stone_dark");
            foreach (float z in new[] { -0.2f, 0.2f }) fp.Add(G.Cylinder(0.09f, 0.09f, 0.8f, 8), new Vector3(W * 0.5f - 0.6f, 0.2f, z - 0.4f), new Vector3(90, 0, 0), Vector3.one, "trunk");
            var fire = G.Cone(0.18f, 0.55f, 8);
            fp.AddMat(fire, new Vector3(W * 0.5f - 0.6f, 0.25f, 0), Vector3.zero, Vector3.one, WWMat.Get("M_Glow_Gold"));
            fp.AddMat(fire, new Vector3(W * 0.5f - 0.6f, 0.25f, 0.2f), new Vector3(0, 0, 8), Vector3.one * 0.7f, WWMat.Get("M_Glow_Gold"));
            fp.AddMat(fire, new Vector3(W * 0.5f - 0.6f, 0.25f, -0.2f), new Vector3(0, 0, -8), Vector3.one * 0.75f, WWMat.Get("M_Glow_Gold"));
            foreach (float z in new[] { -0.9f, 0.9f }) { fp.Add(G.Cylinder(0.05f, 0.05f, 0.25f, 8), new Vector3(W * 0.5f - 0.5f, 1.63f, z), Vector3.zero, Vector3.one, "cream"); fp.AddMat(G.Icosphere(1), new Vector3(W * 0.5f - 0.5f, 1.93f, z), Vector3.zero, new Vector3(0.04f, 0.07f, 0.04f), WWMat.Get("M_Glow_Gold")); }
            for (int i = 0; i < 3; i++) fp.Add(G.Lathe(new[] { new Vector2(0, 0), new Vector2(0.09f, 0), new Vector2(0.09f, 0), new Vector2(0.1f, 0.2f), new Vector2(0.06f, 0.24f), new Vector2(0.06f, 0.24f), new Vector2(0, 0.24f) }, 10), new Vector3(W * 0.5f - 0.5f, 1.63f, -0.4f + i * 0.35f), Vector3.zero, Vector3.one, i == 1 ? "roof_green" : "leaf_gold");
            var fpGo = Piece(build, "Fireplace", fp, true);
            var fireLight = new GameObject("FireLight"); fireLight.transform.SetParent(fpGo.transform, false); fireLight.transform.position = new Vector3(W * 0.5f - 1.0f, 0.6f, 0);
            var fl2 = fireLight.AddComponent<Light>(); fl2.type = LightType.Point; fl2.color = new Color(1f, 0.6f, 0.28f); fl2.range = 9f; fl2.intensity = 2.6f; fl2.shadows = LightShadows.Soft;
            var fpulse = fireLight.AddComponent<Wickwood.WWPulse>(); fpulse.targetLight = fl2; fpulse.lightMin = 2.0f; fpulse.lightMax = 3.2f; fpulse.speed = 2.5f; fpulse.flicker = true;
            // bed with patchwork quilt (north-west)
            var bed = new WWModel { palette = Static };
            bed.Add(G.RoundedBox(new Vector3(1.7f, 0.45f, 2.3f), 0.06f), new Vector3(-W * 0.5f + 1.2f, 0.25f, D * 0.5f - 1.4f), Vector3.zero, Vector3.one, "wood");
            bed.Add(G.RoundedBox(new Vector3(1.8f, 1.2f, 0.12f), 0.05f), new Vector3(-W * 0.5f + 1.2f, 0.6f, D * 0.5f - 0.28f), Vector3.zero, Vector3.one, "wood_dark");
            bed.Add(G.RoundedBox(new Vector3(1.55f, 0.25f, 2.1f), 0.1f), new Vector3(-W * 0.5f + 1.2f, 0.55f, D * 0.5f - 1.4f), Vector3.zero, Vector3.one, "cream");
            string[] quilt = { "flower_pink", "leaf_mint", "flower_yellow", "leaf_lavender", "flower_blue", "flower_orange" };
            for (int x = 0; x < 4; x++) for (int z = 0; z < 4; z++) bed.Add(G.Box(new Vector3(0.4f, 0.04f, 0.38f)), new Vector3(-W * 0.5f + 0.6f + x * 0.4f, 0.69f, D * 0.5f - 2.4f + z * 0.38f), Vector3.zero, Vector3.one, quilt[(x + z * 2) % quilt.Length], false);
            bed.Add(G.RoundedBox(new Vector3(0.6f, 0.18f, 0.4f), 0.08f), new Vector3(-W * 0.5f + 0.85f, 0.75f, D * 0.5f - 0.6f), Vector3.zero, Vector3.one, "white");
            bed.Add(G.RoundedBox(new Vector3(0.6f, 0.18f, 0.4f), 0.08f), new Vector3(-W * 0.5f + 1.55f, 0.75f, D * 0.5f - 0.6f), Vector3.zero, Vector3.one, "white");
            Piece(props, "Bed", bed, true);
            // round table, chairs and pie (centre-left)
            Vector3 tc = new Vector3(-1.2f, 0, 0.3f);
            var table = new WWModel { palette = Static };
            table.Add(G.Lathe(new[] { new Vector2(0, 0), new Vector2(0.4f, 0), new Vector2(0.4f, 0), new Vector2(0.08f, 0.1f), new Vector2(0.08f, 0.7f), new Vector2(0.75f, 0.75f), new Vector2(0.75f, 0.8f), new Vector2(0.75f, 0.8f), new Vector2(0, 0.8f) }, 24), tc, Vector3.zero, Vector3.one, "wood");
            table.Add(G.Cylinder(0.78f, 0.78f, 0.02f, 24), tc + Vector3.up * 0.8f, Vector3.zero, Vector3.one, "cream", false);
            table.Add(G.Lathe(new[] { new Vector2(0, 0), new Vector2(0.26f, 0), new Vector2(0.3f, 0.08f), new Vector2(0.3f, 0.08f), new Vector2(0, 0.08f) }, 18), tc + new Vector3(0.1f, 0.82f, 0), Vector3.zero, Vector3.one, "wood_light");
            table.Add(G.Cylinder(0.27f, 0.27f, 0.015f, 18), tc + new Vector3(0.1f, 0.9f, 0), Vector3.zero, Vector3.one, "flower_purple", false);
            for (int i = 0; i < 4; i++) table.Add(G.Box(new Vector3(0.5f, 0.02f, 0.04f)), tc + new Vector3(0.1f, 0.92f, -0.2f + i * 0.13f), new Vector3(0, 0, 0), Vector3.one, "wood_light");
            for (int i = 0; i < 2; i++) table.Add(G.Lathe(new[] { new Vector2(0, 0), new Vector2(0.05f, 0), new Vector2(0.05f, 0), new Vector2(0.06f, 0.1f), new Vector2(0.06f, 0.1f), new Vector2(0, 0.09f) }, 10), tc + new Vector3(-0.35f, 0.81f, -0.3f + i * 0.6f), Vector3.zero, Vector3.one, i == 0 ? "roof_red" : "flower_blue");
            Piece(props, "Table", table, true);
            foreach (var cp in new[] { tc + new Vector3(-1.15f, 0, 0), tc + new Vector3(1.25f, 0, 0.45f) })
            {
                var ch = new WWModel { palette = Static };
                ch.Add(G.RoundedBox(new Vector3(0.5f, 0.08f, 0.5f), 0.03f), cp + Vector3.up * 0.45f, Vector3.zero, Vector3.one, "wood_light");
                for (int k = 0; k < 4; k++) ch.Add(G.Box(new Vector3(0.06f, 0.45f, 0.06f)), cp + new Vector3(k % 2 == 0 ? -0.2f : 0.2f, 0.22f, k < 2 ? -0.2f : 0.2f), Vector3.zero, Vector3.one, "wood_dark");
                float back = cp.x < tc.x ? -0.24f : 0.24f;
                ch.Add(G.RoundedBox(new Vector3(0.06f, 0.55f, 0.5f), 0.03f), cp + new Vector3(back, 0.75f, 0), Vector3.zero, Vector3.one, "wood_light");
                ch.Add(G.RoundedBox(new Vector3(0.42f, 0.06f, 0.42f), 0.03f), cp + Vector3.up * 0.51f, Vector3.zero, Vector3.one, "flower_pink");
                Piece(props, "Chair", ch, true);
            }
            // bookshelf (west wall)
            var shelf = new WWModel { palette = Static };
            Vector3 sc = new Vector3(-W * 0.5f + 0.35f, 0, -1.6f);
            shelf.Add(G.Box(new Vector3(0.45f, 2.4f, 1.8f), 0.03f), sc + Vector3.up * 1.2f, Vector3.zero, Vector3.one, "wood_dark");
            string[] books = { "roof_red", "flower_blue", "leaf_gold", "roof_green", "leaf_lavender", "flower_orange", "cream", "flower_pink" };
            var rr = new System.Random(4);
            for (int row = 0; row < 4; row++)
            {
                shelf.Add(G.Box(new Vector3(0.42f, 0.04f, 1.7f)), sc + new Vector3(0.05f, 0.3f + row * 0.55f, 0), Vector3.zero, Vector3.one, "wood");
                float z = -0.78f;
                while (z < 0.75f)
                {
                    float w = 0.06f + (float)rr.NextDouble() * 0.06f, h = 0.32f + (float)rr.NextDouble() * 0.14f;
                    shelf.Add(G.Box(new Vector3(0.3f, h, w)), sc + new Vector3(0.08f, 0.32f + row * 0.55f + h * 0.5f, z + w * 0.5f), new Vector3((float)rr.NextDouble() * 4 - 2, 0, 0), Vector3.one, books[rr.Next(books.Length)]);
                    z += w + 0.01f;
                }
            }
            Piece(props, "Bookshelf", shelf, true);
            // sewing corner (south-west): table, spools, yarn basket - the Mender mends things!
            var sew = new WWModel { palette = Static };
            Vector3 sw = new Vector3(-W * 0.5f + 1.3f, 0, -D * 0.5f + 1.0f);
            sew.Add(G.RoundedBox(new Vector3(1.6f, 0.08f, 0.8f), 0.03f), sw + Vector3.up * 0.8f, Vector3.zero, Vector3.one, "wood_light");
            for (int k = 0; k < 4; k++) sew.Add(G.Box(new Vector3(0.07f, 0.8f, 0.07f)), sw + new Vector3(k % 2 == 0 ? -0.72f : 0.72f, 0.4f, k < 2 ? -0.32f : 0.32f), Vector3.zero, Vector3.one, "wood_dark");
            string[] thread = { "flower_red", "flower_blue", "leaf_gold", "leaf_mint", "flower_pink", "leaf_lavender" };
            for (int i = 0; i < 6; i++)
            {
                Vector3 p = sw + new Vector3(-0.6f + i * 0.2f, 0.84f, 0.15f);
                sew.Add(G.Cylinder(0.06f, 0.06f, 0.03f, 10), p, Vector3.zero, Vector3.one, "wood_light");
                sew.Add(G.Cylinder(0.05f, 0.05f, 0.12f, 10), p + Vector3.up * 0.03f, Vector3.zero, Vector3.one, thread[i]);
                sew.Add(G.Cylinder(0.06f, 0.06f, 0.03f, 10), p + Vector3.up * 0.15f, Vector3.zero, Vector3.one, "wood_light");
            }
            sew.Add(G.Box(new Vector3(0.7f, 0.02f, 0.5f)), sw + new Vector3(0.3f, 0.85f, -0.1f), new Vector3(0, 12, 0), Vector3.one, "leaf_lavender", false);
            sew.Add(G.Box(new Vector3(0.5f, 0.025f, 0.4f)), sw + new Vector3(0.35f, 0.86f, -0.1f), new Vector3(0, -8, 0), Vector3.one, "flower_yellow", false);
            sew.Add(G.Lathe(new[] { new Vector2(0, 0), new Vector2(0.32f, 0), new Vector2(0.32f, 0), new Vector2(0.38f, 0.3f), new Vector2(0.38f, 0.3f), new Vector2(0, 0.28f) }, 16), sw + new Vector3(1.2f, 0, 0.5f), Vector3.zero, Vector3.one, "hay");
            for (int i = 0; i < 5; i++) sew.Add(G.Icosphere(2), sw + new Vector3(1.1f + (i % 3) * 0.12f, 0.35f + (i / 3) * 0.08f, 0.42f + (i % 2) * 0.15f), Vector3.zero, Vector3.one * 0.11f, thread[i]);
            Piece(props, "Sewing_Corner", sew, true);
            // rug, plants, ceiling lantern
            var rug = new WWModel { palette = Static };
            rug.Add(G.Disc(1f, 40), new Vector3(0.6f, 0.01f, -0.3f), Vector3.zero, new Vector3(2.4f, 1, 1.8f), "roof_plum", false);
            rug.Add(G.Disc(1f, 40), new Vector3(0.6f, 0.015f, -0.3f), Vector3.zero, new Vector3(1.9f, 1, 1.35f), "flower_pink", false);
            rug.Add(G.Disc(1f, 40), new Vector3(0.6f, 0.02f, -0.3f), Vector3.zero, new Vector3(1.2f, 1, 0.85f), "cream", false);
            Piece(deco, "Rug", rug, false);
            Place("Props/Flowerpot_Small", deco, W * 0.5f - 0.6f, D * 0.5f - 0.6f, 0, 1.3f);
            Place("Props/Flowerpot_Purple", deco, -W * 0.5f + 0.6f, -D * 0.5f + 2.2f, 0, 1.2f);
            Place("Props/Flowerpot_Small", deco, 1.3f, -D * 0.5f + 0.5f, 0, 1.2f);
            Place("Props/Crate", deco, W * 0.5f - 0.6f, -D * 0.5f + 0.7f, 20);
            Place("Props/Barrel", deco, W * 0.5f - 0.6f, -D * 0.5f + 1.7f, 0, 0.9f);
            var hang = Place("Props/Lantern_Hanging", deco, 0.6f, -0.3f, 0, 1f, H);
            if (hang) hang.transform.Find("Light").GetComponent<Light>().range = 7f;
            // exit door + spawn
            var exitGo = new GameObject("Interact_Door"); exitGo.transform.SetParent(env.Find("Interactables"), false); exitGo.transform.position = new Vector3(0, 0, -D * 0.5f + 0.6f);
            var exit = exitGo.AddComponent<Wickwood.WWInteractable>(); exit.kind = Wickwood.WWInteractable.Kind.Travel; exit.prompt = "Go outside"; exit.radius = 1.3f; exit.targetScene = "Village_Main"; exit.targetSpawn = "Mender";
            Spawn("Door", new Vector3(0, 0.05f, -D * 0.5f + 2.1f), 0f);
            Zone("The Mender's Home", Vector3.zero, 8f, "A cozy home filled with warmth and hope", 0);
            Interact("Fireplace", new Vector3(W * 0.5f - 1.8f, 0, 0), "Warm your paws", "Ahh... toasty! The fire crackles happily.", Wickwood.WWInteractable.Kind.Message, null, 1.8f);
            Interact("Pie", tc + new Vector3(0, 0, -1.0f), "Sniff the pie", "Mmm, warm berry pie! The Mender must be baking for Big Sun's party.", Wickwood.WWInteractable.Kind.Message, null, 1.6f);
            Interact("Sewing", sw + new Vector3(0.4f, 0, 0.8f), "Look closer", "Spools of every colour! The Mender can stitch, patch and mend anything.", Wickwood.WWInteractable.Kind.Message, null, 1.6f);
            Interact("Books", sc + new Vector3(1.1f, 0, 0), "Read a book", "\"The Tale of the Lantern Tree\"... a story for another day.", Wickwood.WWInteractable.Kind.Message, null, 1.5f);
            Finish(env);
            Player(new Vector3(0, 0.05f, -D * 0.5f + 2.1f), 0f, true);
            Save(s, "Cottage_Interior");
        }
    }
}
