using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MonsterConqueror.AI
{
    /// <summary>Kamera third-person yang mengikuti Player dan bisa diorbitkan seperti kamera Roblox.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerCameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField, Min(0.1f)] private float distance = 7f;
        [SerializeField, Min(0.1f)] private float minDistance = 3f;
        [SerializeField, Min(0.1f)] private float maxDistance = 12f;
        [SerializeField, Min(0f)] private float lookHeight = 1.2f;
        [SerializeField, Range(5f, 80f)] private float pitch = 22f;
        [SerializeField, Min(0f)] private float followSmoothness = 12f;
        [SerializeField, Min(0f)] private float mouseSensitivity = 0.15f;
        [SerializeField, Min(0f)] private float zoomSensitivity = 1.5f;

        private float yaw;
        private bool initialized;

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            if (target != null)
            {
                yaw = target.eulerAngles.y;
                initialized = true;
            }
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player == null)
                    player = GameObject.Find("Player");
                if (player != null)
                    SetTarget(player.transform);
            }

            if (target == null)
                return;

            if (!initialized)
            {
                yaw = target.eulerAngles.y;
                initialized = true;
            }

            ReadOrbitInput();

            Vector3 lookPoint = target.position + Vector3.up * lookHeight;
            Quaternion orbitRotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 desiredPosition = lookPoint + orbitRotation * (Vector3.back * distance);

            float smoothing = 1f - Mathf.Exp(-followSmoothness * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothing);

            Vector3 lookDirection = lookPoint - transform.position;
            if (lookDirection.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(lookDirection, Vector3.up);
        }

        private void ReadOrbitInput()
        {
            Vector2 mouseDelta = Vector2.zero;
            bool orbitHeld = false;
            float scroll = 0f;

#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                orbitHeld = mouse.rightButton.isPressed;
                mouseDelta = mouse.delta.ReadValue();
                scroll = mouse.scroll.ReadValue().y * 0.01f;
            }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetMouseButton(1))
            {
                orbitHeld = true;
                mouseDelta = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 20f;
            }
            scroll = Input.GetAxis("Mouse ScrollWheel");
#endif

            if (orbitHeld)
            {
                yaw += mouseDelta.x * mouseSensitivity;
                pitch = Mathf.Clamp(pitch - mouseDelta.y * mouseSensitivity, 8f, 65f);
            }

            if (Mathf.Abs(scroll) > 0.001f)
                distance = Mathf.Clamp(distance - scroll * zoomSensitivity, minDistance, maxDistance);
        }
    }
}
