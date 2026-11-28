// Wickwood - third-person character movement (CharacterController), camera-relative.
// Also: walking by itself for cut-scenes (MoveTo / InputLocked), resuming at the saved spot (WWSave),
// and checkpoints - the last safe spot on the paths, where the Mender comes back to after a fall.
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Wickwood
{
    [RequireComponent(typeof(CharacterController))]
    public class WWPlayerController : MonoBehaviour
    {
        [Header("Movement")]
        public float walkSpeed = 3.4f;
        public float runSpeed = 5.8f;
        public float acceleration = 14f;
        public float turnSpeed = 720f;
        public float jumpSpeed = 5.2f;
        public float gravity = -18f;

        [Header("References")]
        public Transform model;          // visual root that turns to face movement
        public Transform cameraTransform; // usually Camera.main

        [Header("Checkpoints")]
        [Tooltip("How often the last safe spot on the paths is remembered (seconds).")]
        public float checkpointEvery = 1f;

        public Vector3 Velocity => velocity;
        public bool Grounded => controller.isGrounded;
        public float Speed01 { get; private set; }
        public event System.Action Jumped;
        public event System.Action Landed;

        /// Cut-scenes: the player's own input is ignored (the Mender can still walk by itself with MoveTo).
        public bool InputLocked { get; set; }
        /// Walking by itself towards a point (cut-scenes). Null when the player is in control.
        public Vector3? AutoTarget { get; private set; }
        public bool AutoArrived => !AutoTarget.HasValue;
        public void MoveTo(Vector3 p, float speed01 = 1f) { AutoTarget = p; autoSpeed = speed01; }
        public void StopAuto() { AutoTarget = null; }

        CharacterController controller;
        Vector3 velocity;
        Vector3 spawnPos; Quaternion spawnRot;
        Vector3 checkpoint; bool hasCheckpoint; float checkpointTimer, saveTimer;
        bool wasGrounded;
        float coyote, autoSpeed = 1f;
        string sceneName;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            spawnPos = transform.position; spawnRot = transform.rotation;
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
            sceneName = SceneManager.GetActiveScene().name;
        }

        void Start()
        {
            var pending = WWSceneLoader.PendingSpawn;
            // Unity's Play button straight into a gameplay scene: a new adventure still starts at the Mender's home,
            // and an adventure that has started carries on from where it was saved
            if (!WWSceneLoader.Used && string.IsNullOrEmpty(pending))
            {
                if (!WWSave.IntroDone && sceneName != "Cottage_Interior") { WWOpening.StartNewAdventure(); return; }
                if (WWSave.IntroDone) pending = WWSave.ResumeSpawn;
            }
            if (pending == WWSave.ResumeSpawn && WWSave.TryGetPosition(sceneName, out var pos, out var yaw))
                Place(pos, yaw);                                      // Continue: back where the Mender was
            else
            {
                var sp = WWSpawnPoint.Find(pending == WWSave.ResumeSpawn ? "Mender" : pending);
                if (sp != null) Place(sp.transform.position, sp.transform.eulerAngles.y);
            }
            WWSceneLoader.PendingSpawn = null;
            checkpoint = transform.position; hasCheckpoint = true;
            WWSettings.Apply();
        }

        void Place(Vector3 pos, float yaw)
        {
            Teleport(pos + Vector3.up * 0.1f);
            if (model) model.rotation = Quaternion.Euler(0, yaw, 0);
            var rig = FindFirstObjectByType<WWCameraRig>();
            if (rig) rig.SnapBehind(yaw);
            spawnPos = transform.position;
        }

        void OnDisable() { RememberPosition(); }
        void OnDestroy() { RememberPosition(); WWSave.Flush(); }

        /// Saves the last safe spot (not mid-jump, not during the home introduction).
        void RememberPosition()
        {
            if (!hasCheckpoint || InputLocked || !WWSave.IntroDone || sceneName == "MainMenu") return;
            WWSave.SetPosition(sceneName, checkpoint, model ? model.eulerAngles.y : transform.eulerAngles.y);
        }

        void Update()
        {
            if (Time.timeScale <= 0f) return;
            var input = WWInput.I;
            bool control = !InputLocked && !AutoTarget.HasValue;
            Vector2 mv = control && input != null ? input.Move.ReadValue<Vector2>() : Vector2.zero;
            if (mv.sqrMagnitude > 1f) mv.Normalize();
            bool sprint = control && input != null && input.Sprint.IsPressed();

            Vector3 fwd = Vector3.forward, right = Vector3.right;
            if (cameraTransform != null)
            {
                fwd = cameraTransform.forward; fwd.y = 0; fwd.Normalize();
                right = cameraTransform.right; right.y = 0; right.Normalize();
            }
            Vector3 wish = (fwd * mv.y + right * mv.x);
            // keyboard: Shift to run. Stick / touch joystick: push all the way to run.
            bool analogRun = input != null && input.LastDevice != WWDevice.KeyboardMouse && mv.magnitude > 0.95f;
            float targetSpeed = (sprint || analogRun ? runSpeed : walkSpeed) * mv.magnitude;

            if (AutoTarget.HasValue) // walking by itself (cut-scene)
            {
                var to = AutoTarget.Value - transform.position; to.y = 0;
                if (to.magnitude < 0.3f) { AutoTarget = null; wish = Vector3.zero; targetSpeed = 0f; }
                else { wish = to.normalized; targetSpeed = walkSpeed * autoSpeed * Mathf.Clamp01(to.magnitude / 0.6f + 0.35f); }
            }

            Vector3 horiz = new Vector3(velocity.x, 0, velocity.z);
            horiz = Vector3.MoveTowards(horiz, wish.normalized * targetSpeed, acceleration * Time.deltaTime);
            velocity.x = horiz.x; velocity.z = horiz.z;
            Speed01 = Mathf.Clamp01(horiz.magnitude / runSpeed);

            if (controller.isGrounded) { coyote = 0.12f; if (velocity.y < 0) velocity.y = -2f; }
            else coyote -= Time.deltaTime;

            // Space / A also moves the dialogue on: the press that closes a conversation must not make the Mender hop.
            if (control && input != null && input.Jump.WasPressedThisFrame() && coyote > 0 && !WWUIState.JustClosed)
            {
                velocity.y = jumpSpeed; coyote = 0; Jumped?.Invoke();
            }
            velocity.y += gravity * Time.deltaTime;
            controller.Move(velocity * Time.deltaTime);

            if (controller.isGrounded && !wasGrounded) Landed?.Invoke();
            wasGrounded = controller.isGrounded;

            if (model != null && horiz.sqrMagnitude > 0.05f)
            {
                var target = Quaternion.LookRotation(horiz.normalized, Vector3.up);
                model.rotation = Quaternion.RotateTowards(model.rotation, target, turnSpeed * Time.deltaTime);
            }

            // ---- checkpoints: remember the last safe spot on the paths; save it now and then
            checkpointTimer -= Time.deltaTime;
            if (checkpointTimer <= 0f && controller.isGrounded && WWNav.OnPaths(transform.position))
            { checkpointTimer = checkpointEvery; checkpoint = transform.position; hasCheckpoint = true; }
            saveTimer -= Time.deltaTime;
            if (saveTimer <= 0f) { saveTimer = 3f; RememberPosition(); }

            if (transform.position.y < -20f) Respawn();
        }

        /// Back to the last checkpoint (or the scene's spawn point if there is none yet).
        public void Respawn()
        {
            controller.enabled = false;
            if (hasCheckpoint) transform.position = checkpoint + Vector3.up * 0.1f; else transform.SetPositionAndRotation(spawnPos, spawnRot);
            velocity = Vector3.zero;
            controller.enabled = true;
        }

        public void Teleport(Vector3 pos)
        {
            controller.enabled = false; transform.position = pos; velocity = Vector3.zero; controller.enabled = true;
        }
    }
}
