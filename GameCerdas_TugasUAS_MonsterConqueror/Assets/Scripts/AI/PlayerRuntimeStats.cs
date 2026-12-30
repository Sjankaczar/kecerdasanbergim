using System;
using UnityEngine;

namespace MonsterConqueror.AI
{
    public enum PlayerAttribute { Strength, Agility, Vitality, Intelligence, Defense, Luck }

    /// <summary>Runtime player attributes. Defaults intentionally match the current prototype scale.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerRuntimeStats : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maxHp = 100;
        [SerializeField, Min(1)] private int attack = 12;
        [SerializeField, Min(0)] private int defense = 2;
        [SerializeField, Min(0.1f)] private float movementSpeed = 5f;
        [SerializeField, Min(0.1f)] private float attackSpeed = 1f;
        [SerializeField, Min(1)] private float maxStamina = 100f;
        [SerializeField, Min(0)] private float staminaRegen = 18f;
        [SerializeField, Min(0)] private int luck;
        [SerializeField, Min(1)] private int strengthUpgradeLevel = 1;
        [SerializeField, Min(1)] private int agilityUpgradeLevel = 1;
        [SerializeField, Min(1)] private int vitalityUpgradeLevel = 1;
        [SerializeField, Min(1)] private int intelligenceUpgradeLevel = 1;
        [SerializeField, Min(1)] private int defenseUpgradeLevel = 1;
        [SerializeField, Min(1)] private int luckUpgradeLevel = 1;
        [SerializeField, Min(0f)] private float staminaRegenDelay = 0.75f;
        [Header("Per-level Growth")]
        [SerializeField, Min(0)] private int hpPerLevel = 10;
        [SerializeField, Min(0)] private int attackPerLevel = 2;
        [SerializeField, Min(0)] private int defensePerLevel = 1;
        [SerializeField, Min(0f)] private float staminaPerLevel = 5f;
        public int MaxHp => maxHp;
        public int Attack => attack;
        public int Defense => defense;
        public float MovementSpeed => movementSpeed;
        public float AttackSpeed => attackSpeed;
        public float MaxStamina => maxStamina;
        public float StaminaRegeneration => staminaRegen;
        public int Luck => luck;
        public float CriticalChance => Mathf.Min(0.5f, luck * 0.02f);
        public float Stamina { get; private set; }
        public float LowStaminaUntil { get; private set; }
        private PlayerExperience experience;
        private int lastLevel = 1;
        private float staminaRegenResumesAt;
        private void Awake() { ClampAttributes(); Stamina = maxStamina; SyncHealth(); }
        private void Start()
        {
            experience = GetComponent<PlayerExperience>();
            if (experience != null) { lastLevel = experience.Level; experience.ExperienceChanged += OnExperienceChanged; }
        }
        private void OnDestroy() { if (experience != null) experience.ExperienceChanged -= OnExperienceChanged; }
        private void Update()
        {
            if (Time.time < staminaRegenResumesAt) return;
            Stamina = Mathf.Min(maxStamina, Stamina + staminaRegen * Time.deltaTime);
        }
        public bool SpendStamina(float amount)
        {
            if (amount <= 0f) return true;
            if (Stamina < amount)
            {
                LowStaminaUntil = Time.time + .85f;
                return false;
            }
            if (amount >= 1f) LowStaminaUntil = 0f;
            Stamina -= amount;
            staminaRegenResumesAt = Time.time + staminaRegenDelay;
            return true;
        }
        public void RestoreStamina() { Stamina = maxStamina; staminaRegenResumesAt = Time.time; LowStaminaUntil = 0f; }
        public int GetUpgradeLevel(PlayerAttribute attribute)
        {
            switch (attribute)
            {
                case PlayerAttribute.Strength: return strengthUpgradeLevel;
                case PlayerAttribute.Agility: return agilityUpgradeLevel;
                case PlayerAttribute.Vitality: return vitalityUpgradeLevel;
                case PlayerAttribute.Intelligence: return intelligenceUpgradeLevel;
                case PlayerAttribute.Defense: return defenseUpgradeLevel;
                default: return luckUpgradeLevel;
            }
        }
        public bool CanUpgrade(PlayerAttribute attribute) => GetUpgradeLevel(attribute) < 99 &&
            !(attribute == PlayerAttribute.Luck && luck >= 25) &&
            !(attribute == PlayerAttribute.Agility && movementSpeed >= 30f);
        public float GetAttributeValue(PlayerAttribute attribute)
        {
            switch (attribute)
            {
                case PlayerAttribute.Strength: return attack;
                case PlayerAttribute.Agility: return movementSpeed;
                case PlayerAttribute.Vitality: return maxHp;
                case PlayerAttribute.Intelligence: return staminaRegen;
                case PlayerAttribute.Defense: return defense;
                default: return CriticalChance * 100f;
            }
        }
        public string GetAttributeUnit(PlayerAttribute attribute)
        {
            switch (attribute)
            {
                case PlayerAttribute.Strength: return "ATK";
                case PlayerAttribute.Agility: return "SPD";
                case PlayerAttribute.Vitality: return "HP";
                case PlayerAttribute.Intelligence: return "STA REGEN";
                case PlayerAttribute.Defense: return "DEF";
                default: return "% CRIT";
            }
        }
        public float GetUpgradeIncrease(PlayerAttribute attribute)
        {
            switch (attribute)
            {
                case PlayerAttribute.Strength: return 2f;
                case PlayerAttribute.Agility: return 0.25f;
                case PlayerAttribute.Vitality: return 10f;
                case PlayerAttribute.Intelligence: return 2f;
                case PlayerAttribute.Defense: return 1f;
                default: return 2f;
            }
        }
        public bool ApplyUpgrade(PlayerAttribute attribute)
        {
            if (!CanUpgrade(attribute)) return false;
            switch (attribute)
            {
                case PlayerAttribute.Strength: attack = Mathf.Min(100000, attack + 2); strengthUpgradeLevel++; break;
                case PlayerAttribute.Agility: movementSpeed = Mathf.Min(30f, movementSpeed + 0.25f); agilityUpgradeLevel++; break;
                case PlayerAttribute.Vitality: maxHp = Mathf.Min(1000000, maxHp + 10); vitalityUpgradeLevel++; break;
                case PlayerAttribute.Intelligence: staminaRegen = Mathf.Min(10000f, staminaRegen + 2f); intelligenceUpgradeLevel++; break;
                case PlayerAttribute.Defense: defense = Mathf.Min(100000, defense + 1); defenseUpgradeLevel++; break;
                case PlayerAttribute.Luck: luck = Mathf.Min(25, luck + 1); luckUpgradeLevel++; break;
            }
            SyncHealth();
            return true;
        }
        public void SetAttributes(int hp, int atk, int def, float speed, float atkSpeed, float stamina)
        {
            maxHp = Mathf.Clamp(hp, 1, 1000000); attack = Mathf.Clamp(atk, 1, 100000); defense = Mathf.Clamp(def, 0, 100000);
            movementSpeed = Mathf.Clamp(speed, 0.1f, 30f); attackSpeed = Mathf.Clamp(atkSpeed, 0.1f, 10f); maxStamina = Mathf.Clamp(stamina, 1f, 100000f);
            Stamina = Mathf.Min(Stamina, maxStamina); SyncHealth();
        }
        private void SyncHealth() { var health = GetComponent<CombatantHealth>(); if (health != null) health.Configure(maxHp, defense); }
        private void OnExperienceChanged(PlayerExperience source)
        {
            int gainedLevels = Mathf.Max(0, source.Level - lastLevel);
            if (gainedLevels > 0)
            {
                long levels = gainedLevels;
                SetAttributes(
                    (int)Math.Min(1000000L, maxHp + (long)hpPerLevel * levels),
                    (int)Math.Min(100000L, attack + (long)attackPerLevel * levels),
                    (int)Math.Min(100000L, defense + (long)defensePerLevel * levels),
                    movementSpeed, attackSpeed,
                    Mathf.Min(100000f, maxStamina + staminaPerLevel * gainedLevels));
                Stamina = Mathf.Min(maxStamina, Stamina + staminaPerLevel * gainedLevels);
                lastLevel = source.Level;
            }
        }
        private void OnValidate() { ClampAttributes(); }
        private void ClampAttributes()
        {
            maxHp = Mathf.Clamp(maxHp, 1, 1000000); attack = Mathf.Clamp(attack, 1, 100000); defense = Mathf.Clamp(defense, 0, 100000);
            movementSpeed = Mathf.Clamp(movementSpeed, 0.1f, 30f); attackSpeed = Mathf.Clamp(attackSpeed, 0.1f, 10f);
            maxStamina = Mathf.Clamp(maxStamina, 1f, 100000f); staminaRegen = Mathf.Clamp(staminaRegen, 0f, 10000f);
            luck = Mathf.Clamp(luck, 0, 25);
            staminaRegenDelay = Mathf.Clamp(staminaRegenDelay, 0f, 60f);
            hpPerLevel = Mathf.Clamp(hpPerLevel, 0, 100000); attackPerLevel = Mathf.Clamp(attackPerLevel, 0, 10000);
            defensePerLevel = Mathf.Clamp(defensePerLevel, 0, 10000); staminaPerLevel = Mathf.Clamp(staminaPerLevel, 0f, 10000f);
        }
    }
}
