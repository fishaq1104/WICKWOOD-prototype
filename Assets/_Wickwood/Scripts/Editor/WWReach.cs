// Wickwood - reachability test. Builds a temporary navigation map sized like the player (radius, height, step,
// slope) and checks every interaction and door can be walked to from the arrival point. Nothing is saved.
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Wickwood.EditorTools
{
    public static class WWReach
    {
        [MenuItem("Wickwood/Phase 6/Reachability Test (all scenes)")]
        public static void Menu() { Debug.Log(RunAll()); }

        public static string RunAll()
        {
            var sb = new StringBuilder();
            foreach (var b in EditorBuildSettings.scenes)
            {
                var sc = EditorSceneManager.OpenScene(b.path);
                if (sc.name == "MainMenu") continue;
                sb.Append(Run(sc.name));
            }
            return sb.ToString();
        }

        public static string Run(string scene)
        {
            var sb = new StringBuilder();
            var pc = Object.FindFirstObjectByType<Wickwood.WWPlayerController>();
            if (pc == null) return scene + ": no player\n";
            var cc = pc.GetComponent<CharacterController>();
            var settings = NavMesh.CreateSettings();
            settings.agentRadius = cc.radius; settings.agentHeight = cc.height; settings.agentClimb = cc.stepOffset; settings.agentSlope = cc.slopeLimit;
            settings.minRegionArea = 1f;
            var sources = new List<NavMeshBuildSource>();
            var bounds = new Bounds(Vector3.zero, new Vector3(400, 200, 400));
            NavMeshBuilder.CollectSources(bounds, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
            sources.RemoveAll(s => s.component != null && (s.component.GetComponentInParent<CharacterController>() != null || (s.component is Collider c && c.isTrigger)));
            var data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            var inst = NavMesh.AddNavMeshData(data);
            try
            {
                var starts = new List<(string id, Vector3 p)>();
                foreach (var sp in Object.FindObjectsByType<Wickwood.WWSpawnPoint>(FindObjectsSortMode.None)) starts.Add((sp.id, sp.transform.position));
                if (!NavMesh.SamplePosition(pc.transform.position, out var startHit, 2f, NavMesh.AllAreas)) return scene + ": player start is not on walkable ground\n";
                int ok = 0, bad = 0;
                var path = new NavMeshPath();
                foreach (var it in Object.FindObjectsByType<Wickwood.WWInteractable>(FindObjectsSortMode.None))
                {
                    bool reached = false; float bestGap = 99;
                    // try points around the interaction within its reach radius
                    for (int k = 0; k < 12 && !reached; k++)
                    {
                        float a = k / 12f * Mathf.PI * 2f;
                        var target = it.transform.position + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * it.radius * 0.6f;
                        if (!NavMesh.SamplePosition(target, out var th, it.radius, NavMesh.AllAreas)) continue;
                        if (!NavMesh.CalculatePath(startHit.position, th.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                        float gap = Vector3.Distance(new Vector3(th.position.x, it.transform.position.y, th.position.z), it.transform.position);
                        bestGap = Mathf.Min(bestGap, gap);
                        if (gap <= it.radius) reached = true;
                    }
                    if (reached) ok++; else { bad++; sb.Append($"  CAN'T REACH: {it.name} ({it.prompt}) at {it.transform.position:F1}, closest {bestGap:F1} m\n"); }
                }
                foreach (var (id, p) in starts)
                {
                    if (!NavMesh.SamplePosition(p, out var sh, 1.5f, NavMesh.AllAreas)) { bad++; sb.Append($"  ARRIVAL '{id}' is not on walkable ground\n"); continue; }
                    if (!NavMesh.CalculatePath(startHit.position, sh.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) { bad++; sb.Append($"  ARRIVAL '{id}' is cut off from the start\n"); }
                }
                // water: is any walkable area under the water surface?
                int wet = 0;
                foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                {
                    var m = r.sharedMaterial; if (m == null || m.shader == null || !m.shader.name.Contains("StylizedWater")) continue;
                    var wb = r.bounds;
                    for (int i = 0; i < 400; i++)
                    {
                        var q = new Vector3(Random.Range(wb.min.x, wb.max.x), wb.max.y, Random.Range(wb.min.z, wb.max.z));
                        if (!Physics.Raycast(q + Vector3.up * 0.05f, Vector3.down, out _, 0.1f) && NavMesh.SamplePosition(q, out var wh, 0.8f, NavMesh.AllAreas) && wh.position.y < wb.max.y - 0.35f)
                        {
                            // check it is really under this water surface, and reachable from the start
                            if (NavMesh.CalculatePath(startHit.position, wh.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete) { wet++; if (wet <= 12 && wet % 3 == 1) sb.Append($"  WALK INTO WATER: {r.name} near {wh.position:F1}\n"); }
                        }
                    }
                }
                sb.Insert(0, $"{scene}: {ok} interactions reachable, {bad} problems, {wet} underwater spots reachable\n");
            }
            finally { NavMesh.RemoveNavMeshData(inst); Object.DestroyImmediate(data); }
            return sb.ToString();
        }
    }
}
