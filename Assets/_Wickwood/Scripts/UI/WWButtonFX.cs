// Wickwood - felt buttons grow a little when hovered or selected (mouse, gamepad and touch friendly).
using UnityEngine;
using UnityEngine.EventSystems;

namespace Wickwood
{
    public class WWButtonFX : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        public float grow = 1.06f; bool hover, sel;
        public void OnPointerEnter(PointerEventData e) { hover = true; }
        public void OnPointerExit(PointerEventData e) { hover = false; }
        public void OnSelect(BaseEventData e) { sel = true; }
        public void OnDeselect(BaseEventData e) { sel = false; }
        void OnDisable() { hover = sel = false; transform.localScale = Vector3.one; }
        void Update()
        {
            float t = (hover || sel) ? grow : 1f;
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * t, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 14f));
        }
    }
}
