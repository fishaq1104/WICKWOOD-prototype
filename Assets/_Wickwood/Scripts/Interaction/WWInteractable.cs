// Wickwood - something the player can interact with (E / gamepad X / on-screen hand button).
using System.Collections.Generic;
using UnityEngine;

namespace Wickwood
{
    public class WWInteractable : MonoBehaviour
    {
        public static readonly List<WWInteractable> All = new List<WWInteractable>();
        public enum Kind { Message, Chest, BigSun, Bounce, Travel }
        public Kind kind = Kind.Message;
        public string prompt = "Look";
        [TextArea] public string message = "";
        public float radius = 2.2f;
        public Transform animated;       // lid for chests, head for Big Sun
        public ParticleSystem effect;     // sparkle burst
        public bool once = false;
        [Header("Travel (Kind = Travel)")]
        public string targetScene;
        public string targetSpawn;
        bool used; float anim = -1f; Quaternion animBase; Vector3 animScale;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
        void Start() { if (animated) { animBase = animated.localRotation; animScale = animated.localScale; } }

        public bool Available => !(once && used);

        public string Interact()
        {
            if (!Available) return null;
            used = true; anim = 0f;
            if (effect) effect.Play(true);
            if (kind == Kind.Travel && !string.IsNullOrEmpty(targetScene)) { WWSceneLoader.Load(targetScene, targetSpawn); return null; }
            return message;
        }

        void Update()
        {
            if (anim < 0 || animated == null) return;
            anim += Time.deltaTime;
            switch (kind)
            {
                case Kind.Chest:
                    animated.localRotation = animBase * Quaternion.Euler(-Mathf.Lerp(0, 105f, Mathf.SmoothStep(0, 1, anim / 0.6f)), 0, 0);
                    if (anim > 0.6f) anim = -1f;
                    break;
                case Kind.BigSun:
                case Kind.Bounce:
                    float k = Mathf.Sin(Mathf.Clamp01(anim / 0.8f) * Mathf.PI * 3f) * (1f - Mathf.Clamp01(anim / 0.8f));
                    animated.localScale = animScale * (1f + k * 0.12f);
                    if (anim > 0.8f) { animated.localScale = animScale; anim = -1f; }
                    break;
            }
        }

        void OnDrawGizmosSelected() { Gizmos.color = Color.cyan; Gizmos.DrawWireSphere(transform.position, radius); }
    }
}
