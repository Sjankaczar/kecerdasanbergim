using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MonsterConqueror.AI
{
    /// <summary>Tahan klik kanan untuk orbit atau klik dua kali untuk free look.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerCameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField, Min(0.1f)] private float distance = 7f;
        [SerializeField, Min(0.1f)] private float minDistance = 3f;
        [SerializeField, Min(0.1f)] private float maxDistance = 12f;
        [SerializeField, Min(0f)] private float lookHeight = 1.2f;
        [SerializeField, Range(8f, 65f)] private float pitch = 26f;
        [SerializeField, Min(0f)] private float positionFollowRate = 9f;
        [SerializeField, Min(0f)] private float orbitSensitivity = 0.075f;
        [SerializeField, Min(1f)] private float orbitMaxSpeed = 85f;
        [SerializeField, Min(0f)] private float zoomSensitivity = 0.8f;
        [SerializeField] private LayerMask collisionMask = ~0;
        [SerializeField, Min(0.01f)] private float collisionRadius = 0.24f;

        private readonly RaycastHit[] collisionHits = new RaycastHit[16];
        private float yaw;
        private float orbitYaw;
        private float displayedPitch;
        private float displayedDistance;
        private float boomDistance;
        private Vector3 smoothedLookPoint;
        private bool initialized;
        private bool orbitHeld;
        private const float DoubleClickWindow = 0.35f;
        private float lastRightPress = float.NegativeInfinity;
        private bool freeLook;
        private bool ignoreUntilRelease;
        private bool capturedCursor;
        private CursorLockMode previousCursorLock;

        public void SetTarget(Transform newTarget)
        {
            if (target == newTarget)
                return;
            target = newTarget;
            initialized = false;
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
            {
                CancelOrbit();
                return;
            }

            Vector3 lookPoint = target.position + Vector3.up * lookHeight;
            if (!initialized)
            {
                yaw = transform.eulerAngles.y;
                orbitYaw = yaw;
                displayedPitch = pitch;
                displayedDistance = distance;
                boomDistance = distance;
                smoothedLookPoint = lookPoint;
                initialized = true;
            }

            ReadOrbitInput();

            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;

            float orbitBlend = 1f - Mathf.Exp(-12f * dt);
            yaw = Mathf.MoveTowardsAngle(yaw, Mathf.LerpAngle(yaw, orbitYaw, orbitBlend), orbitMaxSpeed * dt);

            displayedPitch = Mathf.MoveTowards(displayedPitch, Mathf.Lerp(displayedPitch, pitch, orbitBlend),
                orbitMaxSpeed * dt);
            displayedDistance = Mathf.Lerp(displayedDistance, distance, 1f - Mathf.Exp(-7f * dt));
            float followBlend = positionFollowRate > 0f ? 1f - Mathf.Exp(-positionFollowRate * dt) : 1f;
            float height = Mathf.Lerp(smoothedLookPoint.y, lookPoint.y, 1f - Mathf.Exp(-4.5f * dt));
            smoothedLookPoint = Vector3.Lerp(smoothedLookPoint, lookPoint, followBlend);
            smoothedLookPoint.y = height;
            Quaternion orbitRotation = Quaternion.Euler(displayedPitch, yaw, 0f);
            Vector3 castDirection = orbitRotation * Vector3.back;
            float clearDistance = FindClearDistance(smoothedLookPoint, castDirection, displayedDistance);
            boomDistance = Mathf.Min(clearDistance, Mathf.Lerp(boomDistance, displayedDistance, 1f - Mathf.Exp(-3f * dt)));
            Vector3 desiredPosition = smoothedLookPoint + castDirection * boomDistance;
            transform.SetPositionAndRotation(desiredPosition, orbitRotation);
        }

        private float FindClearDistance(Vector3 origin, Vector3 direction, float desiredDistance)
        {
            int count = Physics.SphereCastNonAlloc(origin, collisionRadius, direction, collisionHits,
                desiredDistance, collisionMask, QueryTriggerInteraction.Ignore);
            RaycastHit[] hits = collisionHits;
            if (count == collisionHits.Length)
            {
                hits = Physics.SphereCastAll(origin, collisionRadius, direction, desiredDistance,
                    collisionMask, QueryTriggerInteraction.Ignore);
                count = hits.Length;
            }

            float nearest = desiredDistance;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = hits[i];
                Transform obstacle = hit.collider.transform;
                if (obstacle == target || obstacle.IsChildOf(target))
                    continue;
                nearest = Mathf.Min(nearest, hit.distance);
            }
            return Mathf.Max(0.05f, nearest);
        }

        private void ReadOrbitInput()
        {
            if (!Application.isFocused || Time.timeScale <= 0f || CampaignPanel.Open ||
                MonsterConqueror.UI.UpgradePanel.Open)
            {
                CancelOrbit();
                return;
            }
            ReadMouse(out bool held, out bool pressed, out Vector2 mouseDelta, out float scroll);
            if (pressed)
            {
                float now = Time.unscaledTime;
                ignoreUntilRelease = freeLook;
                freeLook = !freeLook && now - lastRightPress <= DoubleClickWindow;
                lastRightPress = freeLook || ignoreUntilRelease ? float.NegativeInfinity : now;
            }
            if (!held) ignoreUntilRelease = false;
            held = freeLook || (held && !ignoreUntilRelease);
            if (held && !orbitHeld)
            {
                orbitYaw = yaw;
                SetCursorCaptured(true);
            }
            else if (!held && orbitHeld)
            {
                EndOrbit();
            }
            else if (held)
            {
                float yawDelta = Mathf.DeltaAngle(yaw, orbitYaw) + mouseDelta.x * orbitSensitivity;
                orbitYaw = Mathf.Repeat(yaw + Mathf.Clamp(yawDelta, -24f, 24f), 360f);
                pitch = Mathf.Clamp(pitch - mouseDelta.y * orbitSensitivity, 8f, 65f);
            }
            orbitHeld = held;

            if (Application.isFocused && Mathf.Abs(scroll) > 0.001f)
                distance = Mathf.Clamp(distance - scroll * zoomSensitivity, minDistance, maxDistance);
        }

        private static void ReadMouse(out bool held, out bool pressed, out Vector2 delta, out float scroll)
        {
#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                held = mouse.rightButton.isPressed;
                pressed = mouse.rightButton.wasPressedThisFrame;
                delta = mouse.delta.ReadValue();
                scroll = mouse.scroll.ReadValue().y * 0.01f;
                return;
            }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            held = Input.GetMouseButton(1);
            pressed = Input.GetMouseButtonDown(1);
            delta = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 20f;
            scroll = Input.GetAxis("Mouse ScrollWheel");
#else
            held = false;
            pressed = false;
            delta = Vector2.zero;
            scroll = 0f;
#endif
        }

        private void SetCursorCaptured(bool capture)
        {
            if (capturedCursor == capture)
                return;
            if (capture)
            {
                previousCursorLock = Cursor.lockState;
                Cursor.lockState = CursorLockMode.Locked;
            }
            else
            {
                Cursor.lockState = previousCursorLock;
            }
            capturedCursor = capture;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
                CancelOrbit();
        }

        private void OnDisable() => CancelOrbit();

        public void CancelOrbit()
        {
            freeLook = false;
            lastRightPress = float.NegativeInfinity;
            ignoreUntilRelease = true;
            if (orbitHeld)
                EndOrbit();
        }

        private void EndOrbit()
        {
            orbitHeld = false;
            SetCursorCaptured(false);
        }
    }
}
