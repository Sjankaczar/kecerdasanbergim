using UnityEngine;

namespace MonsterConqueror.AI
{
    /// <summary>Session-only debug progress shared with later boss, threat, and zone systems.</summary>
    [DisallowMultipleComponent]
    public sealed class DeveloperProgressState : MonoBehaviour
    {
        private const int AreaCount = 3;
        private readonly int[] threat = new int[AreaCount];
        private readonly bool[] bossRecruited = new bool[AreaCount];
        private readonly bool[] rosterContainsBoss = new bool[AreaCount];
        private readonly bool[] zoneUnlocked = { true, false, false };
        public int MonsterMaterials { get; private set; }
        public int GetThreat(int area) => threat[Mathf.Clamp(area, 0, AreaCount - 1)];
        public bool IsBossRecruited(int area) => bossRecruited[Mathf.Clamp(area, 0, AreaCount - 1)];
        public bool IsBossInRoster(int area) => rosterContainsBoss[Mathf.Clamp(area, 0, AreaCount - 1)];
        public bool IsZoneUnlocked(int area) => zoneUnlocked[Mathf.Clamp(area, 0, AreaCount - 1)];
        public void AddMaterials(int amount) => MonsterMaterials = Mathf.Max(0, MonsterMaterials + amount);
        public void AdjustThreat(int area, int amount) { int i = Mathf.Clamp(area, 0, AreaCount - 1); threat[i] = Mathf.Max(0, threat[i] + amount); }
        public void SetBossRecruited(int area, bool recruited) { int i = Mathf.Clamp(area, 0, AreaCount - 1); bossRecruited[i] = recruited; }
        public void SetBossInRoster(int area, bool inRoster) { int i = Mathf.Clamp(area, 0, AreaCount - 1); rosterContainsBoss[i] = inRoster; }
        public void SetZoneUnlocked(int area, bool unlocked) { int i = Mathf.Clamp(area, 0, AreaCount - 1); zoneUnlocked[i] = unlocked; }
    }
}
