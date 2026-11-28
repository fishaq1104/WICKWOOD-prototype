// Wickwood - keeps a fixed-design UI group (e.g. the 1920x1080 journal spread) fully on screen at any aspect ratio:
// the group keeps its design size and is scaled uniformly to fit inside its parent.
using UnityEngine;

namespace Wickwood
{
    [ExecuteAlways, RequireComponent(typeof(RectTransform))]
    public class WWFitInside : MonoBehaviour
    {
        public Vector2 designSize = new Vector2(1920, 1080);
        [Range(0.5f, 1f)] public float maxScale = 1f;

        void OnEnable() { Fit(); }
        void OnRectTransformDimensionsChange() { Fit(); }
        void LateUpdate() { Fit(); }

        void Fit()
        {
            var rt = (RectTransform)transform; var parent = rt.parent as RectTransform; if (parent == null) return;
            var s = parent.rect.size; if (s.x <= 0 || s.y <= 0) return;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.sizeDelta = designSize;
            float k = Mathf.Min(maxScale, s.x / designSize.x, s.y / designSize.y);
            if (Mathf.Abs(rt.localScale.x - k) > 0.0001f) rt.localScale = new Vector3(k, k, 1f);
        }
    }
}
