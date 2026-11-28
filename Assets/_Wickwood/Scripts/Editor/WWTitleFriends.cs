// Wickwood - title screen diorama: the friends of Wickwood gathered together on the right of the screen
// (the menu buttons sit on the left), with the menu camera drifting gently in front of them.
// Called by WWUI.BuildTitle(); can be re-run on its own: Wickwood > UI > Title Friends.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Wickwood.EditorTools
{
    public static class WWTitleFriends
    {
        // where the group stands (ground point) and how the camera looks at it
        public static Vector3 Spot = new Vector3(-3.6f, 0f, -6.2f);
        public static float CamAngle = 200f, CamRadius = 5.3f, CamHeight = 1.25f, Sway = 5f;
        public static Vector3 Look = new Vector3(-1.35f, 0.8f, 0f); // look a little left of the group so it sits on the right

        // (prefab, across, depth) in camera-facing space: across = to the right on screen, depth = further away
        static readonly (string prefab, float x, float z)[] Cast =
        {
            ("Res_Gardener", -1.45f, 0.95f), ("Bramble", -0.7f, 1.0f), ("Fen", 0.05f, 1.05f), ("Rook", 0.8f, 1.0f), ("Res_BeeGold", 1.55f, 0.95f),
            ("Res_PathPlum", -1.15f, 0f), ("Pip", -0.38f, 0.05f), ("Hero_Placeholder", 0.45f, 0f), ("Res_BeeBlue", 1.25f, 0f),
            ("Wick", 1.75f, -0.2f),
        };

        [MenuItem("Wickwood/UI/Title Friends")]
        public static string Place()
        {
            var old = GameObject.Find("Title_Friends"); if (old) Object.DestroyImmediate(old);
            var group = new GameObject("Title_Friends");
            float a = CamAngle * Mathf.Deg2Rad;
            var camOff = new Vector3(Mathf.Sin(a) * CamRadius, 0, Mathf.Cos(a) * CamRadius);
            var fwd = -camOff.normalized; var right = Vector3.Cross(Vector3.up, fwd).normalized;
            var ground = Spot; ground.y = GroundY(Spot);
            var camPos = ground + camOff + Vector3.up * CamHeight;
            int n = 0;
            foreach (var c in Cast)
            {
                var pf = WWAssets.LoadPrefab("Characters/" + c.prefab); if (pf == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, group.transform);
                var p = ground + right * c.x + fwd * c.z; p.y = GroundY(p);
                go.transform.position = p;
                var toCam = camPos - p; toCam.y = 0; go.transform.rotation = Quaternion.LookRotation(-toCam.normalized); // characters face -Z
                foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) if (!(mb is Wickwood.WWFloatBob)) Object.DestroyImmediate(mb);
                foreach (var col in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
                n++;
            }
            var mc = Object.FindFirstObjectByType<Wickwood.WWMenuCamera>();
            if (mc)
            {
                mc.center = ground; mc.radius = CamRadius; mc.height = CamHeight; mc.startAngle = CamAngle; mc.sway = Sway; mc.swaySpeed = 0.08f;
                mc.lookOffset = right * Look.x + Vector3.up * Look.y + fwd * Look.z;
                mc.transform.position = camPos; mc.transform.LookAt(ground + mc.lookOffset);
                EditorUtility.SetDirty(mc);
            }
            EditorSceneManager.MarkSceneDirty(group.scene);
            return "title friends: " + n;
        }

        static float GroundY(Vector3 p)
        {
            float best = float.MaxValue;
            foreach (var h in Physics.RaycastAll(new Vector3(p.x, 60f, p.z), Vector3.down, 120f, ~0, QueryTriggerInteraction.Ignore)) best = Mathf.Min(best, h.point.y);
            return best == float.MaxValue ? 0f : best;
        }
    }
}
