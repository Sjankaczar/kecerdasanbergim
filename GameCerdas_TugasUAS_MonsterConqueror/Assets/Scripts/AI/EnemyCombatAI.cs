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
        [SerializeField, Min(0)] private int damageFrame = 26;
        [SerializeField, Min(0)] private int experienceReward = 25;
        public int AttackDamage => attackDamage;
        private const string AttackStateName = "Attack";
        private static readonly int AttackParameter = Animator.StringToHash(AttackStateName);
        private Transform target;
        private NavMeshAgent agent;
        private Animator animator;
        private bool animatorHasAttack;
        private float nextAttack;
        private float damageNormalized = 26f / 68f;
        private bool pendingHit;
        private CombatantHealth pendingHealth;
        private Transform pendingVictim;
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

            animator = GetComponentInChildren<Animator>();
            animatorHasAttack = HasAttackTrigger(animator);
            damageNormalized = ResolveDamageNormalized();
        }

        // Frame damage diubah menjadi normalized time clip Attack (0..1).
        private float ResolveDamageNormalized()
        {
            if (animator == null || animator.runtimeAnimatorController == null)
                return 0f;

            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                if (clip.name != AttackStateName) continue;
                float frameRate = clip.frameRate > 0f ? clip.frameRate : 30f;
                float totalFrames = clip.length * frameRate;
                if (totalFrames <= 0f) return 0f;
                return Mathf.Clamp01(damageFrame / totalFrames);
            }
            return 0f;
        }

        // Hanya aksi bila controller memang punya parameter Attack, agar enemy lain
        // yang tidak beranimasi serangan tidak memunculkan warning setiap serangan.
        private static bool HasAttackTrigger(Animator candidate)
        {
            if (candidate == null || candidate.runtimeAnimatorController == null)
                return false;

            foreach (AnimatorControllerParameter parameter in candidate.parameters)
                if (parameter.type == AnimatorControllerParameterType.Trigger && parameter.nameHash == AttackParameter)
                    return true;
            return false;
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
            ResolvePendingHit();

            if (Time.timeScale <= 0f) return;
            if (target == null) { var player = GameObject.FindGameObjectWithTag("Player"); if (player != null) target = player.transform; }
            var ownHealth = GetComponent<CombatantHealth>();
            if (target == null || (ownHealth != null && ownHealth.IsDead)) return;
            var playerHealth = target.GetComponent<CombatantHealth>();
            if (playerHealth == null || playerHealth.IsDead) return;
            float distance = Vector3.Distance(transform.position, target.position);
            if (distance <= attackRange && Time.time >= nextAttack && !IsAttackPlaying() &&
                !SafeSpawnZone.IsProtected(target.position))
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
                if (animatorHasAttack)
                {
                    animator.SetTrigger(AttackParameter);
                    pendingHit = true;
                    pendingHealth = playerHealth;
                    pendingVictim = target;
                }
                else playerHealth.TakeDamage(attackDamage);
            }
        }

        // Serangan baru dimulai setelah state Attack yang sedang berjalan selesai,
        // supaya clip selalu restart dari frame 0 dan hitungan frame tetap akurat.
        private bool IsAttackPlaying()
        {
            return animatorHasAttack && animator != null &&
                   animator.GetCurrentAnimatorStateInfo(0).IsName(AttackStateName);
        }

        // Damage baru masuk ketika animasi Attack benar-benar mencapai frame damage.
        private void ResolvePendingHit()
        {
            if (!pendingHit || animator == null) return;

            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            if (!state.IsName(AttackStateName)) return;
            if (state.normalizedTime < damageNormalized) return;

            pendingHit = false;
            var ownHealth = GetComponent<CombatantHealth>();
            if (ownHealth != null && ownHealth.IsDead) return;
            if (pendingHealth == null || pendingHealth.IsDead) return;
            if (pendingVictim == null) return;
            if (Vector3.Distance(transform.position, pendingVictim.position) > attackRange) return;

            pendingHealth.TakeDamage(attackDamage);
        }
    }
}
