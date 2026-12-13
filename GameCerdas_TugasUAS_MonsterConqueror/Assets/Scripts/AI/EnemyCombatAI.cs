using UnityEngine;
using UnityEngine.AI;

namespace MonsterConqueror.AI
{
    /// <summary>Minimal melee response for the existing prototype enemies.</summary>
    [DisallowMultipleComponent]
    public sealed class EnemyCombatAI : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float attackRange = 1.6f;
        [SerializeField, Min(0.1f)] private float attackCooldown = 1.4f;
        [SerializeField, Min(1)] private int attackDamage = 8;
        [SerializeField, Min(0)] private int experienceReward = 25;
        private Transform target;
        private NavMeshAgent agent;
        private float nextAttack;
        public void Configure(int damage, int reward, float cooldown, float range)
        {
            attackDamage = Mathf.Max(1, damage);
            experienceReward = Mathf.Max(0, reward);
            attackCooldown = Mathf.Max(0.1f, cooldown);
            attackRange = Mathf.Max(0.1f, range);
        }
        private void Awake() { agent = GetComponent<NavMeshAgent>(); }
        private void Start()
        {
            var health = GetComponent<CombatantHealth>();
            if (health != null) health.Died += OnDied;
        }
        private void OnDestroy() { var health = GetComponent<CombatantHealth>(); if (health != null) health.Died -= OnDied; }
        private void OnDied(CombatantHealth _)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            PlayerExperience experience = player != null ? player.GetComponent<PlayerExperience>() : null;
            if (experience != null) experience.AddExperience(experienceReward);
            var fsm = GetComponent<ForestEnemyFSM>(); if (fsm != null) fsm.enabled = false;
            if (agent != null) { agent.isStopped = true; agent.enabled = false; }
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            Destroy(gameObject, 2f);
        }
        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            if (target == null) { var player = GameObject.FindGameObjectWithTag("Player"); if (player != null) target = player.transform; }
            var ownHealth = GetComponent<CombatantHealth>();
            if (target == null || (ownHealth != null && ownHealth.IsDead)) return;
            var playerHealth = target.GetComponent<CombatantHealth>();
            if (playerHealth == null || playerHealth.IsDead) return;
            float distance = Vector3.Distance(transform.position, target.position);
            if (distance <= attackRange && Time.time >= nextAttack && !SafeSpawnZone.IsProtected(target.position))
            {
                Vector3 origin = transform.position + Vector3.up * Mathf.Min(0.9f, attackRange * 0.5f);
                Vector3 destination = target.position + Vector3.up * 0.7f;
                Vector3 rayDirection = destination - origin;
                float rayDistance = rayDirection.magnitude;
                foreach (RaycastHit obstruction in Physics.RaycastAll(origin, rayDirection.normalized, rayDistance,
                    ~0, QueryTriggerInteraction.Ignore))
                {
                    if (obstruction.transform == transform || obstruction.transform.IsChildOf(transform) ||
                        obstruction.transform == target || obstruction.transform.IsChildOf(target)) continue;
                    return;
                }
                nextAttack = Time.time + attackCooldown;
                Vector3 face = target.position - transform.position; face.y = 0f;
                if (face.sqrMagnitude > 0.01f) transform.forward = face.normalized;
                GetComponentInChildren<LoveBombMonsterGait>()?.Strike();
                playerHealth.TakeDamage(attackDamage);
            }
        }
    }
}
