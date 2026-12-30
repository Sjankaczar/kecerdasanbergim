using UnityEngine;

namespace MonsterConqueror.PCG
{
    [CreateAssetMenu(fileName = "FungiBiomeConfig", menuName = "PCG/Fungi Biome Config")]
    public sealed class FungiBiomeConfig : ScriptableObject
    {
        [Header("Territory")]
        public bool enabled = true;
        [Range(0, 2)] public int territoryAreaId = 2;
        public Color terrainColor = new Color32(53, 45, 70, 255);
        public Color forestFloorColor = new Color32(68, 81, 66, 255);

        [Header("Forest Prefabs")]
        public GameObject[] giantMushrooms;
        public GameObject[] mushroomClusters;
        public GameObject[] rocks;
        public GameObject[] plants;
        public GameObject[] groundCover;

        [Header("Settlement Prefabs")]
        public GameObject[] villageHuts;
        public GameObject chieftainHouse;
        public GameObject[] outpostHuts;
        public GameObject[] rootFences;
        public GameObject gate;
        public GameObject watchtower;

        [Header("Props")]
        public GameObject[] lanterns;
        public GameObject[] props;

        [Header("Village Landmarks")]
        public GameObject bossArenaEnvironment;
        public GameObject arenaPaving;
        public GameObject fountain;
        public GameObject[] crystals;
        public GameObject[] benches;
        public GameObject sporeVfx;

        [Header("Fungal Enemies")]
        public GameObject smallEnemy;
        [Min(0)] public int smallEnemyCount = 5;
        public GameObject mediumEnemy;
        [Min(0)] public int mediumEnemyCount = 3;
        public GameObject bossEnemy;
        [Min(0)] public int bossEnemyCount = 1;
        public GameObject guardianEnemy;
        [Min(0)] public int guardianEnemyCount = 2;

        [Header("Placement")]
        [Range(0f, 1f)] public float giantMushroomChance = 0.12f;
        [Range(0f, 1f)] public float clusterChance = 0.24f;
        [Range(0f, 1f)] public float rockChance = 0.055f;
        [Range(0f, 1f)] public float plantChance = 0.18f;
        [Min(0f)] public float largeObjectMinSpacing = 5f;
        [Min(0f)] public float roadClearance = 2.2f;
        [Min(0f)] public float settlementClearance = 9f;
        [Min(0f)] public float scaleVariation = 0.12f;
        [Min(0f)] public float maxSlope = 0.85f;
    }
}
