// Wickwood - all player input in one place: keyboard + mouse, gamepad and touch (on-screen controls).
using UnityEngine;
using UnityEngine.InputSystem;

namespace Wickwood
{
    public enum WWDevice { KeyboardMouse, Gamepad, Touch }

    [DefaultExecutionOrder(-100)]
    public class WWInput : MonoBehaviour
    {
        public static WWInput I { get; private set; }

        public InputAction Move { get; private set; }
        public InputAction Look { get; private set; }
        public InputAction Jump { get; private set; }
        public InputAction Sprint { get; private set; }
        public InputAction Interact { get; private set; }
        public InputAction ZoomIn { get; private set; }
        public InputAction ZoomOut { get; private set; }
        public InputAction Pause { get; private set; }
        public InputAction Map { get; private set; }
        public InputAction CaseBoard { get; private set; }
        public InputAction Journal { get; private set; }
        public InputAction Friends { get; private set; }

        /// The device the player used most recently (drives prompts and on-screen controls).
        public WWDevice LastDevice { get; private set; } = WWDevice.KeyboardMouse;
        public event System.Action<WWDevice> DeviceChanged;

        void Awake()
        {
            I = this;
            Move = new InputAction("Move", InputActionType.Value);
            Move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            Move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            Move.AddBinding("<Gamepad>/leftStick");

            Look = new InputAction("Look", InputActionType.Value, "<Gamepad>/rightStick");

            Jump = new InputAction("Jump", InputActionType.Button);
            Jump.AddBinding("<Keyboard>/space"); Jump.AddBinding("<Gamepad>/buttonSouth");

            Sprint = new InputAction("Sprint", InputActionType.Button);
            Sprint.AddBinding("<Keyboard>/leftShift"); Sprint.AddBinding("<Gamepad>/leftStickPress"); Sprint.AddBinding("<Gamepad>/leftTrigger");

            Interact = new InputAction("Interact", InputActionType.Button);
            Interact.AddBinding("<Keyboard>/e"); Interact.AddBinding("<Keyboard>/enter"); Interact.AddBinding("<Gamepad>/buttonWest");

            ZoomIn = new InputAction("ZoomIn", InputActionType.Button, "<Gamepad>/rightShoulder");
            ZoomOut = new InputAction("ZoomOut", InputActionType.Button, "<Gamepad>/leftShoulder");

            Pause = new InputAction("Pause", InputActionType.Button);
            Pause.AddBinding("<Keyboard>/escape"); Pause.AddBinding("<Gamepad>/start");

            Map = new InputAction("Map", InputActionType.Button);
            Map.AddBinding("<Keyboard>/m"); Map.AddBinding("<Gamepad>/select");
            CaseBoard = new InputAction("CaseBoard", InputActionType.Button);
            CaseBoard.AddBinding("<Keyboard>/c"); CaseBoard.AddBinding("<Keyboard>/tab"); CaseBoard.AddBinding("<Gamepad>/buttonNorth");

            Journal = new InputAction("Journal", InputActionType.Button);
            Journal.AddBinding("<Keyboard>/j"); Journal.AddBinding("<Gamepad>/dpad/up");
            Friends = new InputAction("Friends", InputActionType.Button);
            Friends.AddBinding("<Keyboard>/f"); Friends.AddBinding("<Gamepad>/dpad/right");

            if (Touchscreen.current != null && Application.isMobilePlatform) LastDevice = WWDevice.Touch;
        }

        void OnEnable() { foreach (var a in All()) a?.Enable(); InputSystem.onActionChange += OnActionChange; }
        void OnDisable() { foreach (var a in All()) a?.Disable(); InputSystem.onActionChange -= OnActionChange; }
        void OnDestroy() { foreach (var a in All()) a?.Dispose(); if (I == this) I = null; }

        InputAction[] All() => new[] { Move, Look, Jump, Sprint, Interact, ZoomIn, ZoomOut, Pause, Map, CaseBoard, Journal, Friends };

        void Update()
        {
            // Detect touches directly (on-screen controls drive a virtual gamepad, so check touch first)
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) SetDevice(WWDevice.Touch);
            else if (Mouse.current != null && (Mouse.current.delta.ReadValue().sqrMagnitude > 4f || Mouse.current.leftButton.wasPressedThisFrame) && LastDevice != WWDevice.Touch) SetDevice(WWDevice.KeyboardMouse);
            else if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) SetDevice(WWDevice.KeyboardMouse);
        }

        void OnActionChange(object obj, InputActionChange change)
        {
            if (change != InputActionChange.ActionPerformed || !(obj is InputAction a) || a.activeControl == null) return;
            var dev = a.activeControl.device;
            if (dev is Gamepad && !IsVirtual(dev)) SetDevice(WWDevice.Gamepad);
        }

        static bool IsVirtual(InputDevice d) => string.IsNullOrEmpty(d.description.interfaceName);

        void SetDevice(WWDevice d)
        {
            if (d == LastDevice) return;
            LastDevice = d;
            DeviceChanged?.Invoke(d);
        }
    }
}
