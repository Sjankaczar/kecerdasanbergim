using UnityEngine;

namespace MonsterConqueror.AI
{
    public struct AreaSpawnCandidate
    {
        public int AreaId;
        public Vector3 Position;
        public AreaSpawnCandidate(int areaId, Vector3 position) { AreaId = areaId; Position = position; }
    }

    /// <summary>Safe respawn point created at the generated world's player start.</summary>
    [DisallowMultipleComponent]
    public sealed class SafeSpawnZone : MonoBehaviour
    {
        public Vector3 SpawnPoint => transform.position;
        public int AreaId { get; private set; }
        public bool Contains(Vector3 point, float radius = 5f) =>
            Vector2.Distance(new Vector2(point.x, point.z), new Vector2(transform.position.x, transform.position.z)) <= radius;
        public static bool IsProtected(Vector3 point)
        {
            foreach (var zone in FindObjectsByType<SafeSpawnZone>())
                if (zone.Contains(point)) return true;
            return false;
        }
        public static SafeSpawnZone Create(Vector3 point, Transform parent, int areaId = -1)
        {
            var zone = new GameObject("Player_SafeSpawnZone");
            zone.transform.SetParent(parent, true); zone.transform.position = point;
            var safeZone = zone.AddComponent<SafeSpawnZone>();
            safeZone.AreaId = areaId;
            zone.name = areaId >= 0 ? $"SafeSpawn_Area_{areaId + 1}" : "Player_SafeSpawnZone";
            return safeZone;
        }
    }
}
