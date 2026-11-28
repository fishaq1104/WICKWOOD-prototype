// Wickwood - builds the opening cinematic "The Unstitched Threads" (WWOpening) into Village_Main.
// Menu: Wickwood > Opening > Build Opening Cinematic      (safe to re-run: it replaces only Gameplay/Opening)
//
//   Gameplay/Opening : the friends who stand round Big Sun in the cinematic (Bramble, Fen, Pip, Rook, two villagers),
//                      the Mender's mending spot outside the cottage (blanket, sewing basket, patchwork), the golden
//                      needle, sparkles, the golden-thread material and the cinematic camera.
// After building, move the friends or the "Mender_Seat" gizmo in the Scene view to adjust the shots.
using System.Collections.Generic;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using G = Wickwood.EditorTools.WWMeshGen;

namespace Wickwood.EditorTools
{
    public static class WWOpeningBuild
    {
        const string SceneDir = "Assets/_Wickwood/Scenes/";
        static string MeshDir => WWPaths.Models + "/Opening";
        static Material Static => WWMat.Get("M_Palette");
        static readonly string[] Friends = { "Bramble", "Fen", "Pip", "Rook", "Res_BeeGold", "Res_Gardener" }; // 0 and 1 argue

        [MenuItem("Wickwood/Opening/Build Opening Cinematic")]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string log = Build();
            Debug.Log("[Wickwood] Opening cinematic built. " + log + "\nStart a New Adventure from MainMenu to watch it.");
        }

        static Vector3 Ground(Vector3 p, Transform ignore = null)
        {
            float best = float.MinValue;
            foreach (var h in Physics.RaycastAll(p + Vector3.up * 8f, Vector3.down, 16f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.normal.y < 0.6f) continue;
                if (ignore && h.collider.transform.IsChildOf(ignore)) continue;
                if (h.collider.GetComponentInParent<WWPlayerController>() || h.collider.GetComponentInParent<WWCompanionFollow>()) continue;
                best = Mathf.Max(best, h.point.y);
            }
            if (best > float.MinValue) return new Vector3(p.x, best + 0.02f, p.z);
            var t = Object.FindFirstObjectByType<Terrain>(); if (t) p.y = t.SampleHeight(p) + t.transform.position.y + 0.02f;
            return p;
        }
        static GameObject Place(string prefabRel, Transform parent, Vector3 pos, Quaternion rot, float scale = 1f)
        {
            var pf = WWAssets.LoadPrefab(prefabRel);
            if (pf == null) { Debug.LogWarning("[Wickwood] missing prefab " + prefabRel); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            go.transform.SetPositionAndRotation(pos, rot); go.transform.localScale *= scale;
            return go;
        }
        static ParticleSystem Particles(Transform parent, string name, string mat, Vector2 life, Vector2 size, Vector2 speed, float gravity, int max)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = WWMat.Get(mat); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            var main = ps.main; main.loop = true; main.playOnAwake = true; main.maxParticles = max; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y); main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y); main.gravityModifier = gravity;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.82f, 0.4f), new Color(1f, 0.97f, 0.8f));
            var em = ps.emission; em.rateOverTime = 0f;                          // emitted by the script
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.15f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.1f), new GradientAlphaKey(1, 0.6f), new GradientAlphaKey(0, 1) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            return ps;
        }

        public static string Build()
        {
            WWPaths.Ensure(MeshDir);
            // the old two-scene version used an "Opening" scene: it is no longer part of the game
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == SceneDir + "Opening.unity"); EditorBuildSettings.scenes = scenes.ToArray();

            var scene = EditorSceneManager.OpenScene(SceneDir + "Village_Main.unity");
            Physics.SyncTransforms();
            var gameplay = GameObject.Find("Gameplay");
            var old = gameplay ? gameplay.transform.Find("Opening") : GameObject.Find("Opening")?.transform; if (old) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject("Opening").transform; if (gameplay) root.SetParent(gameplay.transform, false);
            var op = root.gameObject.AddComponent<WWOpening>();

            // ---- Big Sun
            var bigSunGo = GameObject.Find("Environment/Landmarks/Big_Sun/Big_Sun") ?? GameObject.Find("Big_Sun");
            Transform bigSun = bigSunGo ? bigSunGo.transform : null;
            Transform head = null;
            if (bigSun) foreach (var t in bigSun.GetComponentsInChildren<Transform>(true)) if (t.name == "Big_Sun_Head") { head = t; break; }
            Vector3 C = bigSun ? bigSun.position : Vector3.zero;
            op.bigSun = bigSun; op.bigSunHead = head;

            // ---- the normal characters (hidden while the cinematic's friends stand round Big Sun)
            var charPrefabs = new HashSet<GameObject>();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { WWPaths.Prefabs + "/Characters" }))
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (pf && pf.name != "Wick" && pf.name != "Hero_Placeholder") charPrefabs.Add(pf);
            }
            var real = new List<GameObject>();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.IsChildOf(root) || !PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)) continue;
                var src = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject);
                if (src && charPrefabs.Contains(src) && t.gameObject.activeSelf && t.GetComponentInParent<WWPlayerController>() == null) real.Add(t.gameObject);
            }
            op.realCast = real.ToArray();

            // ---- the friends in a ring round Big Sun, facing it (character fronts are -Z); Bramble and Fen side by side
            var castRoot = new GameObject("Friends_Round_Big_Sun").transform; castRoot.SetParent(root, false);
            var door = FindSpawn(WWOpening.ArrivalSpawn);
            Vector3 toHome = door ? Vector3.ProjectOnPlane(door.position - C, Vector3.up).normalized : Vector3.forward;
            float baseAngle = Mathf.Atan2(toHome.x, toHome.z) * Mathf.Rad2Deg + 180f;          // Bramble and Fen on the far side from the cottage
            var cast = new List<Transform>();
            for (int i = 0; i < Friends.Length; i++)
            {
                // Bramble and Fen close together (they argue), the others spread round the rest of the ring
                float[] ang = { -16f, 16f, 80f, 140f, 220f, 280f };
                float a = (baseAngle + ang[i]) * Mathf.Deg2Rad, rad = i < 2 ? 4.4f : 4.8f;
                var p = Ground(C + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * rad, bigSun);
                var go = Place("Characters/" + Friends[i], castRoot, p, Quaternion.LookRotation(Vector3.ProjectOnPlane(p - C, Vector3.up)));
                if (!go) continue;
                go.name = "Cinematic_" + Friends[i];
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                foreach (var mb in go.GetComponentsInChildren<WWInteractable>(true)) mb.enabled = false;
                go.SetActive(false);
                cast.Add(go.transform);
            }
            op.cast = cast.ToArray();

            // ---- the Mender's mending spot: beside the path outside the cottage, facing Big Sun
            Vector3 doorPos = door ? door.position : new Vector3(-11.9f, 2f, 30.1f);
            Vector3 doorFwd = door ? door.forward : new Vector3(0.66f, 0, -0.75f).normalized;
            Vector3 doorRight = Vector3.Cross(Vector3.up, doorFwd);
            var seat = new GameObject("Mender_Seat").transform; seat.SetParent(root, false);
            seat.position = Ground(doorPos + doorRight * 2.6f + doorFwd * 1.4f);
            var toSun = Vector3.ProjectOnPlane(C - seat.position, Vector3.up); seat.rotation = Quaternion.LookRotation(toSun.sqrMagnitude > 0.01f ? toSun : doorFwd);
            op.seat = seat;
            var props = new GameObject("Mending_Spot").transform; props.SetParent(root, false); props.position = seat.position; props.rotation = seat.rotation;
            Place("Props/Picnic_Blanket", props, seat.position + Vector3.up * 0.01f, seat.rotation);
            var md = new WWModel { palette = Static };
            Vector3 bk = seat.right * 1.1f + seat.forward * 0.2f;
            md.Add(G.Lathe(new[] { new Vector2(0, 0), new Vector2(0.28f, 0), new Vector2(0.28f, 0), new Vector2(0.34f, 0.26f), new Vector2(0.34f, 0.26f), new Vector2(0, 0.24f) }, 16), bk, Vector3.zero, Vector3.one, "hay");
            md.Add(G.Torus(0.24f, 0.025f, 18, 6, 180f), bk + Vector3.up * 0.26f, new Vector3(0, seat.eulerAngles.y, 90), Vector3.one, "wood");
            string[] yarn = { "flower_red", "flower_blue", "leaf_gold", "leaf_mint", "flower_pink" };
            for (int i = 0; i < 5; i++) md.Add(G.Icosphere(2), bk + new Vector3((i % 3 - 1) * 0.12f, 0.28f + (i / 3) * 0.07f, (i % 2) * 0.12f - 0.06f), Vector3.zero, Vector3.one * 0.1f, yarn[i]);
            for (int x = 0; x < 3; x++) for (int z = 0; z < 2; z++)
                md.Add(G.Box(new Vector3(0.18f, 0.015f, 0.18f)), seat.forward * (0.75f + z * 0.18f) + seat.right * (-0.18f + x * 0.18f) + Vector3.up * 0.03f, new Vector3(0, seat.eulerAngles.y, 0), Vector3.one, yarn[(x + z * 2) % yarn.Length], false);
            for (int i = 0; i < 3; i++) md.Add(G.Cylinder(0.04f, 0.04f, 0.09f, 10), seat.right * (-1.0f + i * 0.14f) + seat.forward * 0.5f + Vector3.up * 0.05f, Vector3.zero, Vector3.one, yarn[i + 1]);
            var bodyGo = md.Build("Mending_Basket_And_Patchwork", MeshDir, ColliderKind.None); bodyGo.transform.SetParent(props, false); bodyGo.transform.position = seat.position;
            op.mendingProps = props.gameObject;

            // ---- the golden needle (with its own little light)
            var nm = new WWModel { palette = Static };
            var gold = WWMat.Get("M_Glow_Gold");
            nm.AddMat(G.Cylinder(0.014f, 0.014f, 0.34f, 8), Vector3.zero, Vector3.zero, Vector3.one, gold);
            nm.AddMat(G.Cone(0.014f, 0.07f, 8), new Vector3(0, 0.34f, 0), Vector3.zero, Vector3.one, gold);
            nm.AddMat(G.Torus(0.025f, 0.008f, 12, 5), new Vector3(0, -0.02f, 0), new Vector3(0, 0, 90), Vector3.one, gold);
            var needle = nm.Build("Golden_Needle", MeshDir, ColliderKind.None); needle.transform.SetParent(root, false);
            var nl = new GameObject("Light"); nl.transform.SetParent(needle.transform, false); var l = nl.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.8f, 0.4f); l.intensity = 2f; l.range = 2.5f; l.shadows = LightShadows.None;
            needle.SetActive(false);
            op.needle = needle.transform;

            // ---- sparkles: snap bursts / magic, and the soft glow drifting off the threads
            op.sparks = Particles(root, "Sparks", "M_P_Sparkle", new Vector2(0.6f, 1.2f), new Vector2(0.05f, 0.14f), new Vector2(1f, 3f), 0.6f, 800);
            op.threadGlow = Particles(root, "Thread_Glow", "M_P_Magic", new Vector2(1.0f, 1.8f), new Vector2(0.04f, 0.1f), new Vector2(0.05f, 0.2f), -0.05f, 600);
            op.threadMat = WWMat.Make("M_Op_Thread", new Color(1f, 0.82f, 0.38f), 0.2f, null, null, new Color(1f, 0.72f, 0.25f) * 3.5f);

            // ---- the cinematic camera (switched on only while the cinematic plays)
            var cmGo = new GameObject("CM_Opening"); cmGo.transform.SetParent(root, false);
            var cm = cmGo.AddComponent<CinemachineCamera>();
            var lens = cm.Lens; lens.FieldOfView = 44f; lens.NearClipPlane = 0.05f; lens.FarClipPlane = 600f; cm.Lens = lens;
            cmGo.SetActive(false);
            op.cmCam = cm;
            op.font = null; // the standard TextMeshPro font: it has every letter the subtitles need

            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            return "Village_Main: " + cast.Count + " friends round Big Sun" + (bigSun ? "" : " (Big Sun NOT found)") + (head ? "" : " (Big Sun's head not found: it won't droop)") +
                   ", " + real.Count + " village characters hidden during it, Mender's seat at " + seat.position.ToString("F1") + (door ? "" : " (door spawn 'Mender' NOT found)");
        }

        static Transform FindSpawn(string id)
        {
            foreach (var sp in Object.FindObjectsByType<WWSpawnPoint>(FindObjectsSortMode.None)) if (sp.id == id) return sp.transform;
            return null;
        }
    }
}
