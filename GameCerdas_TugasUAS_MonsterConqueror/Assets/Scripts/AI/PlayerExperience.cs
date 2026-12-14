using System;
using UnityEngine;

namespace MonsterConqueror.AI
{
    /// <summary>Player XP state. Combat or quest systems can award XP through AddExperience.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerExperience : MonoBehaviour
    {
        [SerializeField, Min(1)] private int startingXpToNextLevel = 100;
        [SerializeField, Min(1)] private int xpGrowthPerLevel = 50;

        public int Level { get; private set; } = 1;
        public int CurrentExperience { get; private set; }
        public int ExperienceToNextLevel { get; private set; } = 100;
        public float Progress => ExperienceToNextLevel <= 0 ? 0f :
            Mathf.Clamp01((float)CurrentExperience / ExperienceToNextLevel);

        public event Action<PlayerExperience> ExperienceChanged;

        private void Awake()
        {
            Level = Mathf.Max(1, Level);
            ExperienceToNextLevel = Mathf.Max(1, startingXpToNextLevel);
            CurrentExperience = Mathf.Clamp(CurrentExperience, 0, ExperienceToNextLevel - 1);
        }

        public void AddExperience(int amount)
        {
            if (amount <= 0) return;

            long total = (long)CurrentExperience + amount;
            while (total >= ExperienceToNextLevel)
            {
                total -= ExperienceToNextLevel;
                Level++;
                GameSounds.Play(Cue.Level);
                ExperienceToNextLevel = startingXpToNextLevel + (Level - 1) * xpGrowthPerLevel;
            }

            CurrentExperience = (int)total;
            ExperienceChanged?.Invoke(this);
        }

        public void SetProgress(int level, int experience)
        {
            Level = Mathf.Max(1, level);
            ExperienceToNextLevel = Mathf.Max(1, startingXpToNextLevel + (Level - 1) * xpGrowthPerLevel);
            CurrentExperience = Mathf.Clamp(experience, 0, ExperienceToNextLevel - 1);
            ExperienceChanged?.Invoke(this);
        }
    }
}
