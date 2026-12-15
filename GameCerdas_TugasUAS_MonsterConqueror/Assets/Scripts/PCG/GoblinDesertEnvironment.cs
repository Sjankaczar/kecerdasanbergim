using System.Collections.Generic;
using UnityEngine;

namespace MonsterConqueror.PCG
{
    public static class GoblinDesertEnvironment
    {
        private static Texture2D cachedDirtTexture;
        private static Color cachedDirtColor;

        public static Material CreateRampDirtMaterial(Color baseColor)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) return null;
            Material material = new Material(shader) { name = "Runtime_GoblinArena_Ramp_Dirt" };
            Texture2D texture = GetDirtTexture(baseColor);
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
            material.color = Color.white;
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.05f);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
            return material;
        }

        public static Material CreateRampRockMaterial()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) return null;
            Material material = new Material(shader) { name = "Runtime_GoblinArena_Ramp_Rock" };
            Color rock = new Color(0.46f, 0.36f, 0.27f, 1f);
            Texture2D texture = GetDirtTexture(rock, true);
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
            material.color = Color.white;
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.06f);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
            return material;
        }

        private static Texture2D GetDirtTexture(Color baseColor, bool rocky = false)
        {
            if (cachedDirtTexture != null && !rocky && cachedDirtColor == baseColor)
                return cachedDirtTexture;
            const int size = 256;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = rocky ? "GoblinRampRockTexture" : "GoblinRampDirtTexture",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float macro = Mathf.PerlinNoise(u * 4.2f + 13.1f, v * 4.2f + 7.7f);
                    float grain = Mathf.PerlinNoise(u * 18f + 3.4f, v * 18f + 9.6f);
                    float ridgeA = Mathf.Abs(Mathf.PerlinNoise(u * 7f + 2.1f, v * 7f + 4.4f) * 2f - 1f);
                    float cracks = Mathf.SmoothStep(0.10f, 0.02f, ridgeA);
                    float shade = rocky
                        ? 0.72f + macro * 0.30f + grain * 0.14f - cracks * 0.12f
                        : 0.84f + macro * 0.18f + grain * 0.10f - cracks * 0.10f;
                    Color c = baseColor * shade;
                    if (rocky) c = Color.Lerp(c, new Color(0.34f, 0.27f, 0.20f, 1f), cracks * 0.35f);
                    else c = Color.Lerp(c, new Color(0.38f, 0.30f, 0.21f, 1f), cracks * 0.22f);
                    c.a = 1f;
                    pixels[y * size + x] = c;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, false);
            if (!rocky)
            {
                cachedDirtTexture = texture;
                cachedDirtColor = baseColor;
            }
            return texture;
        }

        public static void DecorateGoblinVillage(WorldFeatures features, VillageData village,
            List<Vector2Int> houseCells, float[,] heightmap, WorldConfig config,
            GoblinBiomeConfig biome, int[,] areaMap, Transform parent, System.Random random)
        {
            if (features == null || village == null || houseCells == null || heightmap == null ||
                config == null || biome == null || parent == null)
                return;

            Transform root = new GameObject("Goblin_Village_Decor").transform;
            root.SetParent(parent, false);
            float tile = Mathf.Max(0.01f, config.tileSize);
            Vector2 center = village.center;
            float baseAngle = DeterministicAngle(village, config.seed);
            List<Vector2> fenceSpots = new List<Vector2>();
            List<Vector2> decorSpots = new List<Vector2>();

            // Central campfire / bonfire on a free spot near the village plaza.
            if (biome.campfirePrefab != null)
            {
                for (int i = 0; i < 90; i++)
                {
                    float radius = 0.7f + (i % 18) * 0.16f;
                    float angle = baseAngle + i * 2.39996f;
                    Vector2 pos = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                    Vector2Int cell = Vector2Int.RoundToInt(pos);
                    if (!IsDecorCellValid(cell, areaMap, features, village, config, biome, houseCells,
                            2.35f, 1.15f, 1.4f))
                        continue;
                    Vector3 world = new Vector3(cell.x * tile,
                        HeightmapGenerator.GetInterpolatedHeight(heightmap, cell.x, cell.y),
                        cell.y * tile);
                    GameObject fire = Object.Instantiate(biome.campfirePrefab, world,
                        Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f), root);
                    fire.transform.localScale *= 1.25f;
                    fire.name = "Goblin_Campfire";
                    decorSpots.Add(new Vector2(cell.x, cell.y));
                    break;
                }
            }

            // Banners flanking the village center.
            if (biome.bannerPrefab != null)
            {
                int placedBanners = 0;
                for (int i = 0; i < 48 && placedBanners < 2; i++)
                {
                    float radius = 2.6f + (i % 8) * 0.35f;
                    float angle = baseAngle + 1.1f + i * 2.39996f;
                    Vector2 pos = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                    Vector2Int cell = Vector2Int.RoundToInt(pos);
                    if (!IsDecorCellValid(cell, areaMap, features, village, config, biome, houseCells,
                            2.05f, 0.9f, 1.2f))
                        continue;
                    Vector3 world = new Vector3(cell.x * tile,
                        HeightmapGenerator.GetInterpolatedHeight(heightmap, cell.x, cell.y),
                        cell.y * tile);
                    GameObject banner = Object.Instantiate(biome.bannerPrefab, world,
                        Quaternion.Euler(0f, angle * Mathf.Rad2Deg + 90f, 0f), root);
                    banner.transform.localScale *= 1.05f;
                    banner.name = $"Goblin_Banner_{placedBanners + 1}";
                    decorSpots.Add(new Vector2(cell.x, cell.y));
                    placedBanners++;
                }
            }

            // One watchtower near the edge of the village.
            if (biome.watchtowerPrefab != null)
            {
                bool placedTower = false;
                for (int ring = 0; ring < 4 && !placedTower; ring++)
                {
                    float radius = Mathf.Max(4f, village.radius - 1.2f - ring * 0.9f);
                    for (int k = 0; k < 20 && !placedTower; k++)
                    {
                        float angle = baseAngle + 0.7f + k * Mathf.PI * 2f / 20f;
                        Vector2 pos = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                        Vector2Int cell = Vector2Int.RoundToInt(pos);
                        if (!IsDecorCellValid(cell, areaMap, features, village, config, biome, houseCells,
                                2.75f, 2.1f, 3.4f))
                            continue;
                        if (LocalSlope(heightmap, cell) > 0.9f)
                            continue;
                        if (NearOutpost(pos, features, biome.territoryAreaId, config.outpostFenceRadius + 1.5f))
                            continue;
                        Vector3 world = new Vector3(cell.x * tile,
                            HeightmapGenerator.GetInterpolatedHeight(heightmap, cell.x, cell.y),
                            cell.y * tile);
                        Vector2 toward = center - pos;
                        float yaw = Mathf.Atan2(toward.x, toward.y) * Mathf.Rad2Deg;
                        GameObject tower = Object.Instantiate(biome.watchtowerPrefab, world,
                            Quaternion.Euler(0f, yaw, 0f), root);
                        tower.transform.localScale *= 0.86f;
                        tower.name = "Goblin_Watchtower";
                        decorSpots.Add(new Vector2(cell.x, cell.y));
                        placedTower = true;
                    }
                }
            }

            // Circular fences around settlement compounds, each enclosing several houses.
            if (biome.villageFencePrefab != null && features.goblinFenceCompounds != null &&
                features.goblinFenceCompounds.Count > 0)
            {
                Bounds fencePrefabBounds = GetRendererBounds(biome.villageFencePrefab);
                bool fenceAlongX = fencePrefabBounds.size.x >= fencePrefabBounds.size.z;
                float fenceBaseLength = Mathf.Max(0.01f,
                    Mathf.Max(fencePrefabBounds.size.x, fencePrefabBounds.size.z));
                float houseRadiusTiles = Mathf.Max(1.5f, features.goblinHouseRadiusTiles);
                for (int ci = 0; ci < features.goblinFenceCompounds.Count; ci++)
                {
                    GoblinFenceCompound compound = features.goblinFenceCompounds[ci];
                    float radius = Mathf.Max(3f, compound.radiusTiles);
                    float circumference = 2f * Mathf.PI * radius;
                    int segments = Mathf.Max(10, Mathf.RoundToInt(circumference / 2.35f));
                    float startAngle = (ci % 2 == 0) ? 0f : Mathf.PI / segments;
                    float gateRadius = config.pathWidth * 0.5f + 0.85f;
                    for (int s = 0; s < segments; s++)
                    {
                        float angle = startAngle + (s + 0.5f) * Mathf.PI * 2f / segments;
                        Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                        Vector2 pos = compound.center + dir * radius;
                        float arcHalf = radius * Mathf.PI / segments;
                        Vector2 tangent = new Vector2(-dir.y, dir.x);
                        if (features.IsPointOnRoad(pos, gateRadius) ||
                            features.IsPointOnRoad(pos - tangent * arcHalf, gateRadius * 0.85f) ||
                            features.IsPointOnRoad(pos + tangent * arcHalf, gateRadius * 0.85f))
                            continue;
                        Vector2Int cell = Vector2Int.RoundToInt(pos);
                        if (!IsCompoundFenceSpotValid(cell, pos, features, areaMap, config, biome,
                                houseRadiusTiles, fenceSpots, decorSpots))
                            continue;
                        float targetMeters = 2f * radius * Mathf.Sin(Mathf.PI / segments) * tile;
                        Vector3 world = new Vector3(pos.x * tile,
                            HeightmapGenerator.GetInterpolatedHeight(heightmap, pos.x, pos.y),
                            pos.y * tile);
                        float angleDeg = angle * Mathf.Rad2Deg;
                        float yaw = fenceAlongX ? -(angleDeg + 90f) : -angleDeg;
                        GameObject fence = Object.Instantiate(biome.villageFencePrefab, world,
                            Quaternion.Euler(0f, yaw, 0f), root);
                        Vector3 scale = fence.transform.localScale;
                        float factor = targetMeters / fenceBaseLength;
                        if (fenceAlongX) scale.x *= factor; else scale.z *= factor;
                        fence.transform.localScale = scale;
                        fence.name = $"Goblin_Compound_Fence_{ci + 1}_{s + 1}";
                        AddMeshColliders(fence);
                        fenceSpots.Add(pos);
                    }
                }
            }
        }

        private static bool IsDecorCellValid(Vector2Int cell, int[,] areaMap, WorldFeatures features,
            VillageData village, WorldConfig config, GoblinBiomeConfig biome, List<Vector2Int> houseCells,
            float houseClearance, float roadClearance, float arenaClearance)
        {
            if (cell.x < 2 || cell.y < 2) return false;
            if (areaMap != null)
            {
                if (cell.x >= areaMap.GetLength(0) || cell.y >= areaMap.GetLength(1)) return false;
                if (areaMap[cell.x, cell.y] != biome.territoryAreaId) return false;
            }
            Vector2 grid = new Vector2(cell.x, cell.y);
            if (VeryCloseToHouses(grid, houseCells, houseClearance)) return false;
            if (features.IsPointOnRoad(grid, config.pathWidth * 0.5f + roadClearance)) return false;
            if (!CircleClearOfPathCells(cell.x, cell.y, Mathf.Max(0.9f, roadClearance), features)) return false;
            if (features.DistanceToGoblinArenaFootprint(cell.x, cell.y) < arenaClearance) return false;
            if (NearGoblinCompoundFence(grid, features, 1.5f)) return false;
            return true;
        }

        private static bool IsCompoundFenceSpotValid(Vector2Int cell, Vector2 pos, WorldFeatures features,
            int[,] areaMap, WorldConfig config, GoblinBiomeConfig biome, float houseRadiusTiles,
            List<Vector2> fenceSpots, List<Vector2> decorSpots)
        {
            if (cell.x < 2 || cell.y < 2) return false;
            if (areaMap != null)
            {
                if (cell.x >= areaMap.GetLength(0) || cell.y >= areaMap.GetLength(1)) return false;
                if (areaMap[cell.x, cell.y] != biome.territoryAreaId) return false;
            }
            if (features.IsPointOnRoad(pos, config.pathWidth * 0.5f + 0.6f)) return false;
            if (features.DistanceToGoblinArenaFootprint(pos.x, pos.y) < 1.6f) return false;
            foreach (Vector2Int house in features.goblinHouseCells)
                if (Vector2.Distance(pos, house) < houseRadiusTiles + 0.45f)
                    return false;
            foreach (Vector2 other in fenceSpots)
                if (Vector2.Distance(pos, other) < 0.8f)
                    return false;
            foreach (Vector2 decor in decorSpots)
                if (Vector2.Distance(pos, decor) < 1.8f)
                    return false;
            if (NearOutpost(pos, features, biome.territoryAreaId, config.outpostFenceRadius + 0.8f))
                return false;
            return true;
        }

        private static bool NearGoblinCompoundFence(Vector2 point, WorldFeatures features, float clearance)
        {
            if (features == null || features.goblinFenceCompounds == null) return false;
            foreach (GoblinFenceCompound compound in features.goblinFenceCompounds)
            {
                float dist = Vector2.Distance(point, compound.center);
                if (Mathf.Abs(dist - compound.radiusTiles) < clearance)
                    return true;
            }
            return false;
        }

        private static bool IsInsideGoblinCompound(Vector2 point, WorldFeatures features, float extra)
        {
            if (features == null || features.goblinFenceCompounds == null) return false;
            foreach (GoblinFenceCompound compound in features.goblinFenceCompounds)
            {
                if (Vector2.Distance(point, compound.center) < compound.radiusTiles + extra)
                    return true;
            }
            return false;
        }

        public static void DecorateGoblinArena(GameObject arena, Vector3 arenaWorldPos, float floorWorldY,
            float floorEdgeZ, Bounds arenaBounds, WorldConfig config, GoblinBiomeConfig biome,
            WorldFeatures features, Transform parent, System.Random random)
        {
            if (biome == null || parent == null) return;
            Transform root = new GameObject("Goblin_Arena_Decor").transform;
            root.SetParent(parent, false);
            float tile = Mathf.Max(0.01f, config.tileSize);

            // Sandstone cliff / boulder ring hugging the arena base (skip ramp corridor).
            if ((biome.cliffPrefabs != null && biome.cliffPrefabs.Length > 0) ||
                (biome.rockPrefabs != null && biome.rockPrefabs.Length > 0))
            {
                float minX = arenaBounds.min.x - 1.1f;
                float maxX = arenaBounds.max.x + 1.1f;
                float minZ = arenaBounds.min.z - 1.1f;
                float maxZ = arenaBounds.max.z + 1.1f;
                List<Vector3> perimeter = new List<Vector3>();
                float step = 4.2f;
                for (float x = minX; x <= maxX; x += step)
                {
                    perimeter.Add(new Vector3(x, 0f, minZ));
                    perimeter.Add(new Vector3(x, 0f, maxZ));
                }
                for (float z = minZ + step; z <= maxZ - step; z += step)
                {
                    perimeter.Add(new Vector3(minX, 0f, z));
                    perimeter.Add(new Vector3(maxX, 0f, z));
                }
                int index = 0;
                foreach (Vector3 p in perimeter)
                {
                    Vector3 local = p - new Vector3(arenaWorldPos.x, 0f, arenaWorldPos.z);
                    if (Mathf.Abs(local.x) < 4.2f && local.z > floorEdgeZ - 2.2f)
                        continue;
                    bool useCliff = (index % 3 != 0) && biome.cliffPrefabs != null && biome.cliffPrefabs.Length > 0;
                    GameObject[] source = useCliff ? biome.cliffPrefabs : biome.rockPrefabs;
                    if (source == null || source.Length == 0) continue;
                    GameObject prefab = source[random.Next(source.Length)];
                    if (prefab == null) continue;
                    Vector3 world = new Vector3(p.x,
                        arenaWorldPos.y - (useCliff ? 0.25f : 0.12f), p.z);
                    GameObject prop = Object.Instantiate(prefab, world,
                        Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f), root);
                    float scale = useCliff
                        ? Mathf.Lerp(0.72f, 1.08f, (float)random.NextDouble())
                        : Mathf.Lerp(0.95f, 1.45f, (float)random.NextDouble());
                    prop.transform.localScale *= scale;
                    prop.name = useCliff ? $"Goblin_Arena_Cliff_{index}" : $"Goblin_Arena_Rock_{index}";
                    index++;
                }
            }

            float rampWidth = 6f;
            float rampRun = 10f;
            // Banners at the foot of the ramp.
            if (biome.bannerPrefab != null)
            {
                float zFoot = floorEdgeZ + rampRun - 0.8f;
                float sideOffset = rampWidth * 0.5f + 1.6f;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 world = arenaWorldPos + new Vector3(side * sideOffset, 0.01f, zFoot);
                    GameObject banner = Object.Instantiate(biome.bannerPrefab, world,
                        Quaternion.Euler(0f, side > 0 ? 200f : -20f, 0f), root);
                    banner.transform.localScale *= 1.1f;
                    banner.name = side < 0 ? "Goblin_Arena_Banner_L" : "Goblin_Arena_Banner_R";
                }
            }

            // Braziers near the arena entrance on the plateau floor.
            if (biome.brazierPrefab != null)
            {
                Physics.SyncTransforms();
                float rayStartY = arenaBounds.max.y + 2f;
                float rayLength = arenaBounds.size.y + 4f;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 origin = new Vector3(arenaWorldPos.x + side * 3.6f, rayStartY,
                        arenaWorldPos.z + floorEdgeZ - 1.0f);
                    if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, rayLength, ~0,
                            QueryTriggerInteraction.Ignore))
                        continue;
                    if (hit.collider == null || !hit.collider.transform.IsChildOf(arena.transform))
                        continue;
                    if (hit.point.y < floorWorldY - 0.5f)
                        continue;
                    Vector3 world = hit.point + new Vector3(0f, 0.02f, 0f);
                    GameObject brazier = Object.Instantiate(biome.brazierPrefab, world, Quaternion.identity, root);
                    brazier.transform.localScale *= 0.9f;
                    brazier.name = side < 0 ? "Goblin_Arena_Brazier_L" : "Goblin_Arena_Brazier_R";
                }
            }
        }

        public static void PlaceDesertScatter(WorldFeatures features, int[,] areaMap, float[,] heightmap,
            WorldConfig config, GoblinBiomeConfig biome, int seed, Transform parent)
        {
            if (features == null || areaMap == null || heightmap == null || config == null ||
                biome == null || parent == null || !biome.enabled)
                return;
            if (!HasAnyScatterPrefab(biome)) return;

            Transform root = new GameObject("Goblin_Desert_Details").transform;
            root.SetParent(parent, false);
            float tile = Mathf.Max(0.01f, config.tileSize);
            System.Random random = new System.Random(seed ^ 0x6D2B79F5);
            List<Vector2Int> territoryCells = new List<Vector2Int>();
            for (int z = 2; z < areaMap.GetLength(1) - 2; z++)
                for (int x = 2; x < areaMap.GetLength(0) - 2; x++)
                    if (areaMap[x, z] == biome.territoryAreaId)
                        territoryCells.Add(new Vector2Int(x, z));
            if (territoryCells.Count == 0) return;

            List<ScatterOccupant> occupied = new List<ScatterOccupant>();
            int areaCells = territoryCells.Count;
            int total = 0;

            // Cliffs / mesas, biased toward the edges of the goblin territory.
            total += ScatterCategory(root, 0, "Goblin_Desert_Cliffs", territoryCells, biome.cliffPrefabs,
                Mathf.Clamp(Mathf.CeilToInt(areaCells / 190f), 5, 26), biome.cliffSpacing / tile,
                2.7f, 3.2f, 1.0f, 1.3f, random, occupied, features, areaMap, heightmap,
                config, biome, tile, true, 2.4f);

            // Boulders and rocks.
            total += ScatterCategory(root, 1, "Goblin_Desert_Rocks", territoryCells, biome.rockPrefabs,
                Mathf.Clamp(Mathf.CeilToInt(areaCells / 48f), 25, 95), biome.rockSpacing / tile,
                1.0f, 1.35f, 0.78f, 1.28f, random, occupied, features, areaMap, heightmap,
                config, biome, tile, false, 1.05f);

            // Cacti.
            total += ScatterCategory(root, 2, "Goblin_Desert_Cacti", territoryCells, biome.cactusPrefabs,
                Mathf.Clamp(Mathf.CeilToInt(areaCells / 105f), 12, 46), biome.cactusSpacing / tile,
                1.05f, 1.45f, 0.78f, 1.16f, random, occupied, features, areaMap, heightmap,
                config, biome, tile, false, 0.72f);

            // Dry bushes / grass clumps.
            total += ScatterCategory(root, 3, "Goblin_Desert_Bushes", territoryCells, biome.bushPrefabs,
                Mathf.Clamp(Mathf.CeilToInt(areaCells / 10f), 120, 360), Mathf.Max(1.6f, biome.bushSpacing * 0.72f / tile),
                0.65f, 1.0f, 0.95f, 1.60f, random, occupied, features, areaMap, heightmap,
                config, biome, tile, false, 0.36f);

            // Bones and skulls.
            total += ScatterCategory(root, 4, "Goblin_Desert_Bones", territoryCells, biome.bonePrefabs,
                Mathf.Clamp(Mathf.CeilToInt(areaCells / 240f), 4, 18), biome.boneSpacing / tile,
                0.9f, 1.2f, 0.8f, 1.15f, random, occupied, features, areaMap, heightmap,
                config, biome, tile, false, 0.42f);

            Debug.Log($"[GoblinDesertEnvironment] Scattered {total} desert details across territory {biome.territoryAreaId + 1}.");
        }

        private static int ScatterCategory(Transform root, int categoryId, string name, List<Vector2Int> territoryCells,
            GameObject[] prefabs, int targetCount, float minSpacing, float roadClearance,
            float arenaClearance, float minScale, float maxScale, System.Random random,
            List<ScatterOccupant> occupied, WorldFeatures features, int[,] areaMap, float[,] heightmap,
            WorldConfig config, GoblinBiomeConfig biome, float tile, bool preferEdge, float occupancyRadius)
        {
            if (prefabs == null || prefabs.Length == 0 || targetCount <= 0) return 0;
            List<Vector2Int> cells = new List<Vector2Int>(territoryCells);
            Shuffle(cells, random);
            Transform group = new GameObject(name).transform;
            group.SetParent(root, false);
            int count = 0;

            foreach (Vector2Int cell in cells)
            {
                if (count >= targetCount) break;
                if (cell.x < 2 || cell.y < 2 || cell.x >= areaMap.GetLength(0) - 2 ||
                    cell.y >= areaMap.GetLength(1) - 2)
                    continue;
                if (areaMap[cell.x, cell.y] != biome.territoryAreaId) continue;
                if (features.blockedForestSpawnCells.Contains(cell)) continue;

                Vector2 grid = new Vector2(cell.x, cell.y);
                if (IsInsideGoblinCompound(grid, features, occupancyRadius)) continue;
                if (features.IsPointOnRoad(grid, config.pathWidth * 0.5f + roadClearance / tile))
                    continue;
                if (features.DistanceToGoblinArenaFootprint(cell.x, cell.y) < arenaClearance)
                    continue;
                if (NearSettlement(grid, features, biome.territoryAreaId, 0.8f))
                    continue;
                if (preferEdge && !IsNearTerritoryEdge(areaMap, cell, biome.territoryAreaId, 7) &&
                    random.NextDouble() > 0.12)
                    continue;
                if (LocalSlope(heightmap, cell) > biome.maxScatterSlope * 2.2f)
                    continue;
                bool tooClose = false;
                foreach (ScatterOccupant other in occupied)
                {
                    float needed = other.Category == categoryId
                        ? Mathf.Max(minSpacing, occupancyRadius + other.Radius)
                        : occupancyRadius + other.Radius + 0.35f;
                    if ((grid - other.Position).sqrMagnitude < needed * needed)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose) continue;

                GameObject prefab = prefabs[random.Next(prefabs.Length)];
                if (prefab == null) continue;
                float y = HeightmapGenerator.GetInterpolatedHeight(heightmap, cell.x, cell.y);
                Vector3 position = new Vector3(cell.x * tile, y - 0.03f, cell.y * tile);
                Quaternion rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
                GameObject instance = Object.Instantiate(prefab, position, rotation, group);
                instance.transform.localScale *= Mathf.Lerp(minScale, maxScale, (float)random.NextDouble());
                instance.name = $"{prefab.name}_{count + 1}";
                occupied.Add(new ScatterOccupant
                {
                    Position = grid, Radius = occupancyRadius, Category = categoryId
                });
                count++;
            }
            return count;
        }

        private static bool HasAnyScatterPrefab(GoblinBiomeConfig biome)
        {
            return (biome.rockPrefabs != null && biome.rockPrefabs.Length > 0) ||
                   (biome.cliffPrefabs != null && biome.cliffPrefabs.Length > 0) ||
                   (biome.cactusPrefabs != null && biome.cactusPrefabs.Length > 0) ||
                   (biome.bushPrefabs != null && biome.bushPrefabs.Length > 0) ||
                   (biome.bonePrefabs != null && biome.bonePrefabs.Length > 0);
        }

        private static bool NearSettlement(Vector2 point, WorldFeatures features, int areaId, float extra)
        {
            foreach (VillageData village in features.villages)
                if (village.areaId == areaId && Vector2.Distance(point, village.center) < village.radius + extra)
                    return true;
            foreach (OutpostData outpost in features.outposts)
                if (outpost.areaId == areaId && Vector2.Distance(point, outpost.position) < 4.5f + extra)
                    return true;
            return false;
        }

        private static bool NearOutpost(Vector2 point, WorldFeatures features, int areaId, float clearance)
        {
            foreach (OutpostData outpost in features.outposts)
                if (outpost.areaId == areaId && Vector2.Distance(point, outpost.position) < clearance)
                    return true;
            return false;
        }

        private static bool IsNearTerritoryEdge(int[,] areaMap, Vector2Int cell, int areaId, int offset)
        {
            int width = areaMap.GetLength(0);
            int height = areaMap.GetLength(1);
            int[] dx = { offset, -offset, 0, 0, offset, -offset, offset, -offset };
            int[] dz = { 0, 0, offset, -offset, offset, offset, -offset, -offset };
            for (int i = 0; i < dx.Length; i++)
            {
                int x = cell.x + dx[i];
                int z = cell.y + dz[i];
                if (x < 0 || z < 0 || x >= width || z >= height) return true;
                if (areaMap[x, z] != areaId) return true;
            }
            return false;
        }

        private static bool VeryCloseToHouses(Vector2 point, List<Vector2Int> houseCells, float clearance)
        {
            for (int i = 0; i < houseCells.Count; i++)
                if (Vector2.Distance(point, houseCells[i]) < clearance)
                    return true;
            return false;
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

        private static float LocalSlope(float[,] heightmap, Vector2Int cell)
        {
            int width = heightmap.GetLength(0);
            int height = heightmap.GetLength(1);
            int x = Mathf.Clamp(cell.x, 1, width - 2);
            int z = Mathf.Clamp(cell.y, 1, height - 2);
            float dx = heightmap[x + 1, z] - heightmap[x - 1, z];
            float dz = heightmap[x, z + 1] - heightmap[x, z - 1];
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private static float DeterministicAngle(VillageData village, int seed)
        {
            unchecked
            {
                int hash = village.center.x * 73856093 ^ village.center.y * 19349663 ^ seed * 83492791;
                return Mathf.Abs(hash % 6283) / 1000f;
            }
        }

        private static void Shuffle(List<Vector2Int> cells, System.Random random)
        {
            for (int i = cells.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (cells[i], cells[j]) = (cells[j], cells[i]);
            }
        }

        private static Bounds GetRendererBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                return new Bounds(root.transform.position, Vector3.zero);
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        private static void AddMeshColliders(GameObject root)
        {
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
            {
                if (filter == null || filter.sharedMesh == null) continue;
                MeshCollider collider = filter.GetComponent<MeshCollider>();
                if (collider == null) collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
                collider.convex = false;
            }
        }

        private struct ScatterOccupant
        {
            public Vector2 Position;
            public float Radius;
            public int Category;
        }
    }
}
