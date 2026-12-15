using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MonsterConqueror.AI
{
    /// <summary>Kontrol modul 05: WASD/panah, CharacterController, dan gravitasi.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class SimplePlayerController : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float moveSpeed = 5f;
        [SerializeField, Min(1f)] private float sprintMultiplier = 1.5f;
        [SerializeField, Min(0f)] private float sprintStaminaPerSecond = 14f;
        // Gravitasi diperkuat dari 9.81 agar lompatan terasa membumi, bukan seperti di bulan.
        [SerializeField] private float gravity = -20f;
        // Cukup untuk melewati rintangan kecil; tidak perlu melompat setinggi 2.5 meter.
        [SerializeField, Min(0f)] private float jumpHeight = 1.1f;

        private CharacterController controller;
        private PlayerActionController actions;
        private Transform viewTransform;
        private float verticalVelocity;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            Camera viewCamera = Camera.main;
            if (viewCamera == null)
                viewCamera = FindAnyObjectByType<Camera>();
            if (viewCamera != null)
                viewTransform = viewCamera.transform;
        }

        private void Start() => actions = GetComponent<PlayerActionController>();

        private void Update()
        {
            if (GetComponent<CombatantHealth>()?.IsDead == true)
                return;
            if (MonsterConqueror.UI.UpgradePanel.Open)
            {
                if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
                else verticalVelocity += gravity * Time.deltaTime;
                controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);
                return;
            }
            if (viewTransform == null)
            {
                Camera viewCamera = Camera.main;
                if (viewCamera == null)
                    viewCamera = FindAnyObjectByType<Camera>();
                if (viewCamera != null)
                    viewTransform = viewCamera.transform;
            }

            Vector2 input = ReadMoveInput();
            bool moving = input.sqrMagnitude > 0.001f;
            Vector3 forward = viewTransform != null ? viewTransform.forward : Vector3.forward;
            Vector3 movementForward = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, movementForward);
            Vector3 movement = right * input.x + movementForward * input.y;
            movement = Vector3.ClampMagnitude(movement, 1f);

            bool grounded = controller.isGrounded;
            if (grounded && verticalVelocity < 0f)
                verticalVelocity = -2f;

            float gravityMagnitude = Mathf.Abs(gravity);
            if (grounded && WasJumpPressedThisFrame())
                verticalVelocity = Mathf.Sqrt(2f * gravityMagnitude * jumpHeight);
            else
                verticalVelocity -= gravityMagnitude * Time.deltaTime;

            PlayerRuntimeStats stats = GetComponent<PlayerRuntimeStats>();
            float currentSpeed = stats != null ? stats.MovementSpeed : moveSpeed;
            if (moving && IsSprintHeld() && (stats == null || stats.SpendStamina(sprintStaminaPerSecond * Time.deltaTime)))
                currentSpeed *= sprintMultiplier;
            Vector3 velocity = movement * currentSpeed + Vector3.up * verticalVelocity;
            controller.Move(velocity * Time.deltaTime);

            if (movement.sqrMagnitude > 0.01f && !(actions && actions.FaceAttackTarget()))
                transform.forward = movement.normalized;
        }

        private static Vector2 ReadMoveInput()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                int horizontal = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0) -
                                 (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0);
                int vertical = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0) -
                               (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0);
                return new Vector2(horizontal, vertical);
            }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#else
            return Vector2.zero;
#endif
        }

        private static bool IsSprintHeld()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null) return Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#else
            return false;
#endif
        }

        private static bool WasJumpPressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
                return Keyboard.current.spaceKey.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Space);
#else
            return false;
#endif
        }
    }
}
