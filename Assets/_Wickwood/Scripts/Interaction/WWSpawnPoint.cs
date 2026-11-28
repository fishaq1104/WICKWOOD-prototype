// Wickwood - where the player appears when arriving in a scene (matched by id).
using System.Collections.Generic;
using UnityEngine;

namespace Wickwood
{
    public class WWSpawnPoint : MonoBehaviour
    {
        public static readonly List<WWSpawnPoint> All = new List<WWSpawnPoint>();
        public string id = "Start";
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public static WWSpawnPoint Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var s in All) if (s.id == id) return s;
            return null;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.4f, 1f, 0.6f, 0.8f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.5f, 0.5f);
            Gizmos.DrawLine(transform.position + Vector3.up * 0.5f, transform.position + Vector3.up * 0.5f + transform.forward);
        }
    }
}
