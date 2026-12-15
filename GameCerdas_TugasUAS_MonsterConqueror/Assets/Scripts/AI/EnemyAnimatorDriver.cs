using UnityEngine;
using UnityEngine.AI;

namespace MonsterConqueror.AI
{
    [DisallowMultipleComponent]
    public sealed class EnemyAnimatorDriver : MonoBehaviour
    {
        private static readonly int MovingParameter = Animator.StringToHash("Moving");
        private Animator animator;
        private NavMeshAgent agent;
        private bool hasMoving;
        private float movingUntil;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            hasMoving = HasMovingParameter(animator);
        }

        private void Start()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            hasMoving = HasMovingParameter(animator);
            agent = GetComponentInParent<NavMeshAgent>();
        }

        private void LateUpdate()
        {
            if (animator == null || !hasMoving) return;
            if (agent == null) agent = GetComponentInParent<NavMeshAgent>();
            float speed = agent != null && agent.enabled && agent.isOnNavMesh ? agent.velocity.magnitude : 0f;
            if (speed > 0.12f) movingUntil = Time.time + 0.1f;
            bool moving = Time.time < movingUntil;
            if (animator.GetBool(MovingParameter) != moving)
                animator.SetBool(MovingParameter, moving);
        }

        private static bool HasMovingParameter(Animator candidate)
        {
            if (candidate == null || candidate.runtimeAnimatorController == null) return false;
            foreach (AnimatorControllerParameter parameter in candidate.parameters)
                if (parameter.type == AnimatorControllerParameterType.Bool && parameter.nameHash == MovingParameter)
                    return true;
            return false;
        }
    }
}
