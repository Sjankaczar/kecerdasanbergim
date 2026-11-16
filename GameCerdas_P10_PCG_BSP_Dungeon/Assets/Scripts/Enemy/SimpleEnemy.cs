using UnityEngine;
using UnityEngine.AI;

public class SimpleEnemy : MonoBehaviour
{
    [Header("Roaming")]
    [SerializeField, Min(0.1f)] private float arrivalDistance = 0.6f;
    [SerializeField, Min(0.1f)] private float stuckTimeout = 3f;
    [SerializeField, Min(0.01f)] private float minimumProgress = 0.15f;
    [SerializeField, Min(0f)] private float repathDelay = 1f;
    [SerializeField, Min(1)] private int destinationAttempts = 20;

    private NavMeshAgent agent;
    private Vector3[] roamingPoints;
    private NavMeshPath testPath;
    private Vector3 lastPosition;
    private float stuckTimer;
    private float repathTimer;
    private bool hasDestination;

    public void InitializeRoaming(Vector3[] points)
    {
        roamingPoints = points;
    }

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        testPath = new NavMeshPath();
    }

    private void Start()
    {
        if (agent == null)
        {
            Debug.LogError("SimpleEnemy membutuhkan NavMeshAgent.", this);
            enabled = false;
            return;
        }

        // Give agents different right-of-way values so head-on encounters are less likely to oscillate.
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
        agent.avoidancePriority = Random.Range(15, 85);

        lastPosition = transform.position;
        if (!agent.isOnNavMesh)
        {
            // The enemy prefab's pivot is at capsule center, so search from its current height.
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, agent.height, agent.areaMask))
            {
                agent.Warp(hit.position + Vector3.up * (agent.height * 0.5f));
            }
        }

        if (!agent.isOnNavMesh)
        {
            Debug.LogWarning("Enemy tidak berada di atas NavMesh; roaming tidak dapat dimulai.", this);
            enabled = false;
            return;
        }

        PickNextDestination();
    }

    private void Update()
    {
        if (agent == null || !agent.isOnNavMesh)
        {
            return;
        }

        if (repathTimer > 0f)
        {
            repathTimer -= Time.deltaTime;
        }

        if (!agent.pathPending &&
            (!hasDestination || !agent.hasPath || agent.pathStatus != NavMeshPathStatus.PathComplete))
        {
            if (repathTimer <= 0f)
            {
                PickNextDestination();
            }

            return;
        }

        if (!agent.pathPending && agent.remainingDistance <= arrivalDistance)
        {
            if (repathTimer <= 0f)
            {
                PickNextDestination();
            }

            return;
        }

        TrackProgress();
    }

    private void TrackProgress()
    {
        float moved = Vector3.Distance(transform.position, lastPosition);
        if (moved >= minimumProgress)
        {
            stuckTimer = 0f;
            lastPosition = transform.position;
            return;
        }

        stuckTimer += Time.deltaTime;
        if (stuckTimer >= stuckTimeout && repathTimer <= 0f)
        {
            PickNextDestination();
        }
    }

    private void PickNextDestination()
    {
        if (roamingPoints == null || roamingPoints.Length == 0)
        {
            hasDestination = false;
            return;
        }

        for (int attempt = 0; attempt < destinationAttempts; attempt++)
        {
            Vector3 candidate = roamingPoints[Random.Range(0, roamingPoints.Length)];
            if (Vector3.Distance(transform.position, candidate) <= arrivalDistance * 2f)
            {
                continue;
            }

            Vector3 sampleOrigin = candidate + Vector3.up * (agent.height * 0.5f);
            if (!NavMesh.SamplePosition(sampleOrigin, out NavMeshHit hit, agent.height, agent.areaMask))
            {
                continue;
            }

            if (!agent.CalculatePath(hit.position, testPath) || testPath.status != NavMeshPathStatus.PathComplete)
            {
                continue;
            }

            hasDestination = agent.SetDestination(hit.position);
            if (hasDestination)
            {
                stuckTimer = 0f;
                lastPosition = transform.position;
                repathTimer = repathDelay;
                return;
            }
        }

        hasDestination = false;
        repathTimer = repathDelay;
    }
}
