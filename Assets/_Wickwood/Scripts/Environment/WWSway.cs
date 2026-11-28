// Wickwood - gentle rotation sway (hanging lanterns, Big Sun's head, signs). Cheap, no physics.
using UnityEngine;

namespace Wickwood
{
    public class WWSway : MonoBehaviour
    {
        public Vector3 amplitude = new Vector3(4f, 0f, 3f); // degrees
        public float speed = 1f;
        public bool randomPhase = true;
        Quaternion baseRot; float phase;
        void Start() { baseRot = transform.localRotation; phase = randomPhase ? Random.value * 10f : 0f; }
        void Update()
        {
            float t = Time.time * speed + phase;
            transform.localRotation = baseRot * Quaternion.Euler(Mathf.Sin(t) * amplitude.x, Mathf.Sin(t * 0.7f + 1.3f) * amplitude.y, Mathf.Sin(t * 0.83f + 2.1f) * amplitude.z);
        }
    }
}
