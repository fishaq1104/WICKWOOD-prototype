// Wickwood - Wick floats beside the Mender's shoulder, lagging softly behind, and turns to face the camera.
using UnityEngine;

namespace Wickwood
{
    public class WWCompanionFollow : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(0.8f, 0.55f, -0.35f); // right, up, back (in the player's frame)
        public float smooth = 0.35f, turnSpeed = 4f;
        Vector3 vel;

        void Start()
        {
            if (!target) { var pc = FindFirstObjectByType<WWPlayerController>(); if (pc) target = pc.transform; }
            if (target) transform.position = Desired();
        }

        Vector3 Desired() => target.position + target.right * offset.x + Vector3.up * offset.y + target.forward * offset.z;

        void LateUpdate()
        {
            if (!target) return;
            var model = target.Find("Model"); var basis = model ? model : target; // the model turns, the root may not
            Vector3 d = basis.position + basis.right * offset.x + Vector3.up * offset.y + basis.forward * offset.z;
            transform.position = Vector3.SmoothDamp(transform.position, d, ref vel, smooth);
            var cam = Camera.main;
            if (cam)
            {
                Vector3 away = transform.position - cam.transform.position; away.y = 0; // character fronts are -Z: point +Z away from the camera
                if (away.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(away), Time.deltaTime * turnSpeed);
            }
        }
    }
}
