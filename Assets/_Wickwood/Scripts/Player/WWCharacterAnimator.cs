// Wickwood - lightweight procedural animation for the placeholder character (bob, squash, tail and ear sway).
using UnityEngine;

namespace Wickwood
{
    public class WWCharacterAnimator : MonoBehaviour
    {
        public WWPlayerController player;
        public Transform body;   // squashes and bobs
        public Transform tail;
        public Transform earL, earR;
        public Transform footL, footR;
        float phase, squash, squashVel;
        Vector3 bodyBase, footLBase, footRBase;
        Quaternion tailBase, earLBase, earRBase;

        void Start()
        {
            Transform F(string n) { foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }
            if (!body) body = F("Body"); if (!tail) tail = F("Tail"); if (!earL) earL = F("EarL"); if (!earR) earR = F("EarR");
            if (!footL) footL = F("FootL"); if (!footR) footR = F("FootR");
            if (!player) player = GetComponent<WWPlayerController>();
            if (body) bodyBase = body.localPosition;
            if (tail) tailBase = tail.localRotation;
            if (earL) earLBase = earL.localRotation;
            if (earR) earRBase = earR.localRotation;
            if (footL) footLBase = footL.localPosition;
            if (footR) footRBase = footR.localPosition;
            if (player) { player.Landed += () => squash = -0.18f; player.Jumped += () => squash = 0.15f; }
        }

        void Update()
        {
            float spd = player ? player.Speed01 : 0f;
            bool grounded = player == null || player.Grounded;
            phase += Time.deltaTime * Mathf.Lerp(2f, 14f, spd);
            float bob = grounded ? Mathf.Abs(Mathf.Sin(phase)) * 0.06f * Mathf.Clamp01(spd * 3f) : 0f;
            float idle = Mathf.Sin(Time.time * 2.2f) * 0.012f * (1 - Mathf.Clamp01(spd * 4f));
            squash = Mathf.SmoothDamp(squash, 0, ref squashVel, 0.12f);
            if (body)
            {
                body.localPosition = bodyBase + Vector3.up * (bob + idle);
                float s = 1f + squash;
                body.localScale = new Vector3(1f / Mathf.Sqrt(s), s, 1f / Mathf.Sqrt(s));
                body.localRotation = Quaternion.Euler(spd * 8f, 0, Mathf.Sin(phase) * 3f * spd);
            }
            if (tail) tail.localRotation = tailBase * Quaternion.Euler(Mathf.Sin(Time.time * 3f + phase * 0.5f) * (10f + 15f * spd), Mathf.Sin(Time.time * 1.7f) * 20f, 0);
            float wig = Mathf.Max(0, Mathf.Sin(Time.time * 0.9f) - 0.94f) * 300f;
            if (earL) earL.localRotation = earLBase * Quaternion.Euler(0, 0, wig);
            if (earR) earR.localRotation = earRBase * Quaternion.Euler(0, 0, -wig * 0.6f);
            float step = grounded ? Mathf.Clamp01(spd * 3f) : 0;
            if (footL) footL.localPosition = footLBase + new Vector3(0, Mathf.Max(0, Mathf.Sin(phase)) * 0.08f, Mathf.Cos(phase) * 0.1f) * step;
            if (footR) footR.localPosition = footRBase + new Vector3(0, Mathf.Max(0, -Mathf.Sin(phase)) * 0.08f, -Mathf.Cos(phase) * 0.1f) * step;
        }
    }
}
