// Wickwood - stages the cast in the world following the Glow One script.
// Threadwell Green: Bramble, Fen and Pip around Big Sun; Rook at the compost heap; Bee Dispute residents by the hive;
// Muddy Path residents on the path past the compost. Wick follows the Mender in every gameplay scene.
// Re-runnable: it replaces only the objects it created. Menu: Wickwood > Characters > Place Cast.
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Wickwood.EditorTools
{
    public static class WWCast
    {
        static readonly string[] Gameplay = { "Village_Main", "Garden_Area", "Greenhouse_Area", "Forest_Area", "Cottage_Interior" };

        struct Spot { public string prefab, line; public Vector2 pos, look; public Spot(string p, Vector2 at, Vector2 lookAt, string l) { prefab = p; pos = at; look = lookAt; line = l; } }

        static readonly Spot[] Village =
        {
            new Spot("Bramble", new Vector2(-4.3f, 3.6f), new Vector2(0, 0),        "Bramble: “I was going to water it. I just haven’t got to it yet.”"),
            new Spot("Fen",     new Vector2(3.4f, 4.4f),  new Vector2(-3.5f, 3.5f), "Fen: “I was afraid Big Sun would wilt. Everyone in Threadwell Green cares about Big Sun.”"),
            new Spot("Pip",     new Vector2(4.9f, 0.6f),  new Vector2(-3, 3),       "Pip: “I heard Fen ask Bramble about Big Sun. Bramble looked upset and went quiet.”"),
            new Spot("Rook",    new Vector2(10.3f, -15.0f), new Vector2(6, -18),    "Rook: “I’ve been near the compost, but those tracks don’t prove I had anything to do with Big Sun.”"),
            new Spot("Res_Gardener", new Vector2(-10.9f, -14.6f), new Vector2(-12.2f, -13.3f), "“The bees keep coming near my flowers. I think someone should move the hive.”"),
            new Spot("Res_BeeGold",  new Vector2(-12.2f, -13.3f), new Vector2(-10.9f, -14.6f), "“The hive helps the garden. I don’t want it moved without talking about it.”"),
            new Spot("Res_PathPlum", new Vector2(13.6f, -21.0f), new Vector2(15.2f, -21.5f),  "“The path is muddy again. Someone needs to fix it.”"),
            new Spot("Res_BeeBlue",  new Vector2(15.2f, -21.5f), new Vector2(13.6f, -21.0f),  "“I tried to clear it, but the rain made it worse.”"),
        };

        static float Ground(Vector3 p, Terrain t)
        {
            float th = t ? t.SampleHeight(p) + t.transform.position.y : 0f;
            var hits = Physics.RaycastAll(new Vector3(p.x, th + 6f, p.z), Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore);
            float best = th;
            foreach (var h in hits) if (h.point.y <= th + 0.6f && h.point.y > best) best = h.point.y; // paths / plaza sit a little above the terrain
            return best;
        }

        static Vector3 Free(Vector3 p, Terrain t, float r)
        {
            for (int ring = 0; ring < 8; ring++)
                for (int k = 0; k < (ring == 0 ? 1 : 8); k++)
                {
                    var q = p + Quaternion.Euler(0, k * 45f, 0) * Vector3.forward * (ring * 0.25f);
                    q.y = Ground(q, t);
                    bool blocked = false;
                    foreach (var c in Physics.OverlapCapsule(q + Vector3.up * (r + 0.05f), q + Vector3.up * 0.6f, r, ~0, QueryTriggerInteraction.Ignore))
                        if (!(c is TerrainCollider) && c.bounds.max.y > q.y + 0.12f) { blocked = true; break; }
                    if (!blocked) return q;
                }
            p.y = Ground(p, t); return p;
        }

        [MenuItem("Wickwood/Characters/Place Cast")]
        public static void Menu() { Debug.Log("[Wickwood] " + PlaceAll()); }

        public static string PlaceAll()
        {
            var log = new StringBuilder();
            foreach (var name in Gameplay)
            {
                var scene = EditorSceneManager.OpenScene("Assets/_Wickwood/Scenes/" + name + ".unity");
                var pc = Object.FindFirstObjectByType<Wickwood.WWPlayerController>();
                if (pc == null) { log.Append(name + ": no player; "); continue; }
                Physics.SyncTransforms();
                var terrain = Object.FindFirstObjectByType<Terrain>();

                // ---- Wick, the companion
                var parent = pc.transform.parent;
                var old = parent ? parent.Find("Wick_Companion") : GameObject.Find("Wick_Companion")?.transform; if (old) Object.DestroyImmediate(old.gameObject);
                var wick = (GameObject)PrefabUtility.InstantiatePrefab(WWAssets.LoadPrefab("Characters/Wick"), parent);
                wick.name = "Wick_Companion";
                wick.transform.position = pc.transform.position + pc.transform.right * 0.8f + Vector3.up * 0.2f;
                var f = wick.AddComponent<Wickwood.WWCompanionFollow>(); f.target = pc.transform;
                wick.GetComponent<Collider>().enabled = false; // the companion never blocks the camera or the player
                log.Append(name + ": Wick");

                // ---- residents (village only)
                if (name == "Village_Main")
                {
                    var env = GameObject.Find("Environment");
                    var grp = env.transform.Find("Characters"); if (grp) Object.DestroyImmediate(grp.gameObject);
                    grp = new GameObject("Characters").transform; grp.SetParent(env.transform, false);
                    int n = 0;
                    foreach (var s in Village)
                    {
                        var pf = WWAssets.LoadPrefab("Characters/" + s.prefab); if (pf == null) { log.Append(" missing " + s.prefab); continue; }
                        var p = Free(new Vector3(s.pos.x, 0, s.pos.y), terrain, 0.28f);
                        var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, grp);
                        go.transform.position = p;
                        var toLook = new Vector3(s.look.x, p.y, s.look.y) - p;
                        go.transform.rotation = Quaternion.LookRotation(-toLook.normalized); // fronts are -Z
                        var talk = new GameObject("Talk"); talk.transform.SetParent(go.transform, false);
                        var it = talk.AddComponent<Wickwood.WWInteractable>();
                        it.kind = Wickwood.WWInteractable.Kind.Bounce; it.prompt = "Talk"; it.message = s.line; it.radius = 2.0f; it.animated = go.transform;
                        Physics.SyncTransforms(); n++;
                        log.Append(" | " + s.prefab + " " + p.ToString("F1"));
                    }
                }
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
                log.Append("; ");
            }
            return log.ToString();
        }
    }
}
