using System.Collections.Generic;
using UnityEngine;

namespace MonsterConqueror.PCG
{
    public sealed class LoveBombBiomeConfig : ScriptableObject
    {
        [Range(0, 2)] public int territoryAreaId;
        public Color terrainColor = new Color(0.91f, 0.72f, 0.78f);
        public Color forestFloorColor = new Color(0.76f, 0.53f, 0.65f);
        [Min(0.1f)] public float treeScale = 1.12f;
        public GameObject treePrefab;
        public GameObject smallMonster;
        public GameObject mediumMonster;

        public void PlaceTrees(int[,] areas, WorldFeatures features, float[,] heights, WorldConfig world,
            int seed, Transform parent)
        {
            if (treePrefab == null)
                return;

            Transform root = new GameObject("Love_Bomb_Forest").transform;
            root.SetParent(parent, false);
            List<Vector2Int> cells = new List<Vector2Int>(features.forestCells);
            List<Vector2Int> trees = new List<Vector2Int>();
            System.Random random = new System.Random(seed);
            for (int i = cells.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (cells[i], cells[j]) = (cells[j], cells[i]);
            }

            float tile = world.tileSize;
            foreach (Vector2Int cell in cells)
            {
                if (areas[cell.x, cell.y] != territoryAreaId || features.blockedForestSpawnCells.Contains(cell))
                    continue;
                if (trees.Exists(other => (other - cell).sqrMagnitude * tile * tile < 36f) ||
                    features.IsPointOnRoad(cell, world.pathWidth + 1.5f / tile))
                    continue;

                float y = HeightmapGenerator.GetInterpolatedHeight(heights, cell.x, cell.y);
                Vector3 position = new Vector3(cell.x * tile, y - 0.08f, cell.y * tile);
                Quaternion rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
                GameObject tree = Instantiate(treePrefab, position, rotation, root);
                tree.transform.localScale *= treeScale * Mathf.Lerp(0.85f, 1.15f, (float)random.NextDouble());
                trees.Add(cell);
                foreach (Vector2Int offset in SpawnClearance)
                    features.blockedForestSpawnCells.Add(cell + offset);
            }
        }

        private static readonly Vector2Int[] SpawnClearance =
        {
            Vector2Int.zero, Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right
        };
    }
}
