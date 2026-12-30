using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MonsterConqueror.AI
{
    /// <summary>Dedicated Q input hook for the companion roster/command UI.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerCommandInput : MonoBehaviour
    {
        public event Action CommandMenuRequested;
        private void Update()
        {
            if (Time.timeScale <= 0f || GetComponent<CombatantHealth>()?.IsDead == true ||
                MonsterConqueror.UI.UpgradePanel.Open) return;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                if (Keyboard.current.qKey.wasPressedThisFrame) CommandMenuRequested?.Invoke();
                return;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Q)) CommandMenuRequested?.Invoke();
#endif
        }
    }
}
