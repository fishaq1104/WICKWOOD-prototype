// Wickwood - gentle life for characters: float/bob, sway, breathing and an optional slow look-around.
// Animates a child (usually "Body") so the root keeps its position, colliders and triggers.
using UnityEngine;

namespace Wickwood
{
    public class WWFloatBob : MonoBehaviour
    {
        public Transform target;
        public float bobHeight = 0.04f, bobSpeed = 1.6f;
        public float swayDegrees = 3f, swaySpeed = 1.1f;
        public float breathe = 0.02f;
        public float lookDegrees = 0f, lookSpeed = 0.25f;
        Vector3 basePos, baseScale; Quaternion baseRot; float seed;

        void Start()
        {
            if (!target) { var b = transform.Find("Body"); target = b ? b : transform; }
            basePos = target.localPosition; baseRot = target.localRotation; baseScale = target.localScale;
            seed = (transform.position.x * 0.37f + transform.position.z * 0.61f) % 6.28f;
        }

        void Update()
        {
            float t = Time.time + seed;
            target.localPosition = basePos + Vector3.up * (Mathf.Sin(t * bobSpeed) * 0.5f + 0.5f) * bobHeight;
            float look = lookDegrees > 0 ? Mathf.Sin(t * lookSpeed) * Mathf.Sin(t * lookSpeed * 0.37f) * lookDegrees : 0f;
            target.localRotation = baseRot * Quaternion.Euler(0, look, Mathf.Sin(t * swaySpeed) * swayDegrees);
            float b = 1f + Mathf.Sin(t * bobSpeed * 0.8f) * breathe;
            target.localScale = new Vector3(baseScale.x / Mathf.Sqrt(b), baseScale.y * b, baseScale.z / Mathf.Sqrt(b));
        }
    }
}
