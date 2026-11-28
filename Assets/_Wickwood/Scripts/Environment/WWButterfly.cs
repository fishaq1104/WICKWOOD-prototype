// Wickwood - a butterfly that flutters around a home point, flapping two wings.
using UnityEngine;

namespace Wickwood
{
    public class WWButterfly : MonoBehaviour
    {
        public Transform wingL, wingR;
        public float radius = 4f, height = 1.2f, speed = 1.2f, flapSpeed = 16f;
        Vector3 home, target; float flapPhase;
        void Start() { home = transform.position; flapPhase = Random.value * 6f; Pick(); }
        void Pick() { var r = Random.insideUnitCircle * radius; target = home + new Vector3(r.x, Random.Range(0.3f, height), r.y); }
        void Update()
        {
            Vector3 to = target - transform.position;
            if (to.magnitude < 0.3f) Pick();
            Vector3 dir = Vector3.Lerp(transform.forward, to.normalized, Time.deltaTime * 2f);
            dir += new Vector3(0, Mathf.Sin(Time.time * 4f + flapPhase) * 0.3f, 0);
            transform.position += dir.normalized * speed * Time.deltaTime;
            Vector3 flat = new Vector3(dir.x, 0, dir.z);
            if (flat.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(flat);
            float a = Mathf.Sin(Time.time * flapSpeed + flapPhase) * 55f + 20f;
            if (wingL) wingL.localRotation = Quaternion.Euler(0, 0, a);
            if (wingR) wingR.localRotation = Quaternion.Euler(0, 0, -a);
        }
    }
}
