using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.Rendering;

namespace MonsterConqueror.PCG
{
    public sealed class LoveBombFlowers : MonoBehaviour
    {
        private readonly List<Mesh> combinedMeshes = new List<Mesh>();

        public static void Place(GameObject terrain, AreaPartitioner.PartitionResult partition,
            WorldFeatures features, WorldConfig world, LoveBombBiomeConfig biome, int seed)
        {
            MeshCollider ground = terrain.GetComponent<MeshCollider>();
            Bounds bounds = ground.sharedMesh.bounds;
            var random = new System.Random(seed ^ 71387);
            var prefabParts = new Dictionary<GameObject, PrefabPart[]>();
            var chunks = new Dictionary<Vector2Int, Dictionary<Material, List<CombineInstance>>>();
            int[,] areas = partition.areaMap;
            int areaId = biome.territoryAreaId;
            float tile = world.tileSize;
            float spacing = Mathf.Max(0.46f / tile, Mathf.Sqrt(partition.areaSizes[areaId] / 21000f));
            float clumpScale = Mathf.Max(0.84f, spacing * tile / 0.64f);
            float roadClearance = world.pathWidth * 0.5f + (0.53f * clumpScale + 0.11f) / tile;
            int columns = Mathf.FloorToInt((areas.GetLength(0) - 1) / spacing);
            int rows = Mathf.FloorToInt((areas.GetLength(1) - 1) / spacing);
            float noiseOffset = (float)random.NextDouble() * 100f;
            Transform surface = terrain.transform;
            float rayDistance = (bounds.size.y + 2f) * Mathf.Abs(surface.lossyScale.y);

            Physics.SyncTransforms();
            for (int z = 0; z < rows; z++)
            for (int x = 0; x < columns; x++)
            {
                Vector2 grid = new Vector2(x + Mathf.Lerp(0.30f, 0.70f, (float)random.NextDouble()),
                    z + Mathf.Lerp(0.30f, 0.70f, (float)random.NextDouble())) * spacing;
                Vector2Int cell = Vector2Int.RoundToInt(grid);
                if (areas[cell.x, cell.y] != areaId ||
                    features.blockedForestSpawnCells.Contains(cell) ||
                    AreaPartitioner.GetAreaAt(grid, partition.seeds, world, partition.warpOffsets) != areaId ||
                    features.IsPointOnRoad(grid, roadClearance) ||
                    features.villages.Exists(village => (grid - village.center).sqrMagnitude < village.radius * village.radius) ||
                    features.outposts.Exists(outpost => (grid - outpost.position).sqrMagnitude <
                        world.outpostFenceRadius * world.outpostFenceRadius))
                    continue;

                Vector3 top = new Vector3(grid.x * tile, bounds.max.y + 1f, grid.y * tile);
                Ray ray = new Ray(surface.TransformPoint(top), -surface.up);
                if (!ground.Raycast(ray, out RaycastHit hit, rayDistance))
                    continue;

                float patch = Mathf.PerlinNoise(grid.x * 0.28f + noiseOffset, grid.y * 0.28f);
                GameObject prefab = ChoosePrefab(biome, patch, random);
                if (prefab == null)
                    continue;
                if (!prefabParts.TryGetValue(prefab, out PrefabPart[] parts))
                {
                    parts = ReadPrefabParts(prefab);
                    prefabParts.Add(prefab, parts);
                }
                if (parts.Length == 0)
                    continue;

                Vector3 foot = surface.InverseTransformPoint(hit.point);
                Quaternion rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
                float scale = clumpScale * Mathf.Lerp(0.86f, 1.15f, (float)random.NextDouble());
                Matrix4x4 placement = Matrix4x4.TRS(foot, rotation, Vector3.one * scale);
                Vector2Int chunk = new Vector2Int(x / 32, z / 32);
                if (!chunks.TryGetValue(chunk, out Dictionary<Material, List<CombineInstance>> batches))
                {
                    batches = new Dictionary<Material, List<CombineInstance>>();
                    chunks.Add(chunk, batches);
                }

                foreach (PrefabPart part in parts)
                {
                    if (!batches.TryGetValue(part.Material, out List<CombineInstance> instances))
                    {
                        instances = new List<CombineInstance>();
                        batches.Add(part.Material, instances);
                    }
                    instances.Add(new CombineInstance
                    {
                        mesh = part.Mesh,
                        subMeshIndex = part.SubMesh,
                        transform = placement * part.LocalTransform
                    });
                }
            }

            if (chunks.Count == 0)
                return;

            var meadow = new GameObject("Love_Bomb_Meadow");
            meadow.transform.SetParent(surface, false);
            meadow.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            LoveBombFlowers owner = meadow.AddComponent<LoveBombFlowers>();
            foreach (var chunk in chunks)
            foreach (var batch in chunk.Value)
                owner.AddBatch(chunk.Key, batch.Key, batch.Value);
        }

        private static GameObject ChoosePrefab(LoveBombBiomeConfig biome, float patch, System.Random random)
        {
            double choice = random.NextDouble();
            float flowerChance = Mathf.Lerp(0.07f, 0.23f, patch);
            if (choice < flowerChance && biome.flowerBushPrefabs != null && biome.flowerBushPrefabs.Length > 0)
                return biome.flowerBushPrefabs[random.Next(biome.flowerBushPrefabs.Length)] ?? biome.baseGrassPrefab;
            if (choice < flowerChance + Mathf.Lerp(0.08f, 0.18f, patch))
                return biome.tallGrassPrefab != null ? biome.tallGrassPrefab : biome.baseGrassPrefab;
            if (choice < 0.56)
                return biome.smallLeafPrefab != null ? biome.smallLeafPrefab : biome.baseGrassPrefab;
            return biome.baseGrassPrefab;
        }

        private static PrefabPart[] ReadPrefabParts(GameObject prefab)
        {
            var parts = new List<PrefabPart>();
            foreach (MeshFilter filter in prefab.GetComponentsInChildren<MeshFilter>())
            {
                Mesh mesh = filter.sharedMesh;
                MeshRenderer renderer = filter.GetComponent<MeshRenderer>();
                if (mesh == null || !mesh.isReadable || renderer == null || !renderer.enabled)
                    continue;

                Matrix4x4 local = prefab.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < Mathf.Min(mesh.subMeshCount, materials.Length); i++)
                    if (materials[i] != null)
                        parts.Add(new PrefabPart(mesh, i, local, materials[i]));
            }
            return parts.ToArray();
        }

        private void AddBatch(Vector2Int chunk, Material material, List<CombineInstance> instances)
        {
            var mesh = new Mesh
            {
                name = $"Love Bomb Cover {chunk.x}, {chunk.y}",
                indexFormat = IndexFormat.UInt32
            };
            combinedMeshes.Add(mesh);
            // Keep UV2 as authored so wind pivots and weights survive the mesh combination.
            mesh.CombineMeshes(instances.ToArray(), true, true, false);
            Bounds animatedBounds = mesh.bounds;
            animatedBounds.Expand(0.26f);
            mesh.bounds = animatedBounds;
            mesh.UploadMeshData(true);

            var patch = new GameObject(mesh.name);
            patch.transform.SetParent(transform, false);
            patch.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = patch.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            patch.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        }

        private void OnDestroy()
        {
            foreach (Mesh mesh in combinedMeshes)
            {
                if (Application.isPlaying)
                    Destroy(mesh);
                else
                    DestroyImmediate(mesh);
            }
        }

        private readonly struct PrefabPart
        {
            public readonly Mesh Mesh;
            public readonly int SubMesh;
            public readonly Matrix4x4 LocalTransform;
            public readonly Material Material;

            public PrefabPart(Mesh mesh, int subMesh, Matrix4x4 localTransform, Material material)
            {
                Mesh = mesh;
                SubMesh = subMesh;
                LocalTransform = localTransform;
                Material = material;
            }
        }
    }
}
