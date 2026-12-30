using System;
using UnityEngine;

namespace MonsterConqueror.AI
{
    /// <summary>Shared health and damage contract for player and enemy combatants.</summary>
    [DisallowMultipleComponent]
    public sealed class CombatantHealth : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maxHealth = 100;
        [SerializeField, Min(0)] private int defense;
        public int MaxHealth => maxHealth;
        public int CurrentHealth { get; private set; }
        public int Defense => defense;
        public bool IsDead { get; private set; }
        public float LastHitTime { get; private set; } = float.NegativeInfinity;
        public static event Action<CombatantHealth, int, bool> Hit;
        private bool initialized;
        public event Action<CombatantHealth> HealthChanged;
        public event Action<CombatantHealth> Died;

        private void Awake()
        {
            maxHealth = Mathf.Clamp(maxHealth, 1, 1000000); defense = Mathf.Clamp(defense, 0, 100000);
            if (!initialized) CurrentHealth = maxHealth;
            initialized = true;
        }
        public void Configure(int hp, int armor)
        {
            float ratio = !initialized || maxHealth <= 0 ? 1f : (float)CurrentHealth / maxHealth;
            maxHealth = Mathf.Clamp(hp, 1, 1000000); defense = Mathf.Clamp(armor, 0, 100000);
            CurrentHealth = initialized
                ? Mathf.Clamp(Mathf.RoundToInt(ratio * maxHealth), IsDead ? 0 : 1, maxHealth)
                : maxHealth;
            initialized = true;
            HealthChanged?.Invoke(this);
        }
        public int TakeDamage(int attack, bool critical = false)
        {
            if (IsDead || attack <= 0) return 0;
            int dealt = Mathf.Max(1, attack - defense);
            if (TryGetComponent<Companion>(out var companion)) dealt = companion.Mitigate(dealt);
            if (dealt == 0) return 0;
            GameSounds.Play(Cue.Damage);
            int lost = Mathf.Min(CurrentHealth, dealt);
            LastHitTime = Time.time;
            CurrentHealth = Mathf.Max(0, CurrentHealth - dealt);
            Hit?.Invoke(this, lost, critical);
            HealthChanged?.Invoke(this);
            if (CurrentHealth == 0) { IsDead = true; Died?.Invoke(this); }
            return dealt;
        }
        public int Heal(int amount)
        {
            if (IsDead || amount <= 0) return 0;
            int before = CurrentHealth; CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
            if (CurrentHealth != before) HealthChanged?.Invoke(this);
            return CurrentHealth - before;
        }
        public void RestoreAfterRespawn()
        {
            LastHitTime = float.NegativeInfinity;
            IsDead = false; CurrentHealth = maxHealth; HealthChanged?.Invoke(this);
        }

        /// <summary>
        /// Menandai combatant sudah mati tanpa memicu event Died (tanpa reward/EXP).
        /// Dipakai saat memulihkan boss yang sudah pernah dikalahkan di dunia baru.
        /// </summary>
        public void MarkDefeated()
        {
            if (IsDead) return;
            LastHitTime = Time.time;
            CurrentHealth = 0;
            IsDead = true;
            HealthChanged?.Invoke(this);
        }
    }
}
