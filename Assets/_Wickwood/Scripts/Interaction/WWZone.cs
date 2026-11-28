// Wickwood - a named area. The HUD shows its name when the player walks in (distance based, no physics).
using System.Collections.Generic;
using UnityEngine;

namespace Wickwood
{
    public class WWZone : MonoBehaviour
    {
        public static readonly List<WWZone> All = new List<WWZone>();
        public string displayName = "Threadwell Green";
        [TextArea] public string description = "";
        public float radius = 8f;
        public int priority = 0; // smaller areas inside bigger ones get higher priority
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
        void OnDrawGizmosSelected() { Gizmos.color = new Color(1f, 0.8f, 0.3f, 0.5f); Gizmos.DrawWireSphere(transform.position, radius); }
    }
}
