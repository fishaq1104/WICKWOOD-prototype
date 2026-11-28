// Wickwood - scene quality audit. Wickwood > Phase 6 > Audit All Scenes.
// Checks every scene for problems that matter no matter which art is used, and writes a report to
// Assets/_Wickwood/QA/Audit_Report.md. Safe to run any time: it only reads scenes, it never changes them.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Wickwood.EditorTools
{
    public static class WWAudit
    {
        public class Issue { public string scene, kind, obj, detail; public Vector3 pos; public int severity; } // 2 = must fix, 1 = should fix, 0 = info

        [MenuItem("Wickwood/Phase 6/Audit All Scenes")]
        public static void AuditAllMenu() { var r = AuditAll(); EditorUtility.DisplayDialog("Wickwood audit", Summary(r), "OK"); }

        public static List<Issue> AuditAll()
        {
            var issues = new List<Issue>();
            var stats = new StringBuilder();
            string start = EditorSceneManager.GetActiveScene().path;
            foreach (var b in EditorBuildSettings.scenes)
            {
                var sc = EditorSceneManager.OpenScene(b.path);
                issues.AddRange(AuditScene(sc.name, stats));
            }
            if (!string.IsNullOrEmpty(start)) EditorSceneManager.OpenScene(start);
            WriteReport(issues, stats.ToString());
            return issues;
        }

        public static string Summary(List<Issue> r) =>
            $"Must fix: {r.Count(i => i.severity == 2)}\nShould fix: {r.Count(i => i.severity == 1)}\nInfo: {r.Count(i => i.severity == 0)}\n\nReport: Assets/_Wickwood/QA/Audit_Report.md";

        static string PathOf(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }

        static Issue I(List<Issue> l, string scene, int sev, string kind, Object o, string detail, Vector3 pos)
        {
            var i = new Issue { scene = scene, severity = sev, kind = kind, obj = o is Component c ? PathOf(c.transform) : o is GameObject g ? PathOf(g.transform) : o ? o.name : "-", detail = detail, pos = pos };
            l.Add(i); return i;
        }

        static GameObject PrefabRoot(GameObject g)
        {
            var r = PrefabUtility.GetNearestPrefabInstanceRoot(g);
            return r != null ? r : g;
        }

        public static List<Issue> AuditScene(string scene, StringBuilder stats)
        {
            var L = new List<Issue>();
            var all = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Physics.SyncTransforms();
            const int Mask = ~(1 << 2); // everything except Ignore Raycast
            bool IsPlayer(Collider c) => c.GetComponentInParent<CharacterController>() != null || c.GetComponentInParent<Wickwood.WWPlayerController>() != null;
            // highest solid surface under p (terrain, floors, beds, tables...), ignoring 'self'
            float SurfaceBelow(Vector3 p, float fromY, Transform self, float maxY = float.MaxValue)
            {
                var hits = Physics.RaycastAll(new Vector3(p.x, fromY, p.z), Vector3.down, 60f, Mask, QueryTriggerInteraction.Ignore);
                float best = float.NaN;
                foreach (var h in hits)
                {
                    if (self != null && h.collider.transform.IsChildOf(self)) continue;
                    if (IsPlayer(h.collider)) continue;
                    if (h.point.y > maxY) continue;
                    if (float.IsNaN(best) || h.point.y > best) best = h.point.y;
                }
                return best;
            }
            // can the player capsule stand at p?
            bool Free(Vector3 p)
            {
                var a = p + Vector3.up * 0.33f; var b = p + Vector3.up * 0.8f;
                foreach (var c in Physics.OverlapCapsule(a, b, 0.27f, Mask, QueryTriggerInteraction.Ignore))
                    if (!(c is TerrainCollider) && !IsPlayer(c)) return false;
                return true;
            }
            Collider Blocker(Vector3 p)
            {
                var a = p + Vector3.up * 0.33f; var b = p + Vector3.up * 0.8f;
                foreach (var c in Physics.OverlapCapsule(a, b, 0.27f, Mask, QueryTriggerInteraction.Ignore))
                    if (!(c is TerrainCollider) && !IsPlayer(c)) return c;
                return null;
            }

            // ---------- 1. broken references
            foreach (var g in all)
            {
                int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(g);
                if (missing > 0) I(L, scene, 2, "Missing script", g, missing + " missing script(s)", g.transform.position);
                if (PrefabUtility.IsPrefabAssetMissing(g)) I(L, scene, 2, "Missing prefab", g, "prefab asset was deleted", g.transform.position);
                var mf = g.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh == null) I(L, scene, 2, "Missing mesh", g, "MeshFilter has no mesh", g.transform.position);
                var mr = g.GetComponent<Renderer>();
                if (mr != null && !(mr is ParticleSystemRenderer))
                    foreach (var m in mr.sharedMaterials)
                    {
                        if (m == null) { I(L, scene, 2, "Missing material", g, "empty material slot", g.transform.position); break; }
                        if (m.shader == null || m.shader.name.Contains("InternalErrorShader") || !m.shader.isSupported) { I(L, scene, 2, "Broken shader", g, m.name + " shader " + (m.shader ? m.shader.name : "null"), g.transform.position); break; }
                    }
                var mc = g.GetComponent<MeshCollider>();
                if (mc != null && mc.sharedMesh == null) I(L, scene, 2, "Missing collider mesh", g, "MeshCollider has no mesh", g.transform.position);
            }
            foreach (var it in Object.FindObjectsByType<Wickwood.WWInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (it.kind == Wickwood.WWInteractable.Kind.Travel && string.IsNullOrEmpty(it.targetScene)) I(L, scene, 2, "Door goes nowhere", it, "Travel without target scene", it.transform.position);
                if (it.kind != Wickwood.WWInteractable.Kind.Travel && string.IsNullOrEmpty(it.message) && it.kind == Wickwood.WWInteractable.Kind.Message) I(L, scene, 1, "Empty message", it, "interaction shows nothing", it.transform.position);
            }

            // ---------- 2. floating / sunken scenery (measured against whatever is underneath: terrain, floors, beds, tables)
            var checkedRoots = new HashSet<GameObject>();
            var envRoot = GameObject.Find("Environment");
            if (envRoot != null)
                foreach (var r in envRoot.GetComponentsInChildren<Renderer>())
                {
                    if (r is ParticleSystemRenderer || r.GetComponentInParent<Terrain>() != null) continue;
                    var root = PrefabRoot(r.gameObject);
                    if (!checkedRoots.Add(root)) continue;
                    string n = root.name;
                    if (n.Contains("Lily_Pad") || n.Contains("Lantern_Hanging") || n.Contains("Hanging_Plant") || n.Contains("River") || n.Contains("Pond") || n.Contains("Spring") || n.Contains("Bridge") || n.Contains("Bee") || n.Contains("Butterfly")) continue;
                    if (n == "Ceiling" || n.StartsWith("Wall_") || n == "Floor" || n.StartsWith("Greenhouse_Glass") || n.StartsWith("Greenhouse_Frame") || n.StartsWith("Trim_")) continue;
                    if (root.GetComponentInParent<Wickwood.WWSway>() != null) continue;
                    var rs = root.GetComponentsInChildren<Renderer>().Where(x => !(x is ParticleSystemRenderer) && x.enabled && x.GetComponentInParent<Wickwood.WWSway>() == null).ToArray();
                    if (rs.Length == 0) continue;
                    var b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds);
                    float lowest = float.MaxValue, highest = float.MinValue;
                    // sample under the base only (the pivot), not under a wide canopy
                    var c = root.transform.position;
                    if (c.x < b.min.x || c.x > b.max.x || c.z < b.min.z || c.z > b.max.z) c = b.center; // pivot outside the object (built in world space)
                    float fr = Mathf.Min(0.35f, Mathf.Min(b.extents.x, b.extents.z) * 0.5f);
                    float rayFrom = b.max.y + 3f, acceptBelow = b.min.y + (b.size.y > 3f ? b.size.y * 0.5f : Mathf.Clamp(b.size.y * 0.5f, 0.2f, 0.6f));
                    foreach (var p in new[] { c, c + new Vector3(fr, 0, 0), c + new Vector3(-fr, 0, 0), c + new Vector3(0, 0, fr), c + new Vector3(0, 0, -fr) })
                    {
                        float gy = SurfaceBelow(p, rayFrom, root.transform, acceptBelow); if (float.IsNaN(gy)) continue;
                        lowest = Mathf.Min(lowest, gy); highest = Mathf.Max(highest, gy);
                    }
                    if (lowest == float.MaxValue) { if (b.min.y > 0.3f) I(L, scene, 1, "Floating", root, "nothing underneath it", b.center); continue; }
                    float gap = b.min.y - highest;
                    float sink = lowest - b.min.y;
                    float tol = Mathf.Clamp(b.size.y * 0.06f, 0.08f, 0.25f);
                    if (gap > tol) I(L, scene, gap > 0.3f ? 2 : 1, "Floating", root, $"bottom is {gap:F2} m above the surface below", b.center);
                    if (sink > Mathf.Max(0.6f, b.size.y * 0.35f) && b.size.y > 0.4f) I(L, scene, 1, "Sunk", root, $"bottom is {sink:F2} m below the ground (size {b.size.y:F1} m)", b.center);
                }

            // ---------- 3. blockers: can the player stand at arrival points, reach every interaction, and walk the paths?
            var solids = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(c => !c.isTrigger && !(c is TerrainCollider) && c.enabled && !IsPlayer(c)).ToArray();
            foreach (var sp in Object.FindObjectsByType<Wickwood.WWSpawnPoint>(FindObjectsSortMode.None))
            {
                var p = sp.transform.position;
                float gy = SurfaceBelow(p, p.y + 1.5f, null);
                if (!float.IsNaN(gy)) p.y = gy;
                var bl = Blocker(p);
                if (bl != null) I(L, scene, 2, "Blocked spawn", sp, "player would appear inside " + PathOf(bl.transform), p);
                if (!float.IsNaN(gy) && sp.transform.position.y < gy - 0.3f) I(L, scene, 2, "Spawn underground", sp, $"spawn {sp.transform.position.y:F2} vs ground {gy:F2}", p);
            }
            foreach (var it in Object.FindObjectsByType<Wickwood.WWInteractable>(FindObjectsSortMode.None))
            {
                bool reachable = false;
                for (int ring = 0; ring < 3 && !reachable; ring++)
                    for (int k = 0; k < 16 && !reachable; k++)
                    {
                        float a = k / 16f * Mathf.PI * 2f; float d = it.radius * (0.35f + ring * 0.25f);
                        var p = it.transform.position + new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
                        float gy = SurfaceBelow(p, it.transform.position.y + 2.5f, null); if (float.IsNaN(gy)) continue;
                        p.y = gy;
                        if (gy > it.transform.position.y + 1.2f) continue; // that's the top of something, not the floor
                        if (Free(p)) reachable = true;
                    }
                if (!reachable) I(L, scene, 2, "Unreachable", it, "no free spot within reach (radius " + it.radius + ")", it.transform.position);
            }
            if (scene == "Village_Main")
            {
                var seen = new HashSet<GameObject>();
                foreach (var curve in WWLayout.Curves)
                    for (int i = 0; i < curve.Length; i++)
                    {
                        var p = curve[i]; float gy = SurfaceBelow(p, 40f, null); if (float.IsNaN(gy)) continue; p.y = gy;
                        var bl = Blocker(p);
                        if (bl == null) continue;
                        var root = PrefabRoot(bl.gameObject);
                        if (root.name.StartsWith("Bridge") || root.name.StartsWith("Travel_") || root.name.StartsWith("Flower_Gate")) continue;
                        if (seen.Add(root)) I(L, scene, 1, "Object on path", root, "blocks the walking path", p);
                    }
            }

            // ---------- 4. overlaps between big solid objects (trees in buildings etc.)
            var bigs = solids.Where(c => c.bounds.size.y > 1.6f).ToArray();
            var reported = new HashSet<string>();
            for (int a = 0; a < bigs.Length; a++)
                for (int b2 = a + 1; b2 < bigs.Length; b2++)
                {
                    var A = bigs[a]; var B = bigs[b2];
                    var ra = PrefabRoot(A.gameObject); var rb = PrefabRoot(B.gameObject);
                    if (ra == rb || A.transform.IsChildOf(rb.transform) || B.transform.IsChildOf(ra.transform)) continue;
                    if (!A.bounds.Intersects(B.bounds)) continue;
                    if (Physics.ComputePenetration(A, A.transform.position, A.transform.rotation, B, B.transform.position, B.transform.rotation, out _, out float dist) && dist > 0.25f)
                    {
                        string key = ra.GetInstanceID() < rb.GetInstanceID() ? ra.GetInstanceID() + "_" + rb.GetInstanceID() : rb.GetInstanceID() + "_" + ra.GetInstanceID();
                        if (!reported.Add(key)) continue;
                        bool building = ra.name.Contains("Shed") || ra.name.Contains("House") || ra.name.Contains("Home") || ra.name.Contains("Greenhouse") || rb.name.Contains("Shed") || rb.name.Contains("House") || rb.name.Contains("Home") || rb.name.Contains("Greenhouse") || ra.name.Contains("Treehouse") || rb.name.Contains("Treehouse");
                        I(L, scene, building ? 2 : 0, "Overlap", ra, $"intersects {rb.name} by {dist:F2} m", A.bounds.center);
                    }
                }

            // ---------- 5. budgets
            int lights = 0, shadowLights = 0;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) { if (l.type != LightType.Directional) { lights++; if (l.shadows != LightShadows.None) shadowLights++; } }
            long tris = 0; int rend = 0;
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)) { if (mf.sharedMesh == null) continue; var lod = mf.GetComponentInParent<LODGroup>(); if (lod != null && !mf.name.EndsWith("_LOD0")) continue; tris += mf.sharedMesh.triangles.Length / 3; rend++; }
            var mats = new HashSet<Material>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) foreach (var m in r.sharedMaterials) if (m) mats.Add(m);
            int ps = Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Length;
            stats.AppendLine($"| {scene} | {rend} | {tris / 1000}k | {mats.Count} | {lights} ({shadowLights} with shadows) | {ps} |");
            if (shadowLights > 4) I(L, scene, 1, "Too many shadow lights", null, shadowLights + " point lights cast shadows (each is expensive)", Vector3.zero);
            if (tris > 6000000) I(L, scene, 1, "Heavy scene", null, $"{tris / 1000}k triangles at full detail", Vector3.zero);
            if (Camera.main == null) I(L, scene, 2, "No camera", null, "scene has no MainCamera", Vector3.zero);
            if (Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null && Object.FindFirstObjectByType<Canvas>() != null) I(L, scene, 2, "No EventSystem", null, "UI buttons won't respond", Vector3.zero);
            return L;
        }

        static void WriteReport(List<Issue> issues, string stats)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Wickwood scene audit");
            sb.AppendLine($"Generated {System.DateTime.Now:yyyy-MM-dd HH:mm}. Re-run any time: Wickwood > Phase 6 > Audit All Scenes.\n");
            sb.AppendLine($"**Must fix:** {issues.Count(i => i.severity == 2)}  |  **Should fix:** {issues.Count(i => i.severity == 1)}  |  **Info:** {issues.Count(i => i.severity == 0)}\n");
            sb.AppendLine("## Scene budgets\n| Scene | Meshes | Triangles (full detail) | Materials | Point/spot lights | Particle systems |\n|---|---|---|---|---|---|");
            sb.Append(stats);
            foreach (var g in issues.GroupBy(i => i.scene))
            {
                sb.AppendLine($"\n## {g.Key}");
                foreach (var i in g.OrderByDescending(i => i.severity).ThenBy(i => i.kind))
                    sb.AppendLine($"- {(i.severity == 2 ? "**MUST**" : i.severity == 1 ? "should" : "info")} | {i.kind} | `{i.obj}` | {i.detail} | at ({i.pos.x:F1}, {i.pos.y:F1}, {i.pos.z:F1})");
            }
            WWPaths.Ensure(WWPaths.Root + "/QA");
            File.WriteAllText(WWPaths.Root + "/QA/Audit_Report.md", sb.ToString());
            AssetDatabase.ImportAsset(WWPaths.Root + "/QA/Audit_Report.md");
        }
    }
}
