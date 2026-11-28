// Wickwood - drives the Cinemachine orbit camera from mouse drag, scroll, gamepad right stick and touch (drag + pinch).
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Unity.Cinemachine;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace Wickwood
{
    public class WWCameraRig : MonoBehaviour
    {
        public CinemachineOrbitalFollow orbital;
        [Header("Sensitivity")]
        public float mouseDegPerPixel = 0.22f;
        public float touchDegPerPixel = 0.25f;
        public float stickDegPerSecond = 140f;
        public float zoomPerScroll = 0.0012f;
        public Vector2 pitchLimits = new Vector2(-8f, 62f);
        public Vector2 zoomLimits = new Vector2(0.45f, 1.7f);
        public bool invertY = false;

        float targetZoom = 1f;
        int lookFingerId = -1;
        bool mouseDragging;

        void OnEnable() { EnhancedTouchSupport.Enable(); }
        void OnDisable() { if (EnhancedTouchSupport.enabled) EnhancedTouchSupport.Disable(); }

        void Start() { if (orbital) targetZoom = orbital.RadialAxis.Value; }

        public void SnapBehind(float yaw)
        {
            if (!orbital) return;
            orbital.HorizontalAxis.Value = yaw;
            var cam = orbital.GetComponent<CinemachineCamera>();
            if (cam) cam.PreviousStateIsValid = false;
        }

        void Update()
        {
            if (orbital == null || Time.timeScale <= 0f) return;
            float yaw = 0, pitch = 0;
            float ySign = (invertY ^ WWSettings.InvertY) ? 1f : -1f;
            float sens = WWSettings.CameraSensitivity;

            // ---- mouse: drag with left or right button (not over UI), scroll to zoom
            var mouse = Mouse.current;
            if (mouse != null && Touch.activeTouches.Count == 0)
            {
                bool pressed = mouse.leftButton.isPressed || mouse.rightButton.isPressed;
                if ((mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)) mouseDragging = !OverUI(-1);
                if (!pressed) mouseDragging = false;
                if (mouseDragging)
                {
                    Vector2 d = mouse.delta.ReadValue();
                    yaw += d.x * mouseDegPerPixel * sens; pitch += d.y * mouseDegPerPixel * ySign * sens;
                }
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f && !OverUI(-1)) targetZoom -= scroll * zoomPerScroll * (Mathf.Abs(scroll) > 10 ? 1f : 120f);
            }

            // ---- gamepad right stick + shoulders
            var input = WWInput.I;
            if (input != null)
            {
                Vector2 s = input.Look.ReadValue<Vector2>();
                yaw += s.x * stickDegPerSecond * Time.deltaTime * sens;
                pitch += s.y * stickDegPerSecond * 0.6f * Time.deltaTime * ySign * sens;
                if (input.ZoomIn.IsPressed()) targetZoom -= 0.8f * Time.deltaTime;
                if (input.ZoomOut.IsPressed()) targetZoom += 0.8f * Time.deltaTime;
            }

            // ---- touch: one finger drag (not starting on UI) = look, two fingers = pinch zoom
            var touches = Touch.activeTouches;
            int free = 0; Touch t0 = default, t1 = default;
            foreach (var t in touches)
            {
                if (t.phase == UnityEngine.InputSystem.TouchPhase.Began && lookFingerId < 0 && !OverUI(t.touchId)) lookFingerId = t.touchId;
                if (t.isInProgress && !StartedOnUI(t)) { if (free == 0) t0 = t; else if (free == 1) t1 = t; free++; }
            }
            if (free >= 2)
            {
                float prev = Vector2.Distance(t0.screenPosition - t0.delta, t1.screenPosition - t1.delta);
                float cur = Vector2.Distance(t0.screenPosition, t1.screenPosition);
                targetZoom -= (cur - prev) * 0.003f;
            }
            else
            {
                foreach (var t in touches)
                    if (t.touchId == lookFingerId && t.isInProgress)
                    {
                        yaw += t.delta.x * touchDegPerPixel * sens; pitch += t.delta.y * touchDegPerPixel * ySign * sens;
                    }
            }
            bool lookAlive = false; foreach (var t in touches) if (t.touchId == lookFingerId && t.isInProgress) lookAlive = true;
            if (!lookAlive) lookFingerId = -1;

            orbital.HorizontalAxis.Value = Mathf.Repeat(orbital.HorizontalAxis.Value + yaw + 180f, 360f) - 180f;
            orbital.VerticalAxis.Value = Mathf.Clamp(orbital.VerticalAxis.Value + pitch, pitchLimits.x, pitchLimits.y);
            targetZoom = Mathf.Clamp(targetZoom, zoomLimits.x, zoomLimits.y);
            orbital.RadialAxis.Value = Mathf.Lerp(orbital.RadialAxis.Value, targetZoom, 1f - Mathf.Exp(-10f * Time.deltaTime));
        }

        System.Collections.Generic.HashSet<int> uiFingers = new System.Collections.Generic.HashSet<int>();
        bool StartedOnUI(Touch t)
        {
            if (t.phase == UnityEngine.InputSystem.TouchPhase.Began && OverUI(t.touchId)) uiFingers.Add(t.touchId);
            if (t.phase == UnityEngine.InputSystem.TouchPhase.Ended || t.phase == UnityEngine.InputSystem.TouchPhase.Canceled) { bool was = uiFingers.Remove(t.touchId); return was; }
            return uiFingers.Contains(t.touchId);
        }

        static bool OverUI(int pointerId)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            return pointerId < 0 ? es.IsPointerOverGameObject() : es.IsPointerOverGameObject(pointerId);
        }
    }
}
