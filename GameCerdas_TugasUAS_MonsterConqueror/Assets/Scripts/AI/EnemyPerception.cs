using UnityEngine;

namespace MonsterConqueror.AI
{
    /// <summary>Perception sederhana sesuai Praktikum 05: range, field of view, dan line of sight.</summary>
    [DisallowMultipleComponent]
    public sealed class EnemyPerception : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField, Min(0.1f)] private float visionRange = 8f;
        [SerializeField, Range(1f, 360f)] private float visionAngle = 80f;
        [SerializeField, Min(0f)] private float eyeHeight = 1.4f;
        [SerializeField] private LayerMask obstacleMask = ~0;

        public Transform Target => target;
        public bool CanSeeTarget { get; private set; }
        public float DistanceToTarget => target == null
            ? Mathf.Infinity
            : Vector3.Distance(transform.position, target.position);

        public void Configure(float range, float angle)
        {
            visionRange = Mathf.Max(0.1f, range);
            visionAngle = Mathf.Clamp(angle, 1f, 360f);
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
        }

        private void Update()
        {
            if (target == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player == null)
                    player = GameObject.Find("Player");
                if (player != null)
                    target = player.transform;
            }

            CanSeeTarget = CheckVisibility();
        }

        private bool CheckVisibility()
        {
            if (target == null)
                return false;

            Vector3 origin = transform.position + Vector3.up * eyeHeight;
            Vector3 destination = target.position + Vector3.up * 0.8f;
            Vector3 direction = destination - origin;
            float distance = direction.magnitude;

            if (distance > visionRange || distance < 0.001f)
                return false;

            if (Vector3.Angle(transform.forward, direction) > visionAngle * 0.5f)
                return false;

            RaycastHit[] hits = Physics.RaycastAll(
                origin,
                direction / distance,
                distance,
                obstacleMask,
                QueryTriggerInteraction.Ignore
            );

            foreach (RaycastHit hit in hits)
            {
                Transform hitTransform = hit.collider.transform;
                if (hitTransform == target || hitTransform.IsChildOf(target) ||
                    hitTransform == transform || hitTransform.IsChildOf(transform))
                    continue;

                return false;
            }

            return true;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = CanSeeTarget ? Color.red : Color.yellow;
            Gizmos.DrawWireSphere(transform.position, visionRange);

            Vector3 left = Quaternion.Euler(0f, -visionAngle * 0.5f, 0f) * transform.forward;
            Vector3 right = Quaternion.Euler(0f, visionAngle * 0.5f, 0f) * transform.forward;
            Gizmos.DrawRay(transform.position + Vector3.up * eyeHeight, left * visionRange);
            Gizmos.DrawRay(transform.position + Vector3.up * eyeHeight, right * visionRange);
        }
    }
}
