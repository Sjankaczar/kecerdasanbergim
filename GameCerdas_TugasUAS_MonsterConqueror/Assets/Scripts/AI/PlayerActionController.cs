using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MonsterConqueror.AI
{
    /// <summary>Combat and dodge input, kept separate from locomotion and camera controls.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerActionController : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float attackRange = 2.2f;
        [SerializeField, Min(0.1f)] private float attackRadius = 0.85f;
        [SerializeField, Min(0f)] private float attackCooldown = 0.55f;
        [SerializeField, Min(0f)] private float attackStartup = 0.12f;
        [SerializeField, Min(0f)] private float activeWindow = 0.08f;
        [SerializeField, Min(0f)] private float recovery = 0.35f;
        [SerializeField, Min(0f)] private float lightStaminaCost = 10f;
        [SerializeField, Min(0f)] private float heavyStaminaCost = 30f;
        [SerializeField, Min(0f)] private float dodgeStaminaCost = 25f;
        [SerializeField, Min(0.1f)] private float dodgeDistance = 3f;
        [SerializeField, Min(0.01f)] private float dodgeDuration = 0.2f;
        private PlayerRuntimeStats stats;
        private CharacterController character;
        private float nextAttack;
        private float dodgeUntil;
        private Vector3 dodgeDirection;
        public CombatantHealth CurrentTarget { get; private set; }

        private void Awake() { stats = GetComponent<PlayerRuntimeStats>(); character = GetComponent<CharacterController>(); }
        private void Update()
        {
            if (Time.timeScale <= 0f || CampaignPanel.Open || MonsterConqueror.UI.UpgradePanel.Open) return;
            if (GetComponent<CombatantHealth>()?.IsDead == true) return;
            if (AttackPressedThisFrame() || Pressed(Key.J, 0)) Attack(false);
            if (Pressed(Key.K, 1)) Attack(true);
            if (DodgePressedThisFrame()) BeginDodge();
            if (Time.time < dodgeUntil && character != null)
                character.Move(dodgeDirection * (dodgeDistance / dodgeDuration) * Time.deltaTime);
        }
        private void Attack(bool heavy)
        {
            if (Time.time < nextAttack || stats == null) return;
            float staminaCost = heavy ? heavyStaminaCost : lightStaminaCost;
            if (!stats.SpendStamina(staminaCost)) return;
            float range = heavy ? attackRange * 1.2f : attackRange;
            int damage = heavy ? Mathf.RoundToInt(stats.Attack * 1.8f) : stats.Attack;
            if (Random.value < stats.CriticalChance) damage *= 2;
            float attackDuration = Mathf.Max(attackCooldown, attackStartup + activeWindow + recovery) / stats.AttackSpeed;
            nextAttack = Time.time + attackDuration;
            GameSounds.Play(Cue.Attack);
            StartCoroutine(ResolveAttack(range, damage, stats.AttackSpeed));
        }
        private IEnumerator ResolveAttack(float range, int damage, float attackSpeed)
        {
            yield return new WaitForSeconds(attackStartup / attackSpeed);
            if (GetComponent<CombatantHealth>()?.IsDead == true) yield break;
            Collider[] hits = Physics.OverlapSphere(transform.position + transform.forward * (range * 0.55f) + Vector3.up * 0.7f,
                range * 0.55f + attackRadius, ~0, QueryTriggerInteraction.Ignore);
            CombatantHealth best = null; float bestDistance = float.MaxValue;
            foreach (var hit in hits)
            {
                var health = hit.GetComponentInParent<CombatantHealth>();
                if (health == null || !health.GetComponent<EnemyCombatAI>() || health.gameObject == gameObject || health.IsDead || health.CompareTag("Player")) continue;
                Vector3 to = health.transform.position - transform.position;
                if (to.sqrMagnitude > range * range || Vector3.Dot(transform.forward, to.normalized) < -0.1f) continue;
                if (to.sqrMagnitude < bestDistance) { best = health; bestDistance = to.sqrMagnitude; }
            }
            CurrentTarget = best;
            if (best != null)
            {
                best.TakeDamage(damage);
            }
            yield return new WaitForSeconds(activeWindow / attackSpeed);
        }
        private void BeginDodge()
        {
            if (stats == null || !stats.SpendStamina(dodgeStaminaCost)) return;
            Vector3 direction = Vector3.zero;
            if (character != null && character.velocity.sqrMagnitude > 0.1f) direction = Vector3.ProjectOnPlane(character.velocity, Vector3.up).normalized;
            if (direction.sqrMagnitude < 0.01f) direction = transform.forward;
            dodgeDirection = direction; dodgeUntil = Time.time + dodgeDuration;
        }
        private static bool Pressed(Key key, int legacy)
        {
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null) return key switch { Key.J => keyboard.jKey.wasPressedThisFrame, Key.K => keyboard.kKey.wasPressedThisFrame, _ => keyboard.spaceKey.wasPressedThisFrame };
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(legacy == 0 ? KeyCode.J : legacy == 1 ? KeyCode.K : KeyCode.Space);
#else
            return false;
#endif
        }

        private static bool DodgePressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null)
                return keyboard.leftCtrlKey.wasPressedThisFrame || keyboard.rightCtrlKey.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.RightControl);
#else
            return false;
#endif
        }

        private static bool AttackPressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            if (mouse != null) return mouse.leftButton.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButtonDown(0);
#else
            return false;
#endif
        }
    }
}
