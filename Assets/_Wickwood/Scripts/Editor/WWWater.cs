// Wickwood - invisible banks around water so the player can't walk into rivers and ponds.
// Colliders live on the Ignore Raycast layer: they stop the player, but the camera and build tools ignore them.
using System.Collections.Generic;
using UnityEngine;

namespace Wickwood.EditorTools
{
    public static class WWWater
    {
        /// Builds a chain of thin walls along 'points'. Segments where skip(midpoint) is true are left open (bridges, docks).
        public static GameObject Barrier(Transform parent, string name, IList<Vector3> points, bool closed, System.Func<Vector3, bool> skip = null, float height = 1.4f)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.layer = 2;
            int n = points.Count, segs = closed ? n : n - 1;
            for (int i = 0; i < segs; i++)
            {
                Vector3 a = points[i], b = points[(i + 1) % n];
                Vector3 mid = (a + b) * 0.5f;
                if (skip != null && skip(mid)) continue;
                var seg = new GameObject("Bank_" + i); seg.transform.SetParent(go.transform, false); seg.layer = 2;
                Vector3 d = b - a; d.y = 0;
                seg.transform.position = new Vector3(mid.x, Mathf.Max(a.y, b.y) + height * 0.5f - 0.3f, mid.z);
                seg.transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
                var bc = seg.AddComponent<BoxCollider>(); bc.size = new Vector3(0.4f, height, d.magnitude + 0.9f); // generous overlap so bends leave no gaps
            }
            return go;
        }

        public static List<Vector3> Ellipse(Vector3 c, float rx, float rz, int n, System.Func<float, float, float> groundY)
        {
            var l = new List<Vector3>();
            for (int i = 0; i < n; i++) { float a = i / (float)n * Mathf.PI * 2; float x = c.x + Mathf.Cos(a) * rx, z = c.z + Mathf.Sin(a) * rz; l.Add(new Vector3(x, groundY(x, z), z)); }
            return l;
        }
    }
}
