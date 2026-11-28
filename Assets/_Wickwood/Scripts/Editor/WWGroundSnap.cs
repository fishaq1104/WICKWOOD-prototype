// Wickwood - snaps small scenery (flowers, bushes, pots, props, pumpkins...) onto whatever is underneath it:
// terrain, floors, planters or tables. Runs automatically after every build; also available from the menu.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Wickwood.EditorTools
{
    public static class WWGroundSnap
    {
        [MenuItem("Wickwood/Phase 6/Snap Small Objects To Ground (open scene)")]
        public static void Menu()
        {
            int n = SnapScene();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[Wickwood] Snapped " + n + " objects to the ground.");
        }

        static readonly string[] Skip = { "Lily_Pad", "Lantern_Hanging", "Hanging_Plant", "Bee", "Butterfly", "Bridge", "River", "Spring", "Pond_Water", "Stepping_Stone", "Sunseed" };

        static Bounds RenderBounds(GameObject g, out bool ok)
        {
            ok = false; var b = new Bounds();
            foreach (var r in g.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || !r.enabled || r.GetComponentInParent<Wickwood.WWSway>() != null && r.GetComponentInParent<Wickwood.WWSway>().gameObject != g) continue;
                if (!ok) { b = r.bounds; ok = true; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        /// Highest solid surface under (x,z) below 'fromY', ignoring 'self'.
        public static float Surface(Vector3 p, float fromY, Transform self, float maxY = float.MaxValue)
        {
            float best = float.NaN;
            foreach (var h in Physics.RaycastAll(new Vector3(p.x, fromY, p.z), Vector3.down, 80f, ~(1 << 2), QueryTriggerInteraction.Ignore))
            {
                if (self != null && h.collider.transform.IsChildOf(self)) continue;
                if (h.point.y > maxY) continue; // something above the object's base (a crate stacked on it, a table it is tucked under)
                if (h.collider.GetComponentInParent<CharacterController>() != null) continue;
                if (float.IsNaN(best) || h.point.y > best) best = h.point.y;
            }
            return best;
        }

        public static int SnapScene(float maxHeight = 2.6f)
        {
            Physics.SyncTransforms();
            var env = GameObject.Find("Environment");
            if (env == null) return 0;
            // every prefab instance root under Environment (nested ones too), smallest objects last so they land on tables/planters
            var roots = new List<(GameObject g, Bounds b)>();
            foreach (var t in env.GetComponentsInChildren<Transform>(true))
            {
                if (!PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)) continue;
                var n = t.name;
                bool skip = false; foreach (var s in Skip) if (n.Contains(s)) { skip = true; break; }
                if (skip) continue;
                var b = RenderBounds(t.gameObject, out bool ok);
                if (!ok || b.size.y > maxHeight || b.size.y < 0.05f) continue;
                roots.Add((t.gameObject, b));
            }
            int moved = 0;
            foreach (var (g, b0) in roots.OrderBy(x => x.b.min.y).ThenByDescending(x => x.b.size.x * x.b.size.z)) // lowest first, so stacked things land on what is below
            {
                Physics.SyncTransforms();
                var b = RenderBounds(g, out _);
                var c = g.transform.position;
                if (c.x < b.min.x || c.x > b.max.x || c.z < b.min.z || c.z > b.max.z) c = b.center;
                float fr = Mathf.Min(0.3f, Mathf.Min(b.extents.x, b.extents.z) * 0.5f);
                float hi = float.NaN, lo = float.NaN;
                foreach (var p in new[] { c, c + new Vector3(fr, 0, 0), c + new Vector3(-fr, 0, 0), c + new Vector3(0, 0, fr), c + new Vector3(0, 0, -fr) })
                {
                    float s = Surface(p, b.max.y + 3f, g.transform, b.min.y + Mathf.Clamp(b.size.y * 0.5f, 0.2f, 0.45f));
                    if (float.IsNaN(s)) continue;
                    hi = float.IsNaN(hi) ? s : Mathf.Max(hi, s); lo = float.IsNaN(lo) ? s : Mathf.Min(lo, s);
                }
                if (float.IsNaN(hi)) continue;
                float target = hi - Mathf.Min(0.05f, b.size.y * 0.06f);   // tuck in slightly so nothing hovers on slopes
                float delta = target - b.min.y;
                if (Mathf.Abs(delta) < 0.03f || Mathf.Abs(delta) > 1.5f) continue;
                Undo.RecordObject(g.transform, "Snap to ground");
                g.transform.position += Vector3.up * delta;
                moved++;
            }
            return moved;
        }
    }
}
