using UnityEngine;

namespace MonsterConqueror.PCG
{
    [CreateAssetMenu(fileName = "GoblinBiomeConfig", menuName = "PCG/Goblin Biome Config")]
    public sealed class GoblinBiomeConfig : ScriptableObject
    {
        [Header("Territory")]
        public bool enabled = true;
        [Range(0, 2)] public int territoryAreaId = 1;

        [Header("Settlement Prefabs")]
        public GameObject[] villageTents;
        public GameObject chieftainHouse;
        public GameObject[] outpostTents;

        [Header("Placement")]
        [Range(0f, 0.35f)] public float scaleVariation = 0.1f;
    }
}
