// Wickwood - main menu camera: slowly orbits the diorama, or (sway > 0) drifts gently around one framing.
using UnityEngine;

namespace Wickwood
{
    public class WWMenuCamera : MonoBehaviour
    {
        public Vector3 center = new Vector3(0, 3, 0);
        public float radius = 14f, height = 5f, speed = 4f, startAngle = 200f;
        [Tooltip("0 = full orbit. Above 0 = drift this many degrees either side of startAngle.")]
        public float sway = 0f, swaySpeed = 0.12f;
        public Vector3 lookOffset = Vector3.zero;
        float a;
        void Start() { a = startAngle; }
        void LateUpdate()
        {
            if (sway > 0f) a = startAngle + Mathf.Sin(Time.time * swaySpeed) * sway;
            else a += speed * Time.deltaTime;
            float r = a * Mathf.Deg2Rad;
            transform.position = center + new Vector3(Mathf.Sin(r) * radius, height + Mathf.Sin(Time.time * 0.2f) * 0.25f, Mathf.Cos(r) * radius);
            transform.LookAt(center + lookOffset);
        }
    }
}
