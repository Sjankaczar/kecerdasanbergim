using UnityEngine;

namespace MonsterConqueror.AI
{
    /// <summary>Session progress shared by gameplay and the developer panel.</summary>
    [DisallowMultipleComponent]
    public sealed class DeveloperProgressState : MonoBehaviour
    {
        private const int AreaCount = 3;
        private readonly int[] threat = new int[AreaCount];
        private readonly bool[] bossRecruited = new bool[AreaCount];
        private readonly bool[] rosterContainsBoss = new bool[AreaCount];
        private readonly bool[] zoneUnlocked = { true, false, false };
        public void ResetWorld()
        {
            Completed = false;
            for (int i=0; i<AreaCount; i++)
            {
                bossRecruited[i] = rosterContainsBoss[i] = false;
                zoneUnlocked[i] = i == 0;
                threat[i] = 0;
            }
        }
        public bool Completed { get; private set; }
        public void Complete()
        {
            Completed = true;
            PlayerPrefs.SetInt("MonsterConqueror.Hidden.Fungi", 1);
            PlayerPrefs.Save();
        }
        public int MonsterMaterials { get; private set; }
        public int GetThreat(int area) => threat[Mathf.Clamp(area, 0, AreaCount - 1)];
        public bool IsBossRecruited(int area) => bossRecruited[Mathf.Clamp(area, 0, AreaCount - 1)];
        public bool IsBossInRoster(int area) => rosterContainsBoss[Mathf.Clamp(area, 0, AreaCount - 1)];
        public bool IsZoneUnlocked(int area) => zoneUnlocked[Mathf.Clamp(area, 0, AreaCount - 1)];
        public void AddMaterials(int amount) => MonsterMaterials = Mathf.Max(0, MonsterMaterials + amount);
        public void AdjustThreat(int area, int amount) { int i = Mathf.Clamp(area, 0, AreaCount - 1); threat[i] = Mathf.Clamp(threat[i] + amount, 0, 45); }
        public void SetBossRecruited(int area, bool recruited) { int i = Mathf.Clamp(area, 0, AreaCount - 1); bossRecruited[i] = recruited; }
        public void SetBossInRoster(int area, bool inRoster) { int i = Mathf.Clamp(area, 0, AreaCount - 1); rosterContainsBoss[i] = inRoster; }
        public void SetZoneUnlocked(int area, bool unlocked) { int i = Mathf.Clamp(area, 0, AreaCount - 1); zoneUnlocked[i] = unlocked; }
    }
}
