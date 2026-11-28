// Wickwood - places the new-game start at the Mender's home (WWHomeIntro) in the two scenes it uses.
// Menu: Wickwood > Start > Build Home Start   (safe to re-run; it replaces only the objects it made)
//   Cottage_Interior : Spawn_Bed (where the Mender wakes up), WickSpot + Interact_WakeWick (Wick asleep on the table)
//                      and HomeIntro with the walk to the front door
//   Village_Main     : HomeIntro with the arrival point in Threadwell Green (the walk starts at the existing
//                      "Mender" spawn on the doorstep; nothing in the village is moved)
// After building, move the little gizmo spheres in the Scene view to adjust the walk.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Wickwood.EditorTools
{
    public static class WWHomeStartBuild
    {
        const string Scenes = "Assets/_Wickwood/Scenes/";

        [MenuItem("Wickwood/Start/Build Home Start")]
        public static void BuildMenu() { Debug.Log("[Wickwood] " + Build()); }

        public static string Build()
        {
            string log = Inside() + "; " + Outside();
            EditorSceneManager.OpenScene(Scenes + "Village_Main.unity");
            return log;
        }

        static Transform Point(Transform parent, string name, Vector3 at)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); t.position = Ground(at); return t;
        }
        static Vector3 Ground(Vector3 p)
        {
            float best = float.MinValue; // highest floor under the point (rays start below the cottage ceiling)
            foreach (var h in Physics.RaycastAll(p + Vector3.up * 3f, Vector3.down, 8f, ~0, QueryTriggerInteraction.Ignore))
                if (h.normal.y > 0.6f && h.collider.GetComponentInParent<Wickwood.WWPlayerController>() == null) best = Mathf.Max(best, h.point.y);
            if (best > float.MinValue) return new Vector3(p.x, best + 0.02f, p.z);
            var t = Object.FindFirstObjectByType<Terrain>(); if (t) p.y = t.SampleHeight(p) + t.transform.position.y + 0.02f;
            return p;
        }
        static Transform Holder(string name)
        {
            var gameplay = GameObject.Find("Gameplay");
            var old = gameplay ? gameplay.transform.Find(name) : GameObject.Find(name)?.transform; if (old) Object.DestroyImmediate(old.gameObject);
            var go = new GameObject(name); if (gameplay) go.transform.SetParent(gameplay.transform, false);
            return go.transform;
        }

        // ------------------------------------------------------------------ inside the home
        static string Inside()
        {
            var scene = EditorSceneManager.OpenScene(Scenes + "Cottage_Interior.unity");
            Physics.SyncTransforms();
            var root = Holder("HomeIntro");
            // wake up beside the bed (north-west corner), turned towards the cosy room and the fire
            var bed = Point(root, "Spawn_Bed", new Vector3(-2.2f, 0f, 2.3f)); bed.rotation = Quaternion.Euler(0, 150f, 0); // facing the table, where Wick sleeps
            bed.gameObject.AddComponent<Wickwood.WWSpawnPoint>().id = Wickwood.WWHomeIntro.BedSpawn;
            var intro = root.gameObject.AddComponent<Wickwood.WWHomeIntro>(); intro.stage = Wickwood.WWHomeIntro.Stage.Inside;
            // Wick sleeps on the table; walking up and pressing E wakes him (WWGlowOne "wick_wake")
            var spot = Point(root, "WickSpot", new Vector3(-1.0f, 0f, 0.4f)); spot.position += Vector3.up * -0.15f; spot.rotation = Quaternion.Euler(0, 200f, 0); // the lantern hangs ~0.2 m above Wick's pivot: this rests it on the tabletop
            intro.wickSpot = spot;
            var wake = new GameObject("Interact_WakeWick"); wake.transform.SetParent(root, false); wake.transform.position = spot.position;
            var it = wake.AddComponent<Wickwood.WWInteractable>(); it.kind = Wickwood.WWInteractable.Kind.Message; it.prompt = "Wake up Wick"; it.radius = 2.4f; it.message = "";
            wake.AddComponent<Wickwood.WWTalk>().id = "wick_wake";
            intro.wakeWick = wake;
            foreach (var d in Object.FindObjectsByType<Wickwood.WWInteractable>(FindObjectsSortMode.None))
                if (d.kind == Wickwood.WWInteractable.Kind.Travel && d.targetScene == "Village_Main") intro.door = d.gameObject;
            // round the table and chairs to the front door (south wall)
            intro.walk = new[]
            {
                Point(root, "Walk1_PastTheTable", new Vector3(1.2f, 0f, 2.0f)),
                Point(root, "Walk2_ByTheFire", new Vector3(1.1f, 0f, -1.5f)),
                Point(root, "Walk3_FrontDoor", new Vector3(0f, 0f, -3.1f)),
            };
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            return "Cottage_Interior: wake-up spot by the bed, Wick asleep on the table at " + spot.position.ToString("F1") + ", door " + (intro.door ? "linked" : "NOT FOUND");
        }

        // ------------------------------------------------------------------ outside: the garden path to Threadwell Green
        static string Outside()
        {
            var scene = EditorSceneManager.OpenScene(Scenes + "Village_Main.unity");
            Physics.SyncTransforms();
            var door = Wickwood.WWSpawnPoint.All.Find(s => s.id == Wickwood.WWHomeIntro.DoorSpawn);
            if (door == null) foreach (var s in Object.FindObjectsByType<Wickwood.WWSpawnPoint>(FindObjectsSortMode.None)) if (s.id == Wickwood.WWHomeIntro.DoorSpawn) door = s;
            var root = Holder("HomeIntro");
            var intro = root.gameObject.AddComponent<Wickwood.WWHomeIntro>(); intro.stage = Wickwood.WWHomeIntro.Stage.Outside;
            // the north end of Threadwell Green, where the path from the home meets the green, looking at Big Sun
            intro.arrive = Point(root, "Arrive_ThreadwellGreen", new Vector3(1.0f, 0f, 6.5f));
            var bigSun = GameObject.Find("Interact_BigSun"); intro.lookAt = bigSun ? bigSun.transform : null;
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            return "Village_Main: walk from the doorstep (" + (door ? door.transform.position.ToString("F1") : "spawn 'Mender' missing!") + ") to " + intro.arrive.position.ToString("F1");
        }
    }
}
