// Wickwood - pulses a light's intensity and/or bobs an object (magic rings, glowing plants, floating runes).
using UnityEngine;

namespace Wickwood
{
    public class WWPulse : MonoBehaviour
    {
        public Light targetLight;
        public float lightMin = 0.8f, lightMax = 1.6f, speed = 1.2f;
        public float bobHeight = 0f, spin = 0f;
        public bool flicker = false; // fire-like noise instead of a smooth pulse
        float baseY, phase;
        void Start() { baseY = transform.localPosition.y; phase = Random.value * 6f; }
        void Update()
        {
            float s = flicker ? Mathf.PerlinNoise(Time.time * speed * 3f, phase) : Mathf.Sin(Time.time * speed + phase) * 0.5f + 0.5f;
            if (targetLight) targetLight.intensity = Mathf.Lerp(lightMin, lightMax, s);
            if (bobHeight > 0) { var p = transform.localPosition; p.y = baseY + (s - 0.5f) * bobHeight; transform.localPosition = p; }
            if (spin != 0) transform.Rotate(0, spin * Time.deltaTime, 0, Space.Self);
        }
    }
}
