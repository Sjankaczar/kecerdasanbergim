using UnityEngine;
using UnityEngine.AI;

namespace MonsterConqueror.AI
{
    /// <summary>FSM ringan: Patrol -> Chase -> Search -> Patrol, menggunakan NavMeshAgent.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavMeshAgent), typeof(EnemyPerception))]
    public sealed class ForestEnemyFSM : MonoBehaviour
    {
        public enum State { Patrol, Chase, Search }

        [SerializeField, Min(0.1f)] private float patrolSpeed = 1.8f;
        [SerializeField, Min(0.1f)] private float chaseSpeed = 2f;
        [SerializeField, Min(0.1f)] private float searchDuration = 3f;
        [SerializeField, Min(0.1f)] private float destinationArrivalDistance = 0.8f;

        public State CurrentState { get; private set; } = State.Patrol;

        private NavMeshAgent agent;
        private EnemyPerception perception;
        private Vector3 packCenter;
        private float roamRadius;
        private float searchTimer;
        private float stuckTimer;
        private Vector3 lastPosition;
        private Vector3 lastSeenPosition;

        public void Configure(Vector3 center, float radius, float patrol = 1.8f, float chase = 2f)
        {
            packCenter = center;
            roamRadius = Mathf.Max(1f, radius);
            patrolSpeed = Mathf.Max(0.1f, patrol);
            chaseSpeed = Mathf.Max(0.1f, chase);
        }

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            perception = GetComponent<EnemyPerception>();
        }

        private void Start()
        {
            if (agent == null || !agent.isOnNavMesh)
            {
                Debug.LogWarning("ForestEnemyFSM: agent belum berada di NavMesh.", this);
                enabled = false;
                return;
            }

            agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            agent.avoidancePriority = Random.Range(20, 80);
            lastPosition = transform.position;
            EnterPatrol();
        }

        private void Update()
        {
            if (agent == null || !agent.isOnNavMesh)
                return;

            var boss = GetComponent<BossEncounter>();
            if (boss && boss.State != BossEncounter.Phase.Hunting) return;
            // Transisi prioritas: terlihat -> Chase; target hilang -> Search.
            if (perception != null && perception.CanSeeTarget)
            {
                lastSeenPosition = perception.Target.position;
                if (CurrentState != State.Chase)
                    ChangeState(State.Chase);
            }
            else if (CurrentState == State.Chase)
            {
                ChangeState(State.Search);
            }

            switch (CurrentState)
            {
                case State.Patrol:
                    UpdatePatrol();
                    break;
                case State.Chase:
                    UpdateChase();
                    break;
                case State.Search:
                    UpdateSearch();
                    break;
            }
        }

        private void ChangeState(State next)
        {
            if (CurrentState == next)
                return;

            CurrentState = next;
            switch (next)
            {
                case State.Patrol:
                    EnterPatrol();
                    break;
                case State.Chase:
                    agent.speed = chaseSpeed;
                    agent.isStopped = false;
                    Debug.Log($"{name} -> Chase", this);
                    break;
                case State.Search:
                    searchTimer = searchDuration;
                    agent.speed = patrolSpeed;
                    agent.isStopped = false;
                    agent.SetDestination(lastSeenPosition);
                    Debug.Log($"{name} -> Search", this);
                    break;
            }
        }

        private void EnterPatrol()
        {
            agent.speed = patrolSpeed;
            agent.isStopped = false;
            PickPatrolDestination();
            Debug.Log($"{name} -> Patrol", this);
        }

        private void UpdatePatrol()
        {
            if (Arrived() || IsStuck())
                PickPatrolDestination();
        }

        private void UpdateChase()
        {
            if (perception != null && perception.Target != null)
            {
                lastSeenPosition = perception.Target.position;
                agent.SetDestination(lastSeenPosition);
            }
        }

        private void UpdateSearch()
        {
            searchTimer -= Time.deltaTime;
            if (Arrived() || searchTimer <= 0f)
                ChangeState(State.Patrol);
        }

        private void PickPatrolDestination()
        {
            for (int attempt = 0; attempt < 12; attempt++)
            {
                Vector2 offset = Random.insideUnitCircle * roamRadius;
                Vector3 candidate = packCenter + new Vector3(offset.x, 0f, offset.y);
                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, roamRadius, agent.areaMask))
                    continue;

                NavMeshPath path = new NavMeshPath();
                if (agent.CalculatePath(hit.position, path) && path.status == NavMeshPathStatus.PathComplete)
                {
                    agent.SetDestination(hit.position);
                    stuckTimer = 0f;
                    lastPosition = transform.position;
                    return;
                }
            }

            // Tetap membatasi roam ke area pack, tetapi tidak mematikan agent jika sampel NavMesh gagal.
            agent.SetDestination(packCenter);
        }

        private bool Arrived()
        {
            return !agent.pathPending && agent.hasPath &&
                   agent.remainingDistance <= destinationArrivalDistance;
        }

        private bool IsStuck()
        {
            if (Vector3.Distance(transform.position, lastPosition) > 0.2f)
            {
                lastPosition = transform.position;
                stuckTimer = 0f;
                return false;
            }

            stuckTimer += Time.deltaTime;
            if (stuckTimer < 2.5f)
                return false;

            stuckTimer = 0f;
            return true;
        }
    }
}
