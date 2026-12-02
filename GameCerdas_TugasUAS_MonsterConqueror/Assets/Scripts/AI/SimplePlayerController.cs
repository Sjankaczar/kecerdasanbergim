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
        [SerializeField] private float gravity = -9.81f;

        private CharacterController controller;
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

        private void Update()
        {
            if (viewTransform == null)
            {
                Camera viewCamera = Camera.main;
                if (viewCamera == null)
                    viewCamera = FindAnyObjectByType<Camera>();
                if (viewCamera != null)
                    viewTransform = viewCamera.transform;
            }

            Vector2 input = ReadMoveInput();
            Vector3 forward = viewTransform != null ? viewTransform.forward : Vector3.forward;
            Vector3 right = viewTransform != null ? viewTransform.right : Vector3.right;
            forward = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
            right = Vector3.ProjectOnPlane(right, Vector3.up).normalized;

            Vector3 movement = right * input.x + forward * input.y;
            movement = Vector3.ClampMagnitude(movement, 1f);

            if (controller.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f;

            verticalVelocity += gravity * Time.deltaTime;
            Vector3 velocity = movement * moveSpeed + Vector3.up * verticalVelocity;
            controller.Move(velocity * Time.deltaTime);

            if (movement.sqrMagnitude > 0.01f)
                transform.forward = movement.normalized;
        }

        private static Vector2 ReadMoveInput()
        {
            Vector2 input = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                input.x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f) -
                          (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
                input.y = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f) -
                          (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f);
            }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            if (input.sqrMagnitude < 0.001f)
                input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif

            return input;
        }
    }
}
