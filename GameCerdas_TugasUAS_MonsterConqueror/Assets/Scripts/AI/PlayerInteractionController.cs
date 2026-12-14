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
        public IPlayerInteractable CurrentTarget { get; private set; }
        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            if (GetComponent<CombatantHealth>()?.IsDead == true) { CurrentTarget = null; return; }
            CurrentTarget = FindTarget();
            if (CurrentTarget != null && PressedInteract()) CurrentTarget.Interact(gameObject);
        }
        private IPlayerInteractable FindTarget()
        {
            Collider[] hits = Physics.OverlapSphere(transform.position, interactionRange);
            IPlayerInteractable best = null;
            float nearest = float.MaxValue;
            foreach (Collider hit in hits)
            {
                var behaviours = hit.GetComponentsInParent<MonoBehaviour>();
                foreach (MonoBehaviour behaviour in behaviours)
                {
                    if (!(behaviour is IPlayerInteractable interactable) || string.IsNullOrEmpty(interactable.InteractionPrompt)) continue;
                    float distance = (hit.ClosestPoint(transform.position) - transform.position).sqrMagnitude;
                    if (distance < nearest) { nearest = distance; best = interactable; }
                }
            }
            return best;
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
