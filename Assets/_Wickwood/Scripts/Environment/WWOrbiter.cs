// Wickwood - small creatures (bees) buzzing in loops around a point.
using UnityEngine;

namespace Wickwood
{
    public class WWOrbiter : MonoBehaviour
    {
        public Vector3 center;
        public float radius = 1.4f, height = 1.4f, speed = 1.6f, wobble = 0.35f;
        float phase, dir;
        void Start() { center = transform.parent ? transform.parent.position + center : center; phase = Random.value * 10f; dir = Random.value > 0.5f ? 1f : -1f; radius *= Random.Range(0.7f, 1.3f); speed *= Random.Range(0.8f, 1.3f); }
        void Update()
        {
            float t = Time.time * speed * dir + phase;
            Vector3 p = center + new Vector3(Mathf.Cos(t) * radius, height + Mathf.Sin(t * 2.3f) * wobble, Mathf.Sin(t * 1.1f) * radius * 0.8f);
            Vector3 v = p - transform.position;
            transform.position = p;
            if (v.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.LookRotation(v.normalized);
        }
    }
}
