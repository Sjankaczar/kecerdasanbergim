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
        private readonly int[] threat = new int[AreaCount];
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
                threat[i] = 0;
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
        public int GetThreat(int area) => threat[Mathf.Clamp(area, 0, AreaCount - 1)];
        public bool IsBossRecruited(int area) => bossRecruited[Mathf.Clamp(area, 0, AreaCount - 1)];
        public bool IsBossDefeated(int area) => bossDefeated[Mathf.Clamp(area, 0, AreaCount - 1)];
        public bool IsBossInRoster(int area) => rosterContainsBoss[Mathf.Clamp(area, 0, AreaCount - 1)];
        public bool IsZoneUnlocked(int area) => zoneUnlocked[Mathf.Clamp(area, 0, AreaCount - 1)];
        public void AddBoneMaterials(int amount) => BoneMaterials = Mathf.Max(0, BoneMaterials + amount);
        public void AddMeatMaterials(int amount) => MeatMaterials = Mathf.Max(0, MeatMaterials + amount);
        public void AddHideMaterials(int amount) => HideMaterials = Mathf.Max(0, HideMaterials + amount);
        public void AddMaterials(int amount) => AddBoneMaterials(amount);
        public void AdjustThreat(int area, int amount) { int i = Mathf.Clamp(area, 0, AreaCount - 1); threat[i] = Mathf.Clamp(threat[i] + amount, 0, 45); }
        public void SetBossRecruited(int area, bool recruited) { int i = Mathf.Clamp(area, 0, AreaCount - 1); bossRecruited[i] = recruited; }
        public void SetBossDefeated(int area, bool defeated) { int i = Mathf.Clamp(area, 0, AreaCount - 1); bossDefeated[i] = defeated; }
        public void SetBossInRoster(int area, bool inRoster) { int i = Mathf.Clamp(area, 0, AreaCount - 1); rosterContainsBoss[i] = inRoster; }
        public void SetZoneUnlocked(int area, bool unlocked) { int i = Mathf.Clamp(area, 0, AreaCount - 1); zoneUnlocked[i] = unlocked; }
    }
}
