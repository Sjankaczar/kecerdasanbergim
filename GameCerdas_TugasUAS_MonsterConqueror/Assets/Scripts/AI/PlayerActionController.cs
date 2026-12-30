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
        [SerializeField, Min(0.1f)] private float attackRange = 2.6f;
        private const float InputBuffer = .2f;
        private float bufferedUntil = float.NegativeInfinity;
        private bool bufferedHeavy;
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
        private CombatantHealth aimTarget;
        private float aimUntil;
        private float dodgeUntil;
        private Vector3 dodgeDirection;
        public CombatantHealth CurrentTarget { get; private set; }

        private void Awake() { stats = GetComponent<PlayerRuntimeStats>(); character = GetComponent<CharacterController>(); }
        private void Update()
        {
            if (Time.timeScale <= 0f || CampaignPanel.Open || MonsterConqueror.UI.UpgradePanel.Open ||
                GetComponent<CombatantHealth>()?.IsDead == true)
            {
                bufferedUntil = float.NegativeInfinity;
                return;
            }
            bool heavy = Pressed(Key.F, 1);
            if (heavy || AttackPressedThisFrame() || Pressed(Key.J, 0))
            {
                bufferedHeavy = heavy;
                bufferedUntil = Time.time + InputBuffer;
            }
            if (Time.time >= nextAttack && (Time.time <= bufferedUntil || LightAttackHeld()))
            {
                Attack(Time.time <= bufferedUntil && bufferedHeavy);
                bufferedUntil = float.NegativeInfinity;
            }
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
            bool critical = Random.value < stats.CriticalChance;
            if (critical) damage *= 2;
            float attackDuration = Mathf.Max(attackCooldown, attackStartup + activeWindow + recovery) / stats.AttackSpeed;
            nextAttack = Time.time + attackDuration;
            aimUntil = Time.time + (attackStartup + activeWindow + recovery * .4f) / stats.AttackSpeed;
            bool moving = character && Vector3.ProjectOnPlane(character.velocity, Vector3.up).sqrMagnitude > .01f;
            aimTarget = FindTarget(range, moving);
            FaceAttackTarget();
            GetComponent<PlayerModelVisual>()?.Swing(heavy, attackStartup / stats.AttackSpeed, attackDuration);
            GameSounds.Play(Cue.Attack);
            StartCoroutine(ResolveAttack(range, damage, stats.AttackSpeed, critical));
        }
        private IEnumerator ResolveAttack(float range, int damage, float attackSpeed, bool critical)
        {
            yield return new WaitForSeconds(attackStartup / attackSpeed);
            float end = Time.time + activeWindow / attackSpeed;
            do
            {
                if (GetComponent<CombatantHealth>()?.IsDead == true) yield break;
                if (Time.timeScale > 0f)
                {
                    FaceAttackTarget();
                    CurrentTarget = FindTarget(range);
                    if (CurrentTarget)
                    {
                        CurrentTarget.TakeDamage(damage, critical);
                        yield break;
                    }
                }
                yield return null;
            } while (Time.time <= end);
        }

        // Movement stays camera-relative while the swing follows its target.
        public bool FaceAttackTarget()
        {
            if (Time.time >= aimUntil || !aimTarget || aimTarget.IsDead) return false;
            Vector3 direction = Vector3.ProjectOnPlane(aimTarget.transform.position - transform.position, Vector3.up);
            if (direction.sqrMagnitude > .001f) transform.forward = direction.normalized;
            return true;
        }

        private CombatantHealth FindTarget(float range, bool moving = false)
        {
            Vector3 origin = transform.position;
            Collider[] hits = Physics.OverlapSphere(origin, range, ~0, QueryTriggerInteraction.Ignore);
            CombatantHealth best = null; float bestDistance = float.MaxValue;
            foreach (var hit in hits)
            {
                var health = hit.GetComponentInParent<CombatantHealth>();
                if (health == null || !health.GetComponent<EnemyCombatAI>() || health.gameObject == gameObject || health.IsDead || health.CompareTag("Player")) continue;
                Vector3 to = Vector3.ProjectOnPlane(health.transform.position - origin, Vector3.up);
                bool behind = Vector3.Dot(transform.forward, to.normalized) < -.1f;
                if (behind && !moving) continue;
                float distance = (hit.ClosestPoint(origin) - origin).sqrMagnitude;
                if (distance > range * range) continue;
                float score = distance + (behind ? range * range : 0f);
                if (score < bestDistance) { best = health; bestDistance = score; }
            }
            return best;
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
            if (keyboard != null) return key switch { Key.J => keyboard.jKey.wasPressedThisFrame, Key.F => keyboard.fKey.wasPressedThisFrame, _ => keyboard.spaceKey.wasPressedThisFrame };
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(legacy == 0 ? KeyCode.J : legacy == 1 ? KeyCode.F : KeyCode.Space);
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

        private static bool LightAttackHeld()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current?.leftButton.isPressed == true || Keyboard.current?.jKey.isPressed == true)
                return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButton(0) || Input.GetKey(KeyCode.J);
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
