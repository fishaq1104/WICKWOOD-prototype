// Wickwood - places the Glow One story in Threadwell Green: links each character, Big Sun and the checklist to their
// scenes in WWGlowOne, and adds the three physical clues from the script (watering can, compost tracks, shed footprints).
// Re-runnable: replaces only the "Story_Clues" group it creates. Menu: Wickwood > Characters > Place Story.
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using G = Wickwood.EditorTools.WWMeshGen;

namespace Wickwood.EditorTools
{
    public static class WWStoryPlace
    {
        static readonly (string obj, string id, string prompt)[] Links =
        {
            ("Environment/Characters/Bramble/Talk", "bramble", "Talk"), ("Environment/Characters/Fen/Talk", "fen", "Talk"),
            ("Environment/Characters/Pip/Talk", "pip", "Talk"), ("Environment/Characters/Rook/Talk", "rook", "Talk"),
            ("Environment/Characters/Res_Gardener/Talk", "bee", "Talk"), ("Environment/Characters/Res_BeeGold/Talk", "bee", "Talk"),
            ("Environment/Characters/Res_PathPlum/Talk", "mud", "Talk"), ("Environment/Characters/Res_BeeBlue/Talk", "mud", "Talk"),
        };

        static float Ground(float x, float z)
        {
            var t = Object.FindFirstObjectByType<Terrain>();
            float th = t ? t.SampleHeight(new Vector3(x, 0, z)) + t.transform.position.y : 0f;
            float best = th;
            foreach (var h in Physics.RaycastAll(new Vector3(x, th + 6f, z), Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore))
                if (h.point.y <= th + 0.5f && h.point.y > best) best = h.point.y;
            return best;
        }

        static Wickwood.WWInteractable Spot(Transform parent, string name, Vector3 pos, string prompt, string id, float radius)
        {
            var go = new GameObject("Interact_" + name); go.transform.SetParent(parent, false); go.transform.position = pos;
            var it = go.AddComponent<Wickwood.WWInteractable>(); it.prompt = prompt; it.radius = radius; it.kind = Wickwood.WWInteractable.Kind.Message; it.message = "Something here might be a clue…"; // fallback; the story scene plays first
            go.AddComponent<Wickwood.WWTalk>().id = id;
            var fx = WWAssets.LoadPrefab("VFX/VFX_SparkleBurst");
            if (fx != null) { var f = (GameObject)PrefabUtility.InstantiatePrefab(fx, go.transform); f.transform.localPosition = Vector3.up * 0.6f; it.effect = f.GetComponent<ParticleSystem>(); }
            return it;
        }

        /// A trail of little felt paw-prints between two points (each print sits on the ground).
        static void Trail(Transform parent, string name, Vector2 from, Vector2 to, int count, string col)
        {
            var md = new WWModel { palette = WWMat.Get("M_Palette") };
            var pad = G.Blob(41, 1, 0.08f, 2f); var toe = G.Icosphere(1);
            var dir = (to - from).normalized; var side = new Vector2(-dir.y, dir.x);
            float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
            for (int i = 0; i < count; i++)
            {
                var p2 = Vector2.Lerp(from, to, i / (float)(count - 1)) + side * ((i % 2 == 0) ? 0.14f : -0.14f);
                var p = new Vector3(p2.x, Ground(p2.x, p2.y) + 0.012f, p2.y);
                var r = Quaternion.Euler(0, yaw, 0);
                md.Add(pad, Matrix4x4.TRS(p, r, new Vector3(0.09f, 0.015f, 0.11f)), col, false);
                for (int k = -1; k <= 1; k++) md.Add(toe, Matrix4x4.TRS(p + r * new Vector3(k * 0.06f, 0, 0.12f), r, new Vector3(0.03f, 0.012f, 0.035f)), col, false);
            }
            var go = md.Build(name, WWPaths.Models + "/Story"); go.transform.SetParent(parent, true);
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static GameObject WateringCan(Transform parent, Vector3 pos, float yaw)
        {
            var md = new WWModel { palette = WWMat.Get("M_Palette") };
            md.Add(G.Lathe(new[] { new Vector2(0, 0), new Vector2(0.15f, 0), new Vector2(0.16f, 0.02f), new Vector2(0.16f, 0.24f), new Vector2(0.12f, 0.29f), new Vector2(0, 0.3f) }, 18), Vector3.zero, Vector3.zero, Vector3.one, "hat_blue");
            var sp = G.Curve(new[] { new Vector3(0.12f, 0.08f, 0), new Vector3(0.26f, 0.18f, 0), new Vector3(0.36f, 0.32f, 0) }, 3);
            md.Add(G.Tube(sp, G.Taper(sp.Length, 0.035f, 0.022f), 8), Vector3.zero, Vector3.zero, Vector3.one, "hat_blue");
            md.Add(G.Cone(0.05f, 0.05f, 10), new Vector3(0.37f, 0.33f, 0), new Vector3(0, 0, -55), Vector3.one, "hat_blue");
            md.Add(G.Torus(0.11f, 0.02f, 18, 6, 200f), new Vector3(-0.02f, 0.3f, 0), new Vector3(90, 0, 0), Vector3.one, "hat_blue");
            md.Add(G.Torus(0.161f, 0.012f, 22, 4), new Vector3(0, 0.12f, 0), new Vector3(90, 0, 0), Vector3.one, "metal_beige", false);
            md.Add(G.Disc(0.12f, 16), new Vector3(0, 0.3f, 0), new Vector3(-90, 0, 0), Vector3.one, "stone_dark", false);
            var go = md.Build("Watering_Can", WWPaths.Models + "/Story", ColliderKind.Box);
            go.transform.SetParent(parent, false); go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0, yaw, 0); go.transform.localScale = Vector3.one * 1.25f;
            return go;
        }

        [MenuItem("Wickwood/Characters/Place Story")]
        public static void Menu() { Debug.Log("[Wickwood] " + Place()); }

        public static string Place()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Wickwood/Scenes/Village_Main.unity");
            Physics.SyncTransforms();
            var log = new StringBuilder();
            foreach (var l in Links)
            {
                var t = GameObject.Find(l.obj); if (t == null) { log.Append("missing " + l.obj + "; "); continue; }
                var it = t.GetComponent<Wickwood.WWInteractable>(); it.prompt = l.prompt; it.message = "";
                var talk = t.GetComponent<Wickwood.WWTalk>() ?? t.AddComponent<Wickwood.WWTalk>(); talk.id = l.id;
            }
            foreach (var (n, id, prompt) in new[] { ("Interact_BigSun", "bigsun", "Say hello to Big Sun"), ("Interact_Checklist", "clue_checklist", "Read") })
            {
                Wickwood.WWInteractable it = null;
                foreach (var x in Object.FindObjectsByType<Wickwood.WWInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (x.name == n) it = x;
                if (it == null) { log.Append("missing " + n + "; "); continue; }
                it.prompt = prompt; (it.GetComponent<Wickwood.WWTalk>() ?? it.gameObject.AddComponent<Wickwood.WWTalk>()).id = id;
            }

            var env = GameObject.Find("Environment").transform;
            var old = env.Find("Story_Clues"); if (old) Object.DestroyImmediate(old.gameObject);
            var grp = new GameObject("Story_Clues").transform; grp.SetParent(env, false);
            Physics.SyncTransforms();
            // watering can beside Big Sun's flower ring, toward the bench
            var canPos = new Vector3(3.3f, 0, -3.2f); canPos.y = Ground(canPos.x, canPos.z);
            WateringCan(grp, canPos, 140f);
            Spot(grp, "WateringCan", canPos + Vector3.up * 0.3f, "Look", "clue_can", 2.0f);
            // tracks along the path toward the compost heap
            Trail(grp, "Compost_Tracks", new Vector2(4.8f, -9.6f), new Vector2(10.4f, -15.4f), 12, "mud");
            Spot(grp, "CompostTracks", new Vector3(7.6f, Ground(7.6f, -12.5f) + 0.3f, -12.5f), "Look", "clue_tracks", 2.4f);
            // footprints along the path toward Bramble's shed
            Trail(grp, "Shed_Footprints", new Vector2(-5.2f, 3.4f), new Vector2(-11.0f, 6.4f), 11, "soil");
            Spot(grp, "ShedFootprints", new Vector3(-8.3f, Ground(-8.3f, 5.2f) + 0.3f, 5.2f), "Look", "clue_shed", 2.4f);
            WWAssets.SetStaticRecursive(grp.gameObject, false);

            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            return log.Append("story placed: 8 characters linked, Big Sun + checklist, watering can, compost tracks, shed footprints").ToString();
        }
    }
}
