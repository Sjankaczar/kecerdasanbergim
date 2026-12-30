using UnityEngine;

namespace MonsterConqueror.AI
{
    /// <summary>Session progress shared by gameplay and the developer panel.</summary>
    [DisallowMultipleComponent]
    public sealed class DeveloperProgressState : MonoBehaviour
    {
        private const int AreaCount = 3;
        // Progresi kampanye: mulai di area Goblin, lalu Love Bomb, lalu Fungi.
        public const int StartArea = 1;
        public const int SecondArea = 0;
        public const int FinalArea = 2;
        private const int DdaSampleWindow = 5;
        private readonly int[] difficultyTier = new int[AreaCount];
        private readonly float[][] ddaSamples = { new float[DdaSampleWindow], new float[DdaSampleWindow], new float[DdaSampleWindow] };
        private readonly bool[][] ddaDeaths = { new bool[DdaSampleWindow], new bool[DdaSampleWindow], new bool[DdaSampleWindow] };
        private readonly int[] ddaSampleCount = new int[AreaCount];
        private readonly int[] ddaSampleIndex = new int[AreaCount];
        private readonly float[] lastVictorySampleTime = { float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity };
        private readonly bool[] bossRecruited = new bool[AreaCount];
        private readonly bool[] rosterContainsBoss = new bool[AreaCount];
        private readonly bool[] bossDefeated = new bool[AreaCount];
        private readonly bool[] zoneUnlocked = { false, true, false };
        public void ResetWorld()
        {
            Completed = false;
            // Status boss yang sudah dikalahkan/direkrut sengaja tidak di-reset di sini.
            // Dengan begitu boss yang sudah mati tidak muncul lagi sebagai boss saat
            // dunia di-generate ulang (mis. menekan R), tetapi tetap bisa direkrut.
            for (int i=0; i<AreaCount; i++)
            {
                zoneUnlocked[i] = IsUnlockedByProgress(i);
                difficultyTier[i] = 0;
                ddaSampleCount[i] = 0;
                ddaSampleIndex[i] = 0;
                lastVictorySampleTime[i] = float.NegativeInfinity;
            }
        }

        /// <summary>
        /// Area awal (Goblin) selalu terbuka. Area Love Bomb terbuka setelah Goblin Boss
        /// dikalahkan, dan area Fungi terbuka setelah Love Bomb Queen dikalahkan.
        /// </summary>
        private bool IsUnlockedByProgress(int area) =>
            area == StartArea ||
            (area == SecondArea && bossDefeated[StartArea]) ||
            (area == FinalArea && bossDefeated[SecondArea]);
        public bool Completed { get; private set; }
        public void Complete()
        {
            Completed = true;
            PlayerPrefs.SetInt("MonsterConqueror.Hidden.Fungi", 1);
            PlayerPrefs.Save();
        }
        public int BoneMaterials { get; private set; }
        public int MeatMaterials { get; private set; }
        public int HideMaterials { get; private set; }
        // Alias untuk UI/gameplay lama; biaya upgrade sekarang memakai campuran bone, meat, dan hide.
        public int MonsterMaterials => BoneMaterials;
        public int GetDifficultyTier(int area) => difficultyTier[Mathf.Clamp(area, 0, AreaCount - 1)];
        public float GetDifficultyMultiplier(int area) => 1f + GetDifficultyTier(area) * 0.1f;
        public bool IsBossRecruited(int area) => bossRecruited[Mathf.Clamp(area, 0, AreaCount - 1)];
        public bool IsBossDefeated(int area) => bossDefeated[Mathf.Clamp(area, 0, AreaCount - 1)];
        public bool IsBossInRoster(int area) => rosterContainsBoss[Mathf.Clamp(area, 0, AreaCount - 1)];
        public bool IsZoneUnlocked(int area) => zoneUnlocked[Mathf.Clamp(area, 0, AreaCount - 1)];
        public void AddBoneMaterials(int amount) => BoneMaterials = Mathf.Max(0, BoneMaterials + amount);
        public void AddMeatMaterials(int amount) => MeatMaterials = Mathf.Max(0, MeatMaterials + amount);
        public void AddHideMaterials(int amount) => HideMaterials = Mathf.Max(0, HideMaterials + amount);
        public void AddMaterials(int amount) => AddBoneMaterials(amount);
        public void RecordCombatResult(int area, bool playerDied, float remainingHealthRatio = 0f)
        {
            int i = Mathf.Clamp(area, 0, AreaCount - 1);
            // Multiple enemies in one pack should count as one encounter result.
            if (!playerDied && Time.time - lastVictorySampleTime[i] < 12f) return;
            if (!playerDied) lastVictorySampleTime[i] = Time.time;
            int slot = ddaSampleIndex[i];
            ddaDeaths[i][slot] = playerDied;
            ddaSamples[i][slot] = playerDied ? 0f : Mathf.Clamp01(remainingHealthRatio);
            ddaSampleIndex[i] = (slot + 1) % DdaSampleWindow;
            ddaSampleCount[i] = Mathf.Min(DdaSampleWindow, ddaSampleCount[i] + 1);
            if (ddaSampleCount[i] < DdaSampleWindow) return;

            int deaths = 0, strongWins = 0;
            for (int sample = 0; sample < DdaSampleWindow; sample++)
            {
                if (ddaDeaths[i][sample]) deaths++;
                else if (ddaSamples[i][sample] >= 0.7f) strongWins++;
            }
            if (deaths >= 2) difficultyTier[i] = Mathf.Max(-1, difficultyTier[i] - 1);
            else if (strongWins >= 4) difficultyTier[i] = Mathf.Min(1, difficultyTier[i] + 1);
            else return;

            // Start a fresh evaluation window after an adjustment to prevent oscillation.
            ddaSampleCount[i] = 0;
            ddaSampleIndex[i] = 0;
        }
        public void SetDifficultyTier(int area, int tier)
        {
            int i = Mathf.Clamp(area, 0, AreaCount - 1);
            difficultyTier[i] = Mathf.Clamp(tier, -1, 1);
            ddaSampleCount[i] = 0;
            ddaSampleIndex[i] = 0;
        }
        public void SetBossRecruited(int area, bool recruited) { int i = Mathf.Clamp(area, 0, AreaCount - 1); bossRecruited[i] = recruited; }
        public void SetBossDefeated(int area, bool defeated) { int i = Mathf.Clamp(area, 0, AreaCount - 1); bossDefeated[i] = defeated; }
        public void SetBossInRoster(int area, bool inRoster) { int i = Mathf.Clamp(area, 0, AreaCount - 1); rosterContainsBoss[i] = inRoster; }
        public void SetZoneUnlocked(int area, bool unlocked) { int i = Mathf.Clamp(area, 0, AreaCount - 1); zoneUnlocked[i] = unlocked; }
    }
}
