using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MonsterConqueror.AI
{
    public interface IPlayerInteractable
    {
        string InteractionPrompt { get; }
        void Interact(GameObject player);
    }

    /// <summary>Nearby interaction input kept independent from combat and locomotion.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerInteractionController : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float interactionRange = 2.5f;
        [SerializeField, Range(.01f,1f)] private float meatHealFraction = .3f;
        public int Meat { get; private set; }
        public string MeatNotice { get; private set; }
        public float NoticeUntil { get; private set; }
        public IPlayerInteractable CurrentTarget { get; private set; }

        private void Notify(string message)
        {
            MeatNotice = message;
            NoticeUntil = Time.time + 1.45f;
        }

        public bool CollectMeat()
        {
            if (!TryGetComponent<CombatantHealth>(out var health) || health.IsDead) return false;
            Meat++;
            Notify("+1 MEAT");
            GameSounds.Play(Cue.Pickup);
            return true;
        }

        public void EatMeat()
        {
            if (!TryGetComponent<CombatantHealth>(out var health) || health.IsDead) return;
            if (Meat == 0) { Notify("MEAT HABIS"); return; }
            int restored = health.Heal(Mathf.Max(1, Mathf.RoundToInt(health.MaxHealth * meatHealFraction)));
            if (restored == 0) { Notify("HP PENUH"); return; }
            Meat--;
            Notify($"+{restored} HP");
            GameSounds.Play(Cue.Heal);
        }

        private void Update()
        {
            if (Time.timeScale <= 0f || CampaignPanel.Open || MonsterConqueror.UI.UpgradePanel.Open ||
                GetComponent<CombatantHealth>()?.IsDead == true) { CurrentTarget = null; return; }
            CurrentTarget = FindTarget();
            if (CurrentTarget != null && PressedInteract())
            {
                CurrentTarget.Interact(gameObject);
                CurrentTarget = null;
            }
            if (PressedEat()) EatMeat();
        }
        private IPlayerInteractable FindTarget()
        {
            Collider[] hits = Physics.OverlapSphere(transform.position, interactionRange, ~0, QueryTriggerInteraction.Collide);
            IPlayerInteractable best = null;
            float nearest = float.MaxValue;
            foreach (Collider hit in hits)
            {
                var behaviours = hit.GetComponentsInParent<MonoBehaviour>();
                foreach (MonoBehaviour behaviour in behaviours)
                {
                    if (!(behaviour is IPlayerInteractable interactable) || string.IsNullOrEmpty(interactable.InteractionPrompt)) continue;
                    if (interactable is BossEncounter) return interactable;
                    float distance = (hit.ClosestPoint(transform.position) - transform.position).sqrMagnitude;
                    if (distance < nearest) { nearest = distance; best = interactable; }
                }
            }
            return best;
        }
        private static bool PressedEat()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null) return Keyboard.current.hKey.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.H);
#else
            return false;
#endif
        }
        private static bool PressedInteract()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null) return Keyboard.current.eKey.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.E);
#else
            return false;
#endif
        }
    }
}
