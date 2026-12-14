using UnityEngine;
using System.Collections.Generic;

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

        [Header("Forest Prefabs")]
        public GameObject[] treePrefabs;
        [Min(0.1f)] public float treeScale = 1f;
        [Min(0f)] public float treeSpacing = 7f;

        [Header("Goblin Enemies")]
        public GameObject[] enemyPrefabs;

        [Tooltip("Boss goblin unik. Selalu dibuat tepat satu di desa area goblin.")]
        public GameObject bossEnemy;

        [Header("Placement")]
        [Min(0.1f)] public float buildingScaleMultiplier = 5f;
        [Range(0f, 0.35f)] public float scaleVariation = 0.1f;

        public void PlaceTrees(int[,] areas, WorldFeatures features, float[,] heights, WorldConfig world,
            int seed, Transform parent)
        {
            if (!enabled || areas == null || features == null || heights == null || world == null || parent == null)
                return;
            if (treePrefabs == null || treePrefabs.Length == 0 || treePrefabs[0] == null)
            {
                Debug.LogWarning("[GoblinBiomeConfig] Tree prefab is not assigned; Goblin forest was skipped.");
                return;
            }

            Transform root = new GameObject("Goblin_Forest").transform;
            root.SetParent(parent, false);
            System.Random random = new System.Random(seed ^ 0x47B11A);
            List<Vector2> placed = new List<Vector2>();
            float tile = Mathf.Max(0.01f, world.tileSize);
            float minSpacing = treeSpacing / tile;
            float minSpacingSqr = minSpacing * minSpacing;
            // Scatter across the full Goblin territory instead of filling only forest patches.
            List<Vector2Int> territoryCells = new List<Vector2Int>();
            for (int z = 1; z < areas.GetLength(1) - 1; z++)
                for (int x = 1; x < areas.GetLength(0) - 1; x++)
                    if (areas[x, z] == territoryAreaId)
                        territoryCells.Add(new Vector2Int(x, z));
            Shuffle(territoryCells, random);
            // Scale the population with the size of the Goblin region so larger worlds
            // do not keep the old fixed limit of only 20 trees.
            int targetTreeCount = Mathf.Clamp(Mathf.CeilToInt(territoryCells.Count / 50f), 20, 100);
            int placedCount = PlaceTreeCandidates(territoryCells, areas, features, heights, world, root,
                random, placed, minSpacing, minSpacingSqr, targetTreeCount);

            Debug.Log($"[GoblinBiomeConfig] Placed {placedCount} Goblin trees across territory {territoryAreaId + 1}.");
        }

        private int PlaceTreeCandidates(List<Vector2Int> cells, int[,] areas, WorldFeatures features,
            float[,] heights, WorldConfig world, Transform root, System.Random random, List<Vector2> placed,
            float minSpacing, float minSpacingSqr, int targetCount, int initialCount = 0)
        {
            int count = initialCount;
            float tile = Mathf.Max(0.01f, world.tileSize);
            foreach (Vector2Int cell in cells)
            {
                if (count >= targetCount)
                    break;
                if (cell.x < 1 || cell.x >= areas.GetLength(0) - 1 ||
                    cell.y < 1 || cell.y >= areas.GetLength(1) - 1 ||
                    areas[cell.x, cell.y] != territoryAreaId ||
                    features.blockedForestSpawnCells.Contains(cell))
                    continue;

                Vector2 grid = new Vector2(cell.x, cell.y);
                if (features.IsPointOnRoad(grid, world.pathWidth * 0.5f + 1.5f / tile) ||
                    NearSettlement(grid, features, territoryAreaId, minSpacing) ||
                    TooClose(grid, placed, minSpacingSqr))
                    continue;

                float y = HeightmapGenerator.GetInterpolatedHeight(heights, cell.x, cell.y);
                Vector3 position = new Vector3(cell.x * tile, y - 0.05f, cell.y * tile);
                Quaternion rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
                GameObject tree = Instantiate(treePrefabs[random.Next(treePrefabs.Length)], position, rotation, root);
                tree.transform.localScale *= treeScale * Mathf.Lerp(0.92f, 1.08f, (float)random.NextDouble());
                tree.name = $"Goblin_Tree_{count + 1:00}";
                placed.Add(grid);
                count++;

                int clearance = Mathf.Max(1, Mathf.CeilToInt(2f / tile));
                for (int z = -clearance; z <= clearance; z++)
                    for (int x = -clearance; x <= clearance; x++)
                        if (x * x + z * z <= clearance * clearance)
                            features.blockedForestSpawnCells.Add(cell + new Vector2Int(x, z));
            }
            return count;
        }

        private static void Shuffle(List<Vector2Int> cells, System.Random random)
        {
            for (int i = cells.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (cells[i], cells[j]) = (cells[j], cells[i]);
            }
        }

        private static bool TooClose(Vector2 point, List<Vector2> placed, float minSpacingSqr)
        {
            foreach (Vector2 other in placed)
                if ((point - other).sqrMagnitude < minSpacingSqr)
                    return true;
            return false;
        }

        private static bool NearSettlement(Vector2 point, WorldFeatures features, int areaId, float clearance)
        {
            foreach (VillageData village in features.villages)
                if (village.areaId == areaId && Vector2.Distance(point, village.center) < village.radius + clearance)
                    return true;
            foreach (OutpostData outpost in features.outposts)
                if (outpost.areaId == areaId && Vector2.Distance(point, outpost.position) < clearance)
                    return true;
            return false;
        }
    }
}
