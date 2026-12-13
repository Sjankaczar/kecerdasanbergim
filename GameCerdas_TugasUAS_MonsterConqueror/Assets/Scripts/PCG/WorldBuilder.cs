using System.Collections.Generic;
using UnityEngine;

namespace MonsterConqueror.PCG
{
    /// <summary>
    /// Melakukan instansiasi objek-objek fisik ke scene:
    /// 1. Bangunan-bangunan desa
    /// 2. Bangunan posko penjagaan + pagar pelindung posko
    /// 3. Pagar keliling batas dunia (World Boundary Fence)
    /// </summary>
    public static class WorldBuilder
    {
        public static void BuildWorldObjects(
            WorldFeatures features,
            float[,] heightmap,
            WorldConfig config,
            GameObject buildingPrefab,
            GameObject fencePrefab,
            FungiBiomeConfig fungiBiome,
            LoveBombBiomeConfig loveBombBiome,
            Transform parent,
            GoblinBiomeConfig goblinBiome = null,
            int[,] areaMap = null)
        {
            float tileSize = config.tileSize;
            int width = heightmap.GetLength(0);
            int height = heightmap.GetLength(1);
            System.Random placementRandom = new System.Random(config.seed ^ 0x2C1B3C6D);

            // ==========================================
            // 1. INSTANSIASI BANGUNAN DESA
            // ==========================================
            GameObject cottagePrefab = loveBombBiome != null ? loveBombBiome.cottagePrefab : null;
            GameObject roseFencePrefab = loveBombBiome != null ? loveBombBiome.fencePrefab : null;
            bool hasGoblinTents = goblinBiome != null && goblinBiome.enabled &&
                goblinBiome.villageTents != null && goblinBiome.villageTents.Length > 0;
            if (buildingPrefab != null || cottagePrefab != null || hasGoblinTents)
            {
                GameObject villagesRoot = new GameObject("Villages");
                villagesRoot.transform.SetParent(parent, false);

                for (int i = 0; i < features.villages.Count; i++)
                {
                    VillageData v = features.villages[i];
                    GameObject vGroup = new GameObject($"Village_Area_{v.areaId + 1}");
                    vGroup.transform.SetParent(villagesRoot.transform, false);

                    // This territory is populated by the fungi-specific village builder.
                    if (fungiBiome != null && fungiBiome.enabled && v.areaId == fungiBiome.territoryAreaId)
                        continue;

                    bool useCottage = cottagePrefab != null && loveBombBiome != null && v.areaId == loveBombBiome.territoryAreaId;
                    bool useGoblinTents = !useCottage && hasGoblinTents && v.areaId == goblinBiome.territoryAreaId;
                    if (!useCottage && !useGoblinTents && buildingPrefab == null)
                        continue;

                    if (useCottage && loveBombBiome.arena)
                    {
                        LoveBombCourt.Build(v, features, heightmap, config, loveBombBiome, vGroup.transform);
                        continue;
                    }

                    for (int b = 0; b < v.buildingPositions.Count; b++)
                    {
                        Vector2Int bp = v.buildingPositions[b];
                        float y = heightmap[bp.x, bp.y];
                        Vector3 worldPos = new Vector3(bp.x * tileSize, y, bp.y * tileSize);

                        GameObject villagePrefab = buildingPrefab;
                        if (useCottage)
                        {
                            villagePrefab = cottagePrefab;
                        }
                        else if (useGoblinTents)
                        {
                            int variantIndex = (b + Mathf.Abs(config.seed)) % goblinBiome.villageTents.Length;
                            villagePrefab = goblinBiome.villageTents[variantIndex] ?? buildingPrefab;
                        }
                        if (villagePrefab == null)
                            continue;

                        // Rotasi sedikit bervariasi agar desa terlihat alami
                        float angle = (b * 90f) % 360f;
                        if (useCottage || useGoblinTents)
                        {
                            Vector2Int towardCenter = v.center - bp;
                            if (towardCenter != Vector2Int.zero)
                            {
                                angle = Mathf.Atan2(towardCenter.x, towardCenter.y) * Mathf.Rad2Deg;
                                if (!useCottage)
                                    angle += Mathf.Lerp(-12f, 12f, (float)placementRandom.NextDouble());
                            }
                        }
                        Quaternion rot = Quaternion.Euler(0, angle, 0);

                        GameObject buildingObj = Object.Instantiate(villagePrefab, worldPos, rot, vGroup.transform);
                        if (useCottage)
                        {
                            buildingObj.transform.localScale *= Mathf.Min(1f, tileSize * config.buildingMinDistance / 6.5f);
                            buildingObj.name = $"Love_Bomb_Cottage_{b + 1}";
                        }
                        else if (useGoblinTents)
                        {
                            float fitScale = Mathf.Min(1f, tileSize * config.buildingMinDistance / 5.3f);
                            float jitter = 1f + Mathf.Lerp(-goblinBiome.scaleVariation, goblinBiome.scaleVariation, (float)placementRandom.NextDouble());
                            buildingObj.transform.localScale *= fitScale * jitter * goblinBiome.buildingScaleMultiplier;
                            AddAutoBuildingCollider(buildingObj);
                            buildingObj.name = $"{villagePrefab.name}_{b + 1}";
                        }
                        else
                        {
                            buildingObj.name = $"Building_{b + 1}";
                        }
                    }
                }
            }

            // ==========================================
            // 2. INSTANSIASI POSKO PENJAGAAN & PAGAR
            // ==========================================
            bool hasGoblinOutpostTents = goblinBiome != null && goblinBiome.enabled &&
                goblinBiome.outpostTents != null && goblinBiome.outpostTents.Length > 0;
            if (buildingPrefab != null || fencePrefab != null || roseFencePrefab != null || hasGoblinOutpostTents)
            {
                GameObject outpostsRoot = new GameObject("Outposts");
                outpostsRoot.transform.SetParent(parent, false);

                for (int i = 0; i < features.outposts.Count; i++)
                {
                    OutpostData op = features.outposts[i];
                    GameObject opGroup = new GameObject($"Outpost_Area_{op.areaId + 1}_{i + 1}");
                    opGroup.transform.SetParent(outpostsRoot.transform, false);

                    // The fungal builder replaces generic huts and fences for this area.
                    if (fungiBiome != null && fungiBiome.enabled && op.areaId == fungiBiome.territoryAreaId)
                        continue;

                    Vector2Int pos = op.position;
                    float y = heightmap[pos.x, pos.y];
                    Vector3 worldPos = new Vector3(pos.x * tileSize, y, pos.y * tileSize);

                    // 1 Bangunan posko
                    bool useGoblinOutpost = hasGoblinOutpostTents && op.areaId == goblinBiome.territoryAreaId;
                    GameObject postPrefab = useGoblinOutpost
                        ? (goblinBiome.outpostTents[(i + Mathf.Abs(config.seed)) % goblinBiome.outpostTents.Length] ?? buildingPrefab)
                        : buildingPrefab;
                    bool useLoveBombTower = loveBombBiome != null && loveBombBiome.watchtowerPrefab != null &&
                        op.areaId == loveBombBiome.territoryAreaId;
                    if (useLoveBombTower)
                    {
                        float scale = Mathf.Min(1f, config.outpostFenceRadius * tileSize / 2.5f);
                        GameObject tower = Object.Instantiate(loveBombBiome.watchtowerPrefab, worldPos, Quaternion.identity, opGroup.transform);
                        tower.transform.localScale *= scale;
                    }
                    else if (postPrefab != null)
                    {
                        Quaternion postRot = useGoblinOutpost ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
                        GameObject postBuilding = Object.Instantiate(postPrefab, worldPos, postRot, opGroup.transform);
                        if (useGoblinOutpost)
                        {
                            postBuilding.transform.localScale *= Mathf.Min(1f, tileSize * config.buildingMinDistance / 5.3f)
                                * goblinBiome.buildingScaleMultiplier;
                            AddAutoBuildingCollider(postBuilding);
                            postBuilding.name = $"Goblin_Outpost_{postPrefab.name}";
                        }
                        else
                        {
                            postBuilding.name = "Outpost_Main_Building";
                        }
                    }

                    // Tembok pagar di sekeliling posko
                    bool useRoseFence = roseFencePrefab != null && op.areaId == loveBombBiome.territoryAreaId;
                    GameObject outpostFencePrefab = useRoseFence ? roseFencePrefab : fencePrefab;
                    if (outpostFencePrefab != null)
                    {
                        for (int f = 0; f < op.fencePositions.Count; f++)
                        {
                            Vector3 gridOffset = op.fencePositions[f];
                            float fx = gridOffset.x * tileSize;
                            float fz = gridOffset.z * tileSize;
                            float fy = HeightmapGenerator.GetInterpolatedHeight(heightmap, gridOffset.x, gridOffset.z);

                            Vector3 fenceWorldPos = new Vector3(fx, fy, fz);
                            Quaternion fenceRot = op.fenceRotations[f];

                            GameObject fenceObj = Object.Instantiate(outpostFencePrefab, fenceWorldPos, fenceRot, opGroup.transform);
                            if (useRoseFence)
                            {
                                Vector3 scale = fenceObj.transform.localScale;
                                scale.x *= 1.5f;
                                fenceObj.transform.localScale = scale;
                            }
                            fenceObj.name = useRoseFence ? $"Love_Bomb_Outpost_Fence_{f + 1}" : $"Outpost_Fence_{f + 1}";
                        }
                    }
                }
            }

            // ==========================================
            // 3. PAGAR KELILING BATAS DUNIA (BORDER FENCE)
            // ==========================================
            if (config.spawnBoundaryFence && (fencePrefab != null || roseFencePrefab != null))
            {
                GameObject boundaryRoot = new GameObject("World_Boundary_Fences");
                boundaryRoot.transform.SetParent(parent, false);

                const int step = 2; // Jarak antar titik tengah pagar dalam satuan grid.

                // Batas Selatan (Z = 1) & Utara (Z = height - 2)
                for (int x = 1; x < width - 1; x += step)
                {
                    PlaceBoundaryFence(x, 1, 0f, 0f);
                    PlaceBoundaryFence(x, height - 2, 0f, 180f);
                }

                // Batas Barat (X = 1) & Timur (X = width - 2)
                for (int z = 1; z < height - 1; z += step)
                {
                    PlaceBoundaryFence(1, z, 90f, 90f);
                    PlaceBoundaryFence(width - 2, z, 90f, -90f);
                }

                void PlaceBoundaryFence(int x, int z, float standardAngle, float roseAngle)
                {
                    bool useRoseFence = roseFencePrefab != null && areaMap != null &&
                        areaMap[x, z] == loveBombBiome.territoryAreaId;
                    GameObject prefab = useRoseFence ? roseFencePrefab : fencePrefab;
                    if (prefab == null)
                        return;

                    float y = HeightmapGenerator.GetInterpolatedHeight(heightmap, x, z);
                    var position = new Vector3(x * tileSize, y, z * tileSize);
                    Quaternion rotation = Quaternion.Euler(0f, useRoseFence ? roseAngle : standardAngle, 0f);
                    GameObject fence = Object.Instantiate(prefab, position, rotation, boundaryRoot.transform);
                    if (useRoseFence)
                    {
                        Vector3 scale = fence.transform.localScale;
                        scale.x *= step * tileSize / 2f;
                        fence.transform.localScale = scale;
                    }
                }
            }
        }

        /// <summary>
        /// Adds non-convex mesh colliders using the tent's actual render meshes,
        /// preserving their surface topology. MeshColliders follow the mesh
        /// transforms and scale with the building instance.
        /// </summary>
        private static void AddAutoBuildingCollider(GameObject building)
        {
            MeshFilter[] meshFilters = building.GetComponentsInChildren<MeshFilter>();
            foreach (MeshFilter meshFilter in meshFilters)
            {
                if (meshFilter == null || meshFilter.sharedMesh == null)
                    continue;

                MeshCollider collider = meshFilter.GetComponent<MeshCollider>();
                if (collider == null)
                    collider = meshFilter.gameObject.AddComponent<MeshCollider>();

                collider.sharedMesh = meshFilter.sharedMesh;
                collider.convex = false;
            }
        }
    }
}
