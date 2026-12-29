using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;

namespace MonsterConqueror.PCG
{
    /// <summary>
    /// Melakukan instansiasi objek-objek fisik ke scene:
    /// 1. Bangunan-bangunan desa
    /// 2. Bangunan posko penjagaan + pagar pelindung posko
    /// 3. Tebing keliling dunia
    /// </summary>
    public static class WorldBuilder
    {
        private const float GoblinArenaRampRun = 10f;
        private const float GoblinArenaRampWidth = 6f;
        private const float GoblinArenaRampLanding = 1f;
        private const int GoblinHousesPerCompound = 4;
        private const int GoblinMinHousesPerCompound = 3;
        private const float GoblinCompoundHouseRadius = 5.0f;
        private const float GoblinCompoundFenceMargin = 0.65f;
        private const float GoblinBossHouseStairYaw = 69.2f;

        public static void PlaceGoblinArenaSite(WorldFeatures features, int[,] areaMap, float[,] heightmap,
            WorldConfig config, GoblinBiomeConfig biome)
        {
            if (features == null || biome == null || biome.arenaPrefab == null || areaMap == null) return;
            VillageData village = features.villages.Find(v => v.areaId == biome.territoryAreaId);
            if (village == null) return;

            int width = heightmap.GetLength(0);
            int height = heightmap.GetLength(1);
            float tile = Mathf.Max(0.01f, config.tileSize);
            Bounds prefabBounds = GetRendererBounds(biome.arenaPrefab);
            int minDx = Mathf.FloorToInt(prefabBounds.min.x / tile) - 1;
            int maxDx = Mathf.CeilToInt(prefabBounds.max.x / tile) + 1;
            int minDz = Mathf.FloorToInt(prefabBounds.min.z / tile) - 1;
            int maxDz = Mathf.CeilToInt((prefabBounds.max.z + GoblinArenaRampRun) / tile) + 1;

            float[] villageClearances = { village.radius + 2f, village.radius, 0f };
            bool found = false;
            Vector2Int bestCell = village.center;
            foreach (float clearance in villageClearances)
            {
                float bestScore = float.MaxValue;
                for (int z = 0; z < height; z++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        if (areaMap[x, z] != biome.territoryAreaId) continue;
                        int xMin = x + minDx;
                        int xMax = x + maxDx;
                        int zMin = z + minDz;
                        int zMax = z + maxDz;
                        if (xMin < 1 || zMin < 1 || xMax >= width - 1 || zMax >= height - 1) continue;

                        bool inside = true;
                        for (int cz = zMin; cz <= zMax && inside; cz++)
                        {
                            for (int cx = xMin; cx <= xMax; cx++)
                            {
                                if (areaMap[cx, cz] != biome.territoryAreaId)
                                {
                                    inside = false;
                                    break;
                                }
                            }
                        }
                        if (!inside) continue;

                        if (clearance > 0f)
                        {
                            float nearestX = Mathf.Clamp(village.center.x, xMin, xMax);
                            float nearestZ = Mathf.Clamp(village.center.y, zMin, zMax);
                            if (Vector2.Distance(new Vector2(nearestX, nearestZ), village.center) < clearance)
                                continue;
                        }

                        float score = Vector2.Distance(new Vector2(x, z), village.center);
                        if (!found || score < bestScore)
                        {
                            found = true;
                            bestScore = score;
                            bestCell = new Vector2Int(x, z);
                        }
                    }
                }
                if (found) break;
            }

            if (!found)
            {
                Debug.LogWarning("[WorldBuilder] Goblin Arena site not found inside goblin territory.");
                return;
            }

            features.goblinArenaCell = bestCell;
            features.goblinArenaSitePlaced = true;
            int footprintX = bestCell.x + minDx;
            int footprintZ = bestCell.y + minDz;
            features.goblinArenaFootprintTiles = new RectInt(footprintX, footprintZ,
                maxDx - minDx + 1, maxDz - minDz + 1);
            int rampFootDz = Mathf.RoundToInt((Mathf.Max(0f, prefabBounds.max.z - 2.5f) + GoblinArenaRampRun) / tile);
            features.goblinArenaRampFootCell = new Vector2Int(bestCell.x, bestCell.y + rampFootDz);
            features.goblinArenaRampFootSet = true;

            int clearMinX = footprintX - 1;
            int clearMaxX = bestCell.x + maxDx + 1;
            int clearMinZ = footprintZ - 1;
            int clearMaxZ = bestCell.y + maxDz + 1;
            for (int z = clearMinZ; z <= clearMaxZ; z++)
            {
                for (int x = clearMinX; x <= clearMaxX; x++)
                {
                    Vector2Int cell = new Vector2Int(x, z);
                    features.forestCells.Remove(cell);
                    features.blockedForestSpawnCells.Add(cell);
                }
            }
        }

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
                bool goblinChiefHouseSpawned = false;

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

                    bool hasArena = false;
                    Bounds arenaBounds = default;
                    Vector2Int arenaCell = v.center;
                    if (useGoblinTents && goblinBiome.arenaPrefab != null && features.goblinArenaSitePlaced)
                    {
                        hasArena = PlaceGoblinArena(features, heightmap, config,
                            goblinBiome.arenaPrefab, goblinBiome, vGroup.transform, out arenaBounds);
                        arenaCell = features.goblinArenaCell;
                    }

                    List<Vector2Int> goblinPositions = useGoblinTents
                        ? (features.goblinHouseCells != null && features.goblinHouseCells.Count > 0
                            ? new List<Vector2Int>(features.goblinHouseCells)
                            : BuildGoblinVillagePositions(v, features, config, areaMap, goblinBiome, tileSize, hasArena))
                        : null;

                    int buildingCount = useGoblinTents ? goblinPositions.Count : v.buildingPositions.Count;
                    for (int b = 0; b < buildingCount; b++)
                    {
                        // PlanGoblinVillageLayout reserves the first slot for the large boss house.
                        bool useGoblinChiefHouse = useGoblinTents && b == 0 && !goblinChiefHouseSpawned &&
                            goblinBiome.chieftainHouse != null && features.goblinBossHouseRadiusTiles > 0f;
                        Vector2Int bp = useGoblinTents ? goblinPositions[b] : v.buildingPositions[b];
                        float y = heightmap[bp.x, bp.y];
                        Vector3 worldPos = new Vector3(bp.x * tileSize, y, bp.y * tileSize);

                        GameObject villagePrefab = buildingPrefab;
                        if (useCottage)
                        {
                            villagePrefab = cottagePrefab;
                        }
                        else if (useGoblinTents)
                        {
                            if (useGoblinChiefHouse)
                            {
                                villagePrefab = goblinBiome.chieftainHouse;
                            }
                            else
                            {
                                int variantIndex = (b + Mathf.Abs(config.seed)) % goblinBiome.villageTents.Length;
                                villagePrefab = goblinBiome.villageTents[variantIndex] ?? buildingPrefab;
                            }
                        }
                        if (villagePrefab == null)
                            continue;

                        // Rotasi sedikit bervariasi agar desa terlihat alami
                        float angle = (b * 90f) % 360f;
                        if (useCottage || useGoblinTents)
                        {
                            if (useGoblinTents)
                            {
                                Vector2 houseGrid = new Vector2(bp.x, bp.y);
                                Vector2 towardRoad = features.NearestRoadPoint(houseGrid) - houseGrid;
                                if (towardRoad.sqrMagnitude > 0.0001f)
                                {
                                    angle = Mathf.Atan2(towardRoad.x, towardRoad.y) * Mathf.Rad2Deg;
                                    if (useGoblinChiefHouse)
                                        angle += 180f - GoblinBossHouseStairYaw;
                                    else
                                        angle += Mathf.Lerp(-10f, 10f, (float)placementRandom.NextDouble());
                                }
                            }
                            else
                            {
                                Vector2Int towardCenter = v.center - bp;
                                if (towardCenter != Vector2Int.zero)
                                    angle = Mathf.Atan2(towardCenter.x, towardCenter.y) * Mathf.Rad2Deg;
                            }
                        }
                        Quaternion rot = Quaternion.Euler(0, angle, 0);
                        if (useGoblinChiefHouse)
                            rot *= Quaternion.Euler(-90f, 0f, 0f);

                        GameObject buildingObj = Object.Instantiate(villagePrefab, worldPos, rot, vGroup.transform);
                        if (useCottage)
                        {
                            buildingObj.transform.localScale *= Mathf.Min(1f, tileSize * config.buildingMinDistance / 6.5f);
                            buildingObj.name = $"Love_Bomb_Cottage_{b + 1}";
                        }
                        else if (useGoblinTents)
                        {
                            float fitScale = Mathf.Min(1f, tileSize * config.buildingMinDistance / 5.3f);
                            float jitter = useGoblinChiefHouse
                                ? 1f
                                : 1f + Mathf.Lerp(-goblinBiome.scaleVariation, goblinBiome.scaleVariation, (float)placementRandom.NextDouble());
                            float buildingScale = useGoblinChiefHouse
                                ? goblinBiome.chieftainHouseScaleMultiplier
                                : goblinBiome.buildingScaleMultiplier;
                            buildingObj.transform.localScale *= fitScale * jitter * buildingScale;
                            if (!useGoblinChiefHouse && hasArena && OverlapsInXZ(GetRendererBounds(buildingObj), arenaBounds, 0.25f))
                            {
                                Object.DestroyImmediate(buildingObj);
                                continue;
                            }
                            AddAutoBuildingCollider(buildingObj);
                            if (useGoblinChiefHouse)
                            {
                                goblinChiefHouseSpawned = true;
                                Debug.Log($"[WorldBuilder] Spawned Goblin boss house at grid ({bp.x}, {bp.y}), world {worldPos}.");
                            }
                            buildingObj.name = useGoblinChiefHouse
                                ? "Goblin_Boss_House"
                                : $"{villagePrefab.name}_{b + 1}";
                        }
                        else
                        {
                            buildingObj.name = $"Building_{b + 1}";
                        }
                    }

                    if (useGoblinTents && !goblinChiefHouseSpawned && goblinBiome.chieftainHouse != null)
                        Debug.LogWarning("[WorldBuilder] Goblin boss house was not spawned: no valid road-facing Goblin site was available.");

                    if (useGoblinTents && goblinPositions != null && goblinPositions.Count > 0)
                    {
                        GoblinDesertEnvironment.DecorateGoblinVillage(features, v, goblinPositions,
                            heightmap, config, goblinBiome, areaMap, vGroup.transform, placementRandom);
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
                            postBuilding.transform.localScale *= goblinBiome.outpostScaleMultiplier *
                                Mathf.Min(1f, tileSize * config.buildingMinDistance / 5.3f);
                            if (goblinBiome.outpostMaterial != null)
                            {
                                foreach (Renderer renderer in postBuilding.GetComponentsInChildren<Renderer>(true))
                                    renderer.sharedMaterial = goblinBiome.outpostMaterial;
                            }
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
                    bool useGoblinWall = useGoblinOutpost && goblinBiome.outpostWallPrefab != null;
                    if (useGoblinWall)
                    {
                        PlaceGoblinOutpostWalls(op, worldPos, tileSize, goblinBiome, opGroup.transform);
                    }
                    else
                    {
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
                                fenceObj.name = useRoseFence
                                    ? $"Love_Bomb_Outpost_Fence_{f + 1}"
                                    : $"Outpost_Fence_{f + 1}";
                            }
                        }
                    }
                }
            }

            // ==========================================
            if (config.spawnBoundaryFence)
                Canyon.Build(width, height, tileSize, heightmap, parent);

            // Inspect the generated hierarchy, not just the prefab/config references. This
            // distinguishes a failed spawn from an instantiated model with no visible meshes.
            GoblinBossHouseSpawnAudit.Run(features, goblinBiome, parent);
        }

        private static bool FindGoblinBossHouseCell(VillageData village, WorldFeatures features,
            WorldConfig config, int[,] areaMap, GoblinBiomeConfig goblinBiome, float tileSize,
            out Vector2Int bestCell)
        {
            bestCell = default;
            float fitScale = Mathf.Min(1f, tileSize * config.buildingMinDistance / 5.3f);
            float houseScale = fitScale * Mathf.Max(0.1f, goblinBiome.chieftainHouseScaleMultiplier);
            // Use the full scaled footprint, including the stairs, so the house cannot intrude
            // into the path. Keep a small extra gap for renderer bounds and path edge variation.
            float radius = Mathf.Max(1.25f, GetPrefabFootprintRadiusTiles(
                goblinBiome.chieftainHouse, houseScale, tileSize, true));
            float minRoadDistance = config.pathWidth * 0.5f + radius + 0.35f;
            float maxRoadDistance = minRoadDistance + 2.0f;
            float bestScore = float.MaxValue;
            float fallbackScore = float.MaxValue;
            Vector2Int fallbackCell = default;
            bool found = false;
            bool foundFallback = false;

            for (int z = 2; z < areaMap.GetLength(1) - 2; z++)
            {
                for (int x = 2; x < areaMap.GetLength(0) - 2; x++)
                {
                    if (areaMap[x, z] != goblinBiome.territoryAreaId) continue;
                    Vector2Int cell = new Vector2Int(x, z);
                    float roadDistance = features.DistanceToNearestRoad(new Vector2(x, z));
                    if (roadDistance < minRoadDistance) continue;
                    if (!IsGoblinTerritoryCircleClear(new Vector2(x, z), radius, areaMap,
                            goblinBiome.territoryAreaId) || IsTooCloseToGoblinCompounds(new Vector2(x, z),
                            radius + GoblinCompoundFenceMargin, features.goblinFenceCompounds))
                        continue;

                    // Fallback keeps the stairs beside a path and avoids the arena/outpost,
                    // even when the remaining checks for a regular village house fail.
                    if (features.DistanceToGoblinArenaFootprint(x, z) >= radius + 2.0f)
                    {
                        bool clearOfOutposts = true;
                        foreach (OutpostData outpost in features.outposts)
                        {
                            if (outpost.areaId == goblinBiome.territoryAreaId &&
                                Vector2.Distance(cell, outpost.position) < config.outpostFenceRadius + radius + 1.8f)
                            {
                                clearOfOutposts = false;
                                break;
                            }
                        }
                        float fallbackCandidateScore = roadDistance + Vector2.Distance(cell, village.center) * 0.02f;
                        if (clearOfOutposts && fallbackCandidateScore < fallbackScore)
                        {
                            fallbackScore = fallbackCandidateScore;
                            fallbackCell = cell;
                            foundFallback = true;
                        }
                    }

                    if (roadDistance > maxRoadDistance ||
                        !IsGoblinHouseSiteValid(cell, features, config, areaMap, goblinBiome.territoryAreaId, radius))
                        continue;
                    float score = roadDistance + Vector2.Distance(cell, village.center) * 0.02f;
                    if (score >= bestScore) continue;
                    bestScore = score;
                    bestCell = cell;
                    found = true;
                }
            }
            if (found) return true;
            if (!foundFallback) return false;
            bestCell = fallbackCell;
            return true;
        }

        private static bool PlaceGoblinArena(WorldFeatures features, float[,] heightmap, WorldConfig config,
            GameObject arenaPrefab, GoblinBiomeConfig goblinBiome, Transform parent, out Bounds arenaBounds)
        {
            arenaBounds = default;
            if (arenaPrefab == null || !features.goblinArenaSitePlaced)
                return false;

            float tileSize = config.tileSize;
            Vector2Int arenaCell = features.goblinArenaCell;
            float y = HeightmapGenerator.GetInterpolatedHeight(heightmap, arenaCell.x, arenaCell.y);
            Vector3 worldPos = new Vector3(arenaCell.x * tileSize, y, arenaCell.y * tileSize);
            GameObject arena = Object.Instantiate(arenaPrefab, worldPos, Quaternion.identity, parent);
            arena.name = "Goblin_Arena";
            AddAutoBuildingCollider(arena);
            arenaBounds = GetRendererBounds(arena);

            Physics.SyncTransforms();
            Vector3 origin = new Vector3(worldPos.x, arenaBounds.max.y + 1f, worldPos.z);
            float distance = arenaBounds.size.y + 2f;
            RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, distance, ~0, QueryTriggerInteraction.Ignore);
            float bestY = float.NegativeInfinity;
            Vector3 bestPoint = default;
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider == null || !hit.collider.transform.IsChildOf(arena.transform))
                    continue;
                if (hit.point.y > bestY)
                {
                    bestY = hit.point.y;
                    bestPoint = hit.point;
                }
            }
            if (bestY > float.NegativeInfinity)
            {
                features.hasGoblinArena = true;
                features.goblinArenaBossPosition = new Vector3(bestPoint.x, bestY + 0.01f, bestPoint.z);
                float floorEdgeZ = BuildGoblinArenaRamp(features, goblinBiome, arena, worldPos, bestY, arenaBounds, config, parent);
                if (goblinBiome != null)
                {
                    System.Random arenaRandom = new System.Random(config.seed ^ 0x51A7E5);
                    GoblinDesertEnvironment.DecorateGoblinArena(arena, worldPos, bestY, floorEdgeZ,
                        arenaBounds, config, goblinBiome, features, parent, arenaRandom);
                }
            }
            return true;
        }

        private static float BuildGoblinArenaRamp(WorldFeatures features, GoblinBiomeConfig biome, GameObject arena,
            Vector3 arenaWorldPos, float floorWorldY, Bounds arenaBounds, WorldConfig config, Transform parent)
        {
            float maxZ = arenaBounds.max.z - arenaWorldPos.z;
            float floorEdgeZ = Mathf.Max(0f, maxZ - 2.5f);
            float rayStartY = arenaBounds.max.y + 1f;
            float rayDistance = arenaBounds.size.y + 2f;
            for (float d = 0f; d <= maxZ + 0.5f; d += 0.25f)
            {
                Vector3 origin = new Vector3(arenaWorldPos.x, rayStartY, arenaWorldPos.z + d);
                if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, rayDistance, ~0, QueryTriggerInteraction.Ignore))
                    continue;
                if (hit.collider == null || !hit.collider.transform.IsChildOf(arena.transform))
                    continue;
                if (Mathf.Abs(hit.point.y - floorWorldY) <= 0.2f)
                    floorEdgeZ = d;
            }

            float topY = floorWorldY - arenaWorldPos.y + 0.015f;
            float groundY = 0.01f;
            float zTop = floorEdgeZ - GoblinArenaRampLanding;
            float zEdge = floorEdgeZ;
            float zBottom = floorEdgeZ + GoblinArenaRampRun;
            if (features != null && features.goblinArenaRampFootSet)
            {
                float footLocalZ = features.goblinArenaRampFootCell.y * Mathf.Max(0.01f, config.tileSize) - arenaWorldPos.z;
                if (footLocalZ > zEdge + 2f)
                    zBottom = footLocalZ;
            }
            float topHalfWidth = GoblinArenaRampWidth * 0.35f;
            float bottomHalfWidth = GoblinArenaRampWidth * 0.47f;
            const int segZ = 28;
            const int segX = 12;
            float noiseSeed = (Mathf.Abs(config.seed) % 997) * 0.137f;
            Vector3[,] grid = new Vector3[segZ + 1, segX + 1];
            Vector2[] uvs = new Vector2[(segZ + 1) * (segX + 1)];

            for (int s = 0; s <= segZ; s++)
            {
                float t = (float)s / segZ;
                float z = Mathf.Lerp(zTop, zBottom, t);
                float slopeT = Mathf.Clamp01((z - zEdge) / Mathf.Max(0.01f, zBottom - zEdge));
                float endDamp = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(slopeT / 0.16f, (1f - slopeT) / 0.18f)));
                if (z <= zEdge + 0.35f) endDamp = 0f;

                float centerX = Mathf.Sin(t * Mathf.PI) * 0.95f + Mathf.Sin(t * Mathf.PI * 2f) * 0.55f +
                                (Mathf.PerlinNoise(t * 4.3f + 4.4f + noiseSeed, 3.1f) - 0.5f) * 0.75f * endDamp;
                float widthNoise = (Mathf.PerlinNoise(t * 3.6f + 7.1f, 2.4f) - 0.5f) * 0.75f +
                                   (Mathf.PerlinNoise(s * 0.63f + 12.4f + noiseSeed, 6.1f) - 0.5f) * 0.45f * endDamp;
                float halfWidth = Mathf.Max(1.65f,
                    Mathf.Lerp(topHalfWidth, bottomHalfWidth, t) + widthNoise);
                float baseHeight = z <= zEdge
                    ? topY
                    : Mathf.Lerp(topY, groundY, slopeT);

                float longUndulation = (Mathf.PerlinNoise(slopeT * 3.4f + 2.7f + noiseSeed, 0.43f) - 0.5f) * 0.45f;
                float midUndulation = (Mathf.PerlinNoise(s * 0.53f + 8.3f + noiseSeed, 1.27f) - 0.5f) * 0.22f;
                float crossSlope = (Mathf.PerlinNoise(slopeT * 2.7f + 15.6f + noiseSeed, 4.2f) - 0.5f) * 0.30f;

                for (int c = 0; c <= segX; c++)
                {
                    float u = (float)c / segX;
                    float across = u * 2f - 1f;
                    float x = centerX + across * halfWidth;
                    float crossRoughness = (Mathf.PerlinNoise(s * 0.44f + 5.2f + noiseSeed, c * 0.78f + 9.3f) - 0.5f) * 0.24f +
                                           (Mathf.PerlinNoise(s * 1.12f + 17.2f + noiseSeed, c * 1.45f + 2.1f) - 0.5f) * 0.10f;
                    float uneven = (longUndulation + midUndulation + crossSlope * across + crossRoughness) * endDamp;
                    grid[s, c] = new Vector3(x, baseHeight + uneven, z);
                    uvs[s * (segX + 1) + c] = new Vector2(u * halfWidth * 0.72f, (z - zTop) * 0.35f);
                }
            }

            List<int> triangles = new List<int>();
            for (int s = 0; s < segZ; s++)
            {
                for (int c = 0; c < segX; c++)
                {
                    int a = s * (segX + 1) + c;
                    int b = (s + 1) * (segX + 1) + c;
                    int cc = (s + 1) * (segX + 1) + c + 1;
                    int d = s * (segX + 1) + c + 1;
                    triangles.Add(a); triangles.Add(b); triangles.Add(cc);
                    triangles.Add(a); triangles.Add(cc); triangles.Add(d);
                }
            }

            Vector3[] vertices = new Vector3[(segZ + 1) * (segX + 1)];
            for (int s = 0; s <= segZ; s++)
                for (int c = 0; c <= segX; c++)
                    vertices[s * (segX + 1) + c] = grid[s, c];

            Mesh rampMesh = new Mesh { name = "GoblinArenaRampMesh" };
            rampMesh.vertices = vertices;
            rampMesh.uv = uvs;
            rampMesh.triangles = triangles.ToArray();
            rampMesh.RecalculateNormals();
            rampMesh.RecalculateBounds();

            Color rampColor = biome != null ? biome.rampColor : config.pathColor;
            GameObject ramp = new GameObject("Goblin_Arena_Ramp");
            ramp.transform.SetParent(parent, false);
            ramp.transform.position = arenaWorldPos;
            ramp.AddComponent<MeshFilter>().sharedMesh = rampMesh;
            ramp.AddComponent<MeshRenderer>().sharedMaterial =
                GoblinDesertEnvironment.CreateRampDirtMaterial(rampColor);
            ramp.AddComponent<MeshCollider>().sharedMesh = rampMesh;

            // Natural rocky cliff skirts on both ramp edges.
            List<Vector3> cliffVerts = new List<Vector3>();
            List<int> cliffTris = new List<int>();
            List<Vector2> cliffUvs = new List<Vector2>();
            for (int side = 0; side <= 1; side++)
            {
                int edgeC = side == 0 ? 0 : segX;
                float outward = side == 0 ? -1f : 1f;
                Vector3[,] rows = new Vector3[segZ + 1, 3];
                for (int s = 0; s <= segZ; s++)
                {
                    Vector3 top = grid[s, edgeC];
                    float n1 = Mathf.PerlinNoise(s * 0.55f + 3.3f, side * 1.9f + 8.2f);
                    float n2 = Mathf.PerlinNoise(s * 0.35f + 11.7f, side * 2.3f + 5.5f);
                    float lateralOut = 0.35f + n1 * 0.55f;
                    rows[s, 0] = top;
                    rows[s, 1] = new Vector3(top.x + outward * lateralOut,
                        Mathf.Lerp(top.y, groundY, 0.45f + n2 * 0.15f),
                        top.z + (n1 - 0.5f) * 0.35f);
                    rows[s, 2] = new Vector3(top.x + outward * (lateralOut + 0.60f + n2 * 0.55f),
                        groundY - 0.08f, top.z + (n2 - 0.5f) * 0.60f);
                }
                for (int s = 0; s < segZ; s++)
                {
                    for (int row = 0; row < 2; row++)
                    {
                        Vector3 a = rows[s, row];
                        Vector3 b = rows[s + 1, row];
                        Vector3 c = rows[s + 1, row + 1];
                        Vector3 d = rows[s, row + 1];
                        AddDoubleSidedTriangle(cliffVerts, cliffTris, cliffUvs, a, b, c,
                            new Vector2(s * 0.35f, row * 0.45f), new Vector2((s + 1) * 0.35f, row * 0.45f),
                            new Vector2((s + 1) * 0.35f, (row + 1) * 0.45f));
                        AddDoubleSidedTriangle(cliffVerts, cliffTris, cliffUvs, a, c, d,
                            new Vector2(s * 0.35f, row * 0.45f), new Vector2((s + 1) * 0.35f, (row + 1) * 0.45f),
                            new Vector2(s * 0.35f, (row + 1) * 0.45f));
                    }
                }
            }
            Mesh cliffMesh = new Mesh { name = "GoblinArenaRampCliffMesh" };
            cliffMesh.SetVertices(cliffVerts);
            cliffMesh.SetUVs(0, cliffUvs);
            cliffMesh.SetTriangles(cliffTris, 0);
            cliffMesh.RecalculateNormals();
            cliffMesh.RecalculateBounds();
            GameObject cliffObj = new GameObject("Goblin_Arena_Ramp_Cliffs");
            cliffObj.transform.SetParent(parent, false);
            cliffObj.transform.position = arenaWorldPos;
            cliffObj.AddComponent<MeshFilter>().sharedMesh = cliffMesh;
            cliffObj.AddComponent<MeshRenderer>().sharedMaterial =
                GoblinDesertEnvironment.CreateRampRockMaterial();
            cliffObj.AddComponent<NavMeshModifier>().ignoreFromBuild = true;

            // Sandstone boulders embedded along the ramp flanks.
            if (biome != null && biome.rockPrefabs != null && biome.rockPrefabs.Length > 0)
            {
                System.Random rockRandom = new System.Random(config.seed ^ 0x7A11CE);
                for (int side = 0; side <= 1; side++)
                {
                    int edgeC = side == 0 ? 0 : segX;
                    float outward = side == 0 ? -1f : 1f;
                    for (int s = 1; s < segZ; s += 3)
                    {
                        Vector3 edge = grid[s, edgeC];
                        float offset = 0.70f + (float)rockRandom.NextDouble() * 0.75f;
                        Vector3 local = new Vector3(edge.x + outward * offset, groundY,
                            edge.z + ((float)rockRandom.NextDouble() - 0.5f) * 0.5f);
                        GameObject prefab = biome.rockPrefabs.Length >= 3
                            ? biome.rockPrefabs[1 + rockRandom.Next(2)]
                            : biome.rockPrefabs[rockRandom.Next(biome.rockPrefabs.Length)];
                        if (prefab == null) continue;
                        GameObject rock = Object.Instantiate(prefab, arenaWorldPos + local,
                            Quaternion.Euler(0f, (float)rockRandom.NextDouble() * 360f, 0f), parent);
                        rock.transform.localScale *= Mathf.Lerp(0.78f, 1.18f, (float)rockRandom.NextDouble());
                        rock.name = $"Goblin_Ramp_Rock_{side}_{s}";

                        // Smaller boulders perched along the slope edge to break up the wedge silhouette.
                        Vector3 snapped = grid[s + 1 < segZ ? s + 1 : s, edgeC];
                        Vector3 ledgeLocal = new Vector3(snapped.x + outward * (0.45f + (float)rockRandom.NextDouble() * 0.45f),
                            snapped.y - 0.22f, snapped.z + ((float)rockRandom.NextDouble() - 0.5f) * 0.4f);
                        GameObject smallPrefab = biome.rockPrefabs.Length >= 3
                            ? biome.rockPrefabs[rockRandom.Next(2)]
                            : biome.rockPrefabs[rockRandom.Next(biome.rockPrefabs.Length)];
                        if (smallPrefab != null)
                        {
                            GameObject sideRock = Object.Instantiate(smallPrefab, arenaWorldPos + ledgeLocal,
                                Quaternion.Euler(0f, (float)rockRandom.NextDouble() * 360f, 0f), parent);
                            sideRock.transform.localScale *= Mathf.Lerp(0.70f, 1.12f, (float)rockRandom.NextDouble());
                            sideRock.name = $"Goblin_Ramp_LedgeRock_{side}_{s}";
                        }
                    }
                }
            }
            return floorEdgeZ;
        }

        private static void AddDoubleSidedTriangle(List<Vector3> vertices, List<int> triangles,
            List<Vector2> uvs, Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc)
        {
            int i0 = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            uvs.Add(ua); uvs.Add(ub); uvs.Add(uc);
            triangles.Add(i0); triangles.Add(i0 + 1); triangles.Add(i0 + 2);
            int i1 = vertices.Count;
            vertices.Add(a); vertices.Add(c); vertices.Add(b);
            uvs.Add(ua); uvs.Add(uc); uvs.Add(ub);
            triangles.Add(i1); triangles.Add(i1 + 1); triangles.Add(i1 + 2);
        }

        public static void PlanGoblinVillageLayout(WorldFeatures features, WorldConfig config, int[,] areaMap,
            GoblinBiomeConfig goblinBiome)
        {
            if (features == null || config == null || areaMap == null || goblinBiome == null || !goblinBiome.enabled)
                return;
            VillageData village = features.villages.Find(v => v.areaId == goblinBiome.territoryAreaId);
            if (village == null) return;
            float tileSize = Mathf.Max(0.01f, config.tileSize);
            bool hasArena = goblinBiome.arenaPrefab != null && features.goblinArenaSitePlaced;
            features.goblinHouseCells = BuildGoblinVillagePositions(village, features, config, areaMap,
                goblinBiome, tileSize, hasArena);

            features.goblinBossHouseRadiusTiles = 0f;
            if (goblinBiome.chieftainHouse == null || areaMap == null) return;

            float fitScale = Mathf.Min(1f, tileSize * config.buildingMinDistance / 5.3f);
            float bossScale = fitScale * Mathf.Max(0.1f, goblinBiome.chieftainHouseScaleMultiplier);
            // Flatten enough ground for the full visible footprint of the scaled house.
            float bossRadius = Mathf.Max(1.25f, GetPrefabFootprintRadiusTiles(
                goblinBiome.chieftainHouse, bossScale, tileSize, true));
            if (!FindGoblinBossHouseCell(village, features, config, areaMap, goblinBiome, tileSize,
                    out Vector2Int bossHouseCell))
            {
                // If the strict site search fails, only use a fallback that still keeps the full
                // house footprint clear of the road, arena, outposts, and biome edge.
                float nearest = float.MaxValue;
                bool foundSafeFallback = false;
                float minRoadDistance = config.pathWidth * 0.5f + bossRadius + 0.35f;
                for (int z = 0; z < areaMap.GetLength(1); z++)
                for (int x = 0; x < areaMap.GetLength(0); x++)
                {
                    if (areaMap[x, z] != goblinBiome.territoryAreaId) continue;
                    Vector2 grid = new Vector2(x, z);
                    if (features.DistanceToNearestRoad(grid) < minRoadDistance ||
                        !IsGoblinTerritoryCircleClear(grid, bossRadius + 0.3f, areaMap,
                            goblinBiome.territoryAreaId) ||
                        features.DistanceToGoblinArenaFootprint(x, z) < bossRadius + 2f)
                        continue;

                    bool clearOfOutposts = true;
                    foreach (OutpostData outpost in features.outposts)
                    {
                        if (outpost.areaId == goblinBiome.territoryAreaId &&
                            Vector2.Distance(grid, outpost.position) <
                            config.outpostFenceRadius + bossRadius + 1.8f)
                        {
                            clearOfOutposts = false;
                            break;
                        }
                    }
                    if (!clearOfOutposts) continue;

                    float distance = (grid - (Vector2)village.center).sqrMagnitude;
                    if (distance >= nearest) continue;
                    nearest = distance;
                    bossHouseCell = new Vector2Int(x, z);
                    foundSafeFallback = true;
                }
                if (!foundSafeFallback)
                {
                    Debug.LogWarning("[WorldBuilder] Goblin boss house was skipped because no site can keep its stairs and footprint clear of the path.");
                    return;
                }
                Debug.LogWarning("[WorldBuilder] Strict Goblin boss site search failed; using the nearest road-safe Goblin territory cell.");
            }

            // The dedicated house cell must be first because the first village slot gets the chief house.
            // Remove nearby tent slots so the larger house has room and remains visible.
            List<Vector2Int> bossSafeHouses = new List<Vector2Int> { bossHouseCell };
            float keepAway = bossRadius + features.goblinHouseRadiusTiles + 0.5f;
            foreach (Vector2Int houseCell in features.goblinHouseCells)
            {
                if (houseCell == bossHouseCell || Vector2.Distance(houseCell, bossHouseCell) < keepAway)
                    continue;
                bossSafeHouses.Add(houseCell);
            }
            features.goblinHouseCells = bossSafeHouses;
            features.goblinBossHouseRadiusTiles = bossRadius;
            Debug.Log($"[WorldBuilder] Reserved large Goblin boss house site at grid ({bossHouseCell.x}, {bossHouseCell.y}), footprint radius {bossRadius:F1} tiles.");
        }

        private sealed class GoblinCompoundAnchor
        {
            public Vector2 center;
            public List<Vector2Int> nearbyCells;
        }

        private static List<Vector2Int> BuildGoblinVillagePositions(VillageData village, WorldFeatures features,
            WorldConfig config, int[,] areaMap, GoblinBiomeConfig goblinBiome, float tileSize, bool hasArena)
        {
            float fitScale = Mathf.Min(1f, tileSize * config.buildingMinDistance / 5.3f);
            float maxScale = fitScale * (1f + goblinBiome.scaleVariation) * goblinBiome.buildingScaleMultiplier;
            float houseRadiusTiles = 0f;
            if (goblinBiome.villageTents != null)
            {
                foreach (GameObject tent in goblinBiome.villageTents)
                {
                    if (tent == null) continue;
                    houseRadiusTiles = Mathf.Max(houseRadiusTiles,
                        GetPrefabFootprintRadiusTiles(tent, maxScale, tileSize, true));
                }
            }
            if (houseRadiusTiles <= 0f)
                houseRadiusTiles = 2.3f;
            features.goblinHouseRadiusTiles = houseRadiusTiles;

            int desired = Mathf.Max(1, goblinBiome.villageHouseCount > 0
                ? goblinBiome.villageHouseCount
                : config.buildingsPerVillage);
            float roadClearance = config.pathWidth * 0.5f + houseRadiusTiles;
            float roadFrontMax = roadClearance + 1.5f;
            int territoryId = goblinBiome.territoryAreaId;
            int mapWidth = areaMap.GetLength(0);
            int mapHeight = areaMap.GetLength(1);

            List<Vector2Int> validCells = new List<Vector2Int>();
            for (int z = 2; z < mapHeight - 2; z++)
            {
                for (int x = 2; x < mapWidth - 2; x++)
                {
                    if (areaMap[x, z] != territoryId) continue;
                    Vector2Int cell = new Vector2Int(x, z);
                    float roadDist = features.DistanceToNearestRoad(new Vector2(x, z));
                    if (roadDist <= roadClearance || roadDist > roadFrontMax) continue;
                    if (!IsGoblinHouseSiteValid(cell, features, config, areaMap, territoryId, houseRadiusTiles))
                        continue;
                    validCells.Add(cell);
                }
            }

            float estRadius = GoblinCompoundHouseRadius + houseRadiusTiles + GoblinCompoundFenceMargin;
            float clusterR2 = GoblinCompoundHouseRadius * GoblinCompoundHouseRadius;
            List<GoblinCompoundAnchor> anchors = new List<GoblinCompoundAnchor>();
            List<Vector2> anchorCenters = new List<Vector2>();
            foreach (Vector2 sample in CollectGoblinRoadSamples(features, areaMap, territoryId))
            {
                Vector2Int sampleCell = Vector2Int.RoundToInt(sample);
                if (sampleCell.x < 2 || sampleCell.y < 2 || sampleCell.x >= mapWidth - 2 ||
                    sampleCell.y >= mapHeight - 2 || areaMap[sampleCell.x, sampleCell.y] != territoryId)
                    continue;
                bool duplicate = false;
                foreach (Vector2 other in anchorCenters)
                {
                    if ((other - sample).sqrMagnitude < 1.0f)
                    {
                        duplicate = true;
                        break;
                    }
                }
                if (duplicate) continue;
                if (!IsGoblinCompoundAnchorValid(sample, estRadius, features, config, areaMap, territoryId))
                    continue;
                List<Vector2Int> nearby = new List<Vector2Int>();
                foreach (Vector2Int cell in validCells)
                {
                    float dx = cell.x - sample.x;
                    float dz = cell.y - sample.y;
                    if (dx * dx + dz * dz <= clusterR2)
                        nearby.Add(cell);
                }
                if (nearby.Count < GoblinMinHousesPerCompound) continue;
                anchors.Add(new GoblinCompoundAnchor { center = sample, nearbyCells = nearby });
                anchorCenters.Add(sample);
            }
            int totalAnchors = anchors.Count;

            List<Vector2Int> houses = new List<Vector2Int>();
            List<Vector2Int> placed = new List<Vector2Int>();
            List<GoblinFenceCompound> compounds = new List<GoblinFenceCompound>();
            int maxCompounds = Mathf.CeilToInt(desired / (float)GoblinMinHousesPerCompound);
            while (placed.Count < desired && compounds.Count < maxCompounds && anchors.Count > 0)
            {
                int bestIndex = -1;
                float bestScore = float.MinValue;
                for (int i = 0; i < anchors.Count; i++)
                {
                    GoblinCompoundAnchor anchor = anchors[i];
                    if (IsTooCloseToGoblinCompounds(anchor.center, estRadius, compounds)) continue;
                    int available = 0;
                    foreach (Vector2Int cell in anchor.nearbyCells)
                        if (!placed.Contains(cell)) available++;
                    if (available < GoblinMinHousesPerCompound) continue;
                    float score;
                    if (compounds.Count == 0)
                    {
                        score = -Vector2.Distance(anchor.center, village.center);
                    }
                    else
                    {
                        float minDist = float.MaxValue;
                        foreach (GoblinFenceCompound c in compounds)
                            minDist = Mathf.Min(minDist, Vector2.Distance(anchor.center, c.center));
                        score = minDist + Vector2.Distance(anchor.center, village.center) * 0.05f
                            + Hash01(Vector2Int.RoundToInt(anchor.center), config.seed) * 0.5f;
                    }
                    if (bestIndex < 0 || score > bestScore)
                    {
                        bestIndex = i;
                        bestScore = score;
                    }
                }
                if (bestIndex < 0) break;

                GoblinCompoundAnchor selected = anchors[bestIndex];
                anchors.RemoveAt(bestIndex);
                int need = Mathf.Min(GoblinHousesPerCompound, desired - placed.Count);
                List<Vector2Int> chosen = SelectGoblinCompoundHouses(selected, placed, need,
                    config, clusterR2);
                if (chosen.Count < GoblinMinHousesPerCompound) continue;

                float maxDist = 0f;
                foreach (Vector2Int cell in chosen)
                {
                    float dx = cell.x - selected.center.x;
                    float dz = cell.y - selected.center.y;
                    maxDist = Mathf.Max(maxDist, Mathf.Sqrt(dx * dx + dz * dz));
                }
                GoblinFenceCompound compound = new GoblinFenceCompound
                {
                    center = selected.center,
                    radiusTiles = maxDist + houseRadiusTiles + GoblinCompoundFenceMargin,
                    houseCells = new List<Vector2Int>(chosen)
                };
                compounds.Add(compound);
                placed.AddRange(chosen);
                houses.AddRange(chosen);
            }

            features.goblinFenceCompounds = compounds;
            features.goblinHouseCells = houses;
            foreach (GoblinFenceCompound compound in compounds)
            {
                int r = Mathf.CeilToInt(compound.radiusTiles + 1.2f);
                int cx = Mathf.RoundToInt(compound.center.x);
                int cz = Mathf.RoundToInt(compound.center.y);
                int r2 = r * r;
                for (int dz = -r; dz <= r; dz++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (dx * dx + dz * dz > r2) continue;
                        int x = cx + dx;
                        int z = cz + dz;
                        if (x < 0 || z < 0 || x >= mapWidth || z >= mapHeight) continue;
                        if (areaMap[x, z] != territoryId) continue;
                        features.blockedForestSpawnCells.Add(new Vector2Int(x, z));
                    }
                }
            }

            float maxSpread = 0f;
            foreach (Vector2Int cell in houses)
                maxSpread = Mathf.Max(maxSpread, Vector2.Distance(cell, village.center));
            Debug.Log($"[WorldBuilder] Goblin settlement: houses={houses.Count}/{desired} compounds={compounds.Count} radiusTiles={houseRadiusTiles:F2} maxSpreadTiles={maxSpread:F1} roadCells={validCells.Count} anchors={totalAnchors}");
            return houses;
        }

        private static List<Vector2> CollectGoblinRoadSamples(WorldFeatures features, int[,] areaMap, int territoryId)
        {
            List<Vector2> samples = new List<Vector2>();
            int mapWidth = areaMap.GetLength(0);
            int mapHeight = areaMap.GetLength(1);
            for (int r = 0; r < features.roadPolylines.Count; r++)
            {
                List<Vector2> polyline = features.roadPolylines[r];
                for (int i = 0; i < polyline.Count - 1; i++)
                {
                    Vector2 a = polyline[i];
                    Vector2 b = polyline[i + 1];
                    float len = Vector2.Distance(a, b);
                    int steps = Mathf.Max(1, Mathf.CeilToInt(len));
                    for (int s = 0; s < steps; s++)
                    {
                        Vector2 p = Vector2.Lerp(a, b, (s + 0.5f) / steps);
                        int cx = Mathf.RoundToInt(p.x);
                        int cz = Mathf.RoundToInt(p.y);
                        if (cx < 2 || cz < 2 || cx >= mapWidth - 2 || cz >= mapHeight - 2) continue;
                        if (areaMap[cx, cz] != territoryId) continue;
                        samples.Add(p);
                    }
                }
            }
            return samples;
        }

        private static bool IsGoblinHouseSiteValid(Vector2Int cell, WorldFeatures features, WorldConfig config,
            int[,] areaMap, int territoryId, float houseRadiusTiles)
        {
            int mapWidth = areaMap.GetLength(0);
            int mapHeight = areaMap.GetLength(1);
            if (cell.x < 2 || cell.y < 2 || cell.x >= mapWidth - 2 || cell.y >= mapHeight - 2)
                return false;
            Vector2 grid = new Vector2(cell.x, cell.y);
            if (!IsGoblinTerritoryCircleClear(grid, houseRadiusTiles + 0.3f, areaMap, territoryId))
                return false;
            float pathCellClearance = Mathf.Max(1.25f, houseRadiusTiles - 0.85f);
            if (!CircleClearOfPathCells(cell.x, cell.y, pathCellClearance, features))
                return false;
            if (features.DistanceToGoblinArenaFootprint(cell.x, cell.y) < houseRadiusTiles + 2.0f)
                return false;
            foreach (OutpostData outpost in features.outposts)
            {
                if (outpost.areaId != territoryId) continue;
                if (Vector2.Distance(grid, outpost.position) <
                    config.outpostFenceRadius + houseRadiusTiles + 1.8f)
                    return false;
            }
            return true;
        }

        private static bool IsGoblinTerritoryCircleClear(Vector2 point, float radius, int[,] areaMap,
            int territoryId)
        {
            int mapWidth = areaMap.GetLength(0);
            int mapHeight = areaMap.GetLength(1);
            int cx = Mathf.RoundToInt(point.x);
            int cz = Mathf.RoundToInt(point.y);
            if (cx < 0 || cz < 0 || cx >= mapWidth || cz >= mapHeight) return false;
            if (areaMap[cx, cz] != territoryId) return false;
            const int samples = 20;
            for (int i = 0; i < samples; i++)
            {
                float angle = i * Mathf.PI * 2f / samples;
                int x = Mathf.RoundToInt(point.x + Mathf.Cos(angle) * radius);
                int z = Mathf.RoundToInt(point.y + Mathf.Sin(angle) * radius);
                if (x < 0 || z < 0 || x >= mapWidth || z >= mapHeight) return false;
                if (areaMap[x, z] != territoryId) return false;
            }
            return true;
        }

        private static bool IsGoblinCompoundAnchorValid(Vector2 center, float radius, WorldFeatures features,
            WorldConfig config, int[,] areaMap, int territoryId)
        {
            if (!IsGoblinTerritoryCircleClear(center, radius + 0.4f, areaMap, territoryId))
                return false;
            if (features.DistanceToGoblinArenaFootprint(center.x, center.y) < radius + 1.0f)
                return false;
            foreach (OutpostData outpost in features.outposts)
            {
                if (outpost.areaId != territoryId) continue;
                if (Vector2.Distance(center, outpost.position) <
                    radius + config.outpostFenceRadius + 1.0f)
                    return false;
            }
            return true;
        }

        private static bool IsTooCloseToGoblinCompounds(Vector2 center, float radius,
            List<GoblinFenceCompound> compounds)
        {
            foreach (GoblinFenceCompound compound in compounds)
            {
                if (Vector2.Distance(center, compound.center) <
                    compound.radiusTiles + radius + 0.8f)
                    return true;
            }
            return false;
        }

        private static List<Vector2Int> SelectGoblinCompoundHouses(GoblinCompoundAnchor anchor,
            List<Vector2Int> placed, int need, WorldConfig config, float clusterR2)
        {
            List<Vector2Int> best = new List<Vector2Int>();
            foreach (Vector2Int seed in anchor.nearbyCells)
            {
                if (placed.Contains(seed)) continue;
                float sx = seed.x - anchor.center.x;
                float sz = seed.y - anchor.center.y;
                if (sx * sx + sz * sz > clusterR2) continue;
                if (!IsSpacingClear(seed, placed, config.buildingMinDistance)) continue;
                List<Vector2Int> chosen = new List<Vector2Int> { seed };
                while (chosen.Count < need)
                {
                    Vector2Int pick = default;
                    float bestScore = float.MinValue;
                    bool found = false;
                    foreach (Vector2Int cell in anchor.nearbyCells)
                    {
                        if (placed.Contains(cell) || chosen.Contains(cell)) continue;
                        float dx = cell.x - anchor.center.x;
                        float dz = cell.y - anchor.center.y;
                        if (dx * dx + dz * dz > clusterR2) continue;
                        if (!IsSpacingClear(cell, placed, config.buildingMinDistance)) continue;
                        if (!IsSpacingClear(cell, chosen, config.buildingMinDistance)) continue;
                        float minSq = float.MaxValue;
                        foreach (Vector2Int other in chosen)
                        {
                            float ox = cell.x - other.x;
                            float oz = cell.y - other.y;
                            float d = ox * ox + oz * oz;
                            if (d < minSq) minSq = d;
                        }
                        float score = minSq + Hash01(cell, config.seed) * 0.2f;
                        if (!found || score > bestScore)
                        {
                            found = true;
                            bestScore = score;
                            pick = cell;
                        }
                    }
                    if (!found) break;
                    chosen.Add(pick);
                }
                if (chosen.Count > best.Count)
                    best = new List<Vector2Int>(chosen);
                if (best.Count >= need) break;
            }
            return best;
        }

        private static bool IsSpacingClear(Vector2Int cell, List<Vector2Int> others, float minDistance)
        {
            foreach (Vector2Int other in others)
                if (Vector2.Distance(cell, other) < minDistance)
                    return false;
            return true;
        }

        private static float Hash01(Vector2Int cell, int seed)
        {
            unchecked
            {
                int h = cell.x * 374761393 + cell.y * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0x7fffffff) / 2147483647f;
            }
        }

        private static bool CircleClearOfPathCells(int cx, int cz, float radiusTiles, WorldFeatures features)
        {
            int r = Mathf.CeilToInt(radiusTiles);
            float r2 = radiusTiles * radiusTiles;
            for (int dz = -r; dz <= r; dz++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    if (dx * dx + dz * dz > r2) continue;
                    if (features.pathCells.Contains(new Vector2Int(cx + dx, cz + dz)))
                        return false;
                }
            }
            return true;
        }

        private static float GetFootprintHeightRange(float[,] heightmap, int cx, int cz, float radiusTiles)
        {
            int width = heightmap.GetLength(0);
            int height = heightmap.GetLength(1);
            int r = Mathf.CeilToInt(radiusTiles);
            float r2 = radiusTiles * radiusTiles;
            float min = float.MaxValue;
            float max = float.MinValue;
            for (int dz = -r; dz <= r; dz++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    if (dx * dx + dz * dz > r2) continue;
                    int x = cx + dx;
                    int z = cz + dz;
                    if (x < 0 || z < 0 || x >= width || z >= height) continue;
                    float h = heightmap[x, z];
                    if (h < min) min = h;
                    if (h > max) max = h;
                }
            }
            return max >= min ? max - min : 0f;
        }

        private static float GetPrefabFootprintRadiusTiles(GameObject prefab, float scale, float tileSize, bool halfDiagonal)
        {
            Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                return 0f;
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            Vector3 extents = bounds.extents;
            float radius = halfDiagonal
                ? Mathf.Sqrt(extents.x * extents.x + extents.z * extents.z)
                : Mathf.Max(extents.x, extents.z);
            return radius * scale / Mathf.Max(0.01f, tileSize);
        }

        private static void PlaceGoblinOutpostWalls(OutpostData outpost, Vector3 centerWorld, float tileSize,
            GoblinBiomeConfig goblinBiome, Transform parent)
        {
            if (goblinBiome.outpostWallPrefab == null)
                return;

            float radius = Mathf.Max(0.5f, goblinBiome.outpostWallRadius) * tileSize;
            Vector2 dir = outpost.entranceDirection;
            if (dir.sqrMagnitude < 0.0001f)
                dir = Vector2.down;
            dir.Normalize();

            int openSide;
            if (Mathf.Abs(dir.x) >= Mathf.Abs(dir.y))
                openSide = dir.x >= 0f ? 0 : 1; // 0: +X, 1: -X
            else
                openSide = dir.y >= 0f ? 2 : 3; // 2: +Z, 3: -Z

            for (int side = 0; side < 4; side++)
            {
                if (side == openSide)
                    continue;
                Vector3 offset = side == 0 ? new Vector3(radius, 0f, 0f) :
                    side == 1 ? new Vector3(-radius, 0f, 0f) :
                    side == 2 ? new Vector3(0f, 0f, radius) :
                    new Vector3(0f, 0f, -radius);
                Vector3 pos = centerWorld + offset;
                Quaternion rot = (side == 0 || side == 1) ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
                GameObject wall = Object.Instantiate(goblinBiome.outpostWallPrefab, pos, rot, parent);
                Bounds wallBounds = GetRendererBounds(wall);
                float wallWidth = Mathf.Max(wallBounds.size.x, wallBounds.size.z);
                if (wallWidth > 0.001f)
                    wall.transform.localScale *= tileSize * 2f / wallWidth;
                wall.name = $"Goblin_Outpost_Wall_{side + 1}";
            }
        }

        private static Bounds GetRendererBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return new Bounds(root.transform.position, Vector3.zero);
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        private static bool OverlapsInXZ(Bounds a, Bounds b, float margin)
        {
            return a.min.x < b.max.x + margin && a.max.x > b.min.x - margin &&
                   a.min.z < b.max.z + margin && a.max.z > b.min.z - margin;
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
