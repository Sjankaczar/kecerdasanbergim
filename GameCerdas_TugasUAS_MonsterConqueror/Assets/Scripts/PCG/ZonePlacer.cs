using System.Collections.Generic;
using UnityEngine;

namespace MonsterConqueror.PCG
{
    /// <summary>
    /// Menempatkan desa, gugusan hutan, dan posko penjagaan (proporsional terhadap luas area)
    /// pada lokasi yang strategis dan landai.
    /// Menerapkan Morphological Closing untuk menutup lubang-lubang di tengah hutan.
    /// </summary>
    public static class ZonePlacer
    {
        public static WorldFeatures PlaceFeatures(
            int[,] areaMap,
            int[] areaSizes,
            float[,] heightmap,
            Vector2[] areaSeeds,
            WorldConfig config,
            System.Random prng, int loveBombAreaId = -1)
        {
            int width = areaMap.GetLength(0);
            int height = areaMap.GetLength(1);

            WorldFeatures features = new WorldFeatures();

            // Kumpulkan sel per area terlebih dahulu
            List<Vector2Int>[] areaCells = new List<Vector2Int>[3];
            for (int i = 0; i < 3; i++)
            {
                areaCells[i] = new List<Vector2Int>();
            }

            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    int aid = areaMap[x, z];
                    if (aid >= 0 && aid < 3)
                    {
                        areaCells[aid].Add(new Vector2Int(x, z));
                    }
                }
            }

            // ==========================================
            // 1. TEMPATKAN 1 DESA PADA SETIAP AREA
            // ==========================================
            for (int a = 0; a < 3; a++)
            {
                if (areaCells[a].Count == 0) continue;

                Vector2 seed = areaSeeds[a];
                Vector2Int bestCenter = FindFlattestSpotNear(seed, areaCells[a], heightmap, 15, width, height, prng);

                VillageData village = new VillageData();
                village.areaId = a;
                village.center = bestCenter;
                village.radius = config.villageRadius;

                // Tempatkan bangunan di dalam desa
                PlaceVillageBuildings(village, areaMap, heightmap, config, prng, width, height, a == loveBombAreaId);
                features.villages.Add(village);
            }

            // ==========================================
            // 2. TEMPATKAN KAWASAN HUTAN PER AREA
            // ==========================================
            for (int a = 0; a < 3; a++)
            {
                VillageData v = features.villages[a];
                List<Vector2Int> candidates = new List<Vector2Int>();

                float minDistanceToVillage = config.villageRadius + 8f;
                foreach (Vector2Int cell in areaCells[a])
                {
                    float distToVillage = Vector2.Distance(cell, v.center);
                    if (distToVillage >= minDistanceToVillage)
                    {
                        candidates.Add(cell);
                    }
                }

                if (candidates.Count == 0) continue;

                int clustersToSpawn = Mathf.Min(config.forestClustersPerArea, Mathf.Max(1, candidates.Count / 200));
                for (int c = 0; c < clustersToSpawn; c++)
                {
                    Vector2Int clusterCenter = candidates[prng.Next(candidates.Count)];
                    int r = Mathf.CeilToInt(config.forestClusterRadius);

                    for (int dz = -r; dz <= r; dz++)
                    {
                        for (int dx = -r; dx <= r; dx++)
                        {
                            int fx = clusterCenter.x + dx;
                            int fz = clusterCenter.y + dz;

                            if (fx < 0 || fx >= width || fz < 0 || fz >= height) continue;
                            if (areaMap[fx, fz] != a) continue;

                            float dist = Vector2.Distance(new Vector2(fx, fz), clusterCenter);
                            if (dist <= config.forestClusterRadius)
                            {
                                // Jangan tumpuk dengan desa
                                if (Vector2.Distance(new Vector2(fx, fz), v.center) < config.villageRadius + 2f)
                                {
                                    continue;
                                }

                                if (prng.NextDouble() <= config.forestDensity)
                                {
                                    features.forestCells.Add(new Vector2Int(fx, fz));
                                }
                            }
                        }
                    }
                }
            }

            // ==========================================
            // 2.5 MORPHOLOGICAL CLOSING PADA HUTAN
            // ==========================================
            // Menutup lubang-lubang di tengah hutan (Dilation lalu Erosion)
            if (features.forestCells.Count > 0)
            {
                bool[,] forestMask = MorphologicalOperations.SetToMask(features.forestCells, width, height);
                bool[,] closedMask = MorphologicalOperations.ApplyClosing(
                    forestMask,
                    config.morphologicalClosingRadius,
                    config.morphologicalClosingIterations
                );
                features.forestCells = MorphologicalOperations.MaskToSet(closedMask);

                // Bersihkan batas desa dan tepi luar map dari hutan hasil closing
                for (int a = 0; a < 3; a++)
                {
                    VillageData v = features.villages[a];
                    float safeRadius = config.villageRadius + 2f;
                    features.forestCells.RemoveWhere(cell =>
                        cell.x < 1 || cell.x >= width - 1 || cell.y < 1 || cell.y >= height - 1 ||
                        Vector2.Distance(cell, v.center) < safeRadius
                    );
                }
            }

            return features;
        }

        /// <summary>
        /// Menempatkan posko penjagaan (proporsional luas area) di lokasi yang strategis dan landai.
        /// Dipanggil setelah jalan utama dibuat agar posko tidak berada di atas jalan utama;
        /// setiap posko nantinya menjadi ujung jalan cabang buntu.
        /// </summary>
        public static void PlaceOutposts(
            WorldFeatures features,
            int[,] areaMap,
            int[] areaSizes,
            float[,] heightmap,
            WorldConfig config,
            System.Random prng)
        {
            int width = areaMap.GetLength(0);
            int height = areaMap.GetLength(1);

            List<Vector2Int>[] areaCells = new List<Vector2Int>[3];
            for (int i = 0; i < 3; i++)
            {
                areaCells[i] = new List<Vector2Int>();
            }

            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    int aid = areaMap[x, z];
                    if (aid >= 0 && aid < 3)
                        areaCells[aid].Add(new Vector2Int(x, z));
                }
            }

            // ==========================================
            // 3. TEMPATKAN POSKO PENJAGAAN (PROPORSIONAL LUAS AREA)
            // ==========================================
            for (int a = 0; a < 3; a++)
            {
                int areaSize = areaSizes[a];
                int desiredPosts = Mathf.Clamp(
                    areaSize / Mathf.Max(1, config.tilesPerOutpost),
                    config.minOutpostsPerArea,
                    config.maxOutpostsPerArea
                );

                VillageData v = features.villages[a];
                List<Vector2Int> chosenPostPositions = new List<Vector2Int>();

                float minRoadDistance = config.outpostFenceRadius + config.pathWidth;
                float minRoadDistanceSq = minRoadDistance * minRoadDistance;

                // Kumpulkan kandidat: jauh dari desa, tidak di tepi ekstrem, dan jauh dari jalan utama
                List<Vector2Int> outpostCandidates = new List<Vector2Int>();
                foreach (Vector2Int cell in areaCells[a])
                {
                    if (cell.x < 5 || cell.x >= width - 5 || cell.y < 5 || cell.y >= height - 5) continue;
                    if (features.goblinArenaSitePlaced &&
                        features.DistanceToGoblinArenaFootprint(cell.x, cell.y) < config.outpostFenceRadius + 2f)
                        continue;

                    float distToVillage = Vector2.Distance(cell, v.center);
                    if (distToVillage >= config.outpostMinDistFromVillage)
                    {
                        if (features.pathCells.Count > 0 &&
                            DistanceSqToNearestCell(cell, features.pathCells) < minRoadDistanceSq)
                            continue;
                        outpostCandidates.Add(cell);
                    }
                }

                ShuffleList(outpostCandidates, prng);

                foreach (Vector2Int cand in outpostCandidates)
                {
                    if (chosenPostPositions.Count >= desiredPosts) break;

                    // Jarak dengan posko lain di area ini minimal 18 tile
                    bool tooCloseToOtherPost = false;
                    foreach (Vector2Int existing in chosenPostPositions)
                    {
                        if (Vector2.Distance(cand, existing) < 18f)
                        {
                            tooCloseToOtherPost = true;
                            break;
                        }
                    }

                    if (tooCloseToOtherPost) continue;

                    // Cek kemiringan lokal (slope) agar posko tidak di tebing terjal
                    if (GetLocalSlope(heightmap, cand.x, cand.y) > 0.8f) continue;

                    chosenPostPositions.Add(cand);

                    OutpostData outpost = new OutpostData();
                    outpost.areaId = a;
                    outpost.position = cand;

                    GenerateOutpostFences(outpost, cand, config);
                    features.outposts.Add(outpost);

                    // Bersihkan hutan dari sekitar posko
                    for (int dz = -3; dz <= 3; dz++)
                    {
                        for (int dx = -3; dx <= 3; dx++)
                        {
                            features.forestCells.Remove(new Vector2Int(cand.x + dx, cand.y + dz));
                        }
                    }
                }
            }
        }

        private static float DistanceSqToNearestCell(Vector2Int cell, HashSet<Vector2Int> cells)
        {
            float best = float.MaxValue;
            foreach (Vector2Int other in cells)
            {
                int dx = other.x - cell.x;
                int dz = other.y - cell.y;
                float d = dx * dx + dz * dz;
                if (d < best)
                    best = d;
            }
            return best;
        }

        private static Vector2Int FindFlattestSpotNear(
            Vector2 target,
            List<Vector2Int> areaCells,
            float[,] heightmap,
            int searchRadius,
            int width,
            int height,
            System.Random prng)
        {
            Vector2Int bestSpot = new Vector2Int(Mathf.Clamp((int)target.x, 2, width - 3), Mathf.Clamp((int)target.y, 2, height - 3));
            float lowestSlope = float.MaxValue;

            int attempts = 0;
            foreach (Vector2Int cell in areaCells)
            {
                if (cell.x < 6 || cell.x >= width - 6 || cell.y < 6 || cell.y >= height - 6) continue;

                float dist = Vector2.Distance(cell, target);
                if (dist <= searchRadius)
                {
                    float slope = GetLocalSlope(heightmap, cell.x, cell.y);
                    float score = slope + (dist / searchRadius) * 0.3f;
                    if (score < lowestSlope)
                    {
                        lowestSlope = score;
                        bestSpot = cell;
                    }
                    attempts++;
                }
            }

            if (attempts == 0 && areaCells.Count > 0)
            {
                bestSpot = areaCells[prng.Next(areaCells.Count)];
            }

            return bestSpot;
        }

        private static void PlaceVillageBuildings(
            VillageData village,
            int[,] areaMap,
            float[,] heightmap,
            WorldConfig config,
            System.Random prng,
            int width,
            int height, bool cottageRing)
        {
            int placed = 0;
            int maxAttempts = 200;
            int attempts = 0;

            float r = config.villageRadius;
            float phase = cottageRing ? (float)(prng.NextDouble() * Mathf.PI * 2.0) : 0f;

            while (placed < config.buildingsPerVillage && attempts < maxAttempts)
            {
                attempts++;

                float angle = (float)(prng.NextDouble() * Mathf.PI * 2.0);
                float dist = (float)(prng.NextDouble() * (r - 2.5f) + 2.0f);

                if (cottageRing)
                {
                    float slotAngle = 2f * Mathf.PI / Mathf.Max(1, config.buildingsPerVillage);
                    int slot = (attempts - 1) % Mathf.Max(1, config.buildingsPerVillage);
                    angle = phase + slot * slotAngle + (angle / (2f * Mathf.PI) - 0.5f) * slotAngle * 0.48f;
                    dist = Mathf.Clamp(dist, r * 0.68f, r * 0.85f);
                }

                int bx = Mathf.RoundToInt(village.center.x + Mathf.Cos(angle) * dist);
                int bz = Mathf.RoundToInt(village.center.y + Mathf.Sin(angle) * dist);

                if (bx < 4 || bx >= width - 4 || bz < 4 || bz >= height - 4) continue;
                if (areaMap[bx, bz] != village.areaId) continue;

                Vector2Int candidate = new Vector2Int(bx, bz);

                bool valid = true;
                foreach (Vector2Int exist in village.buildingPositions)
                {
                    if (Vector2.Distance(candidate, exist) < config.buildingMinDistance)
                    {
                        valid = false;
                        break;
                    }
                }

                if (valid)
                {
                    village.buildingPositions.Add(candidate);
                    placed++;
                }
            }
        }

        private static void GenerateOutpostFences(OutpostData outpost, Vector2Int center, WorldConfig config)
        {
            float radius = config.outpostFenceRadius;
            outpost.fencePositions.Add(new Vector3(center.x, 0, center.y + radius));
            outpost.fenceRotations.Add(Quaternion.Euler(0, 0, 0));

            outpost.fencePositions.Add(new Vector3(center.x + radius, 0, center.y));
            outpost.fenceRotations.Add(Quaternion.Euler(0, 90, 0));

            outpost.fencePositions.Add(new Vector3(center.x - radius, 0, center.y));
            outpost.fenceRotations.Add(Quaternion.Euler(0, 90, 0));
        }

        private static float GetLocalSlope(float[,] heightmap, int x, int y)
        {
            int w = heightmap.GetLength(0);
            int h = heightmap.GetLength(1);

            int x0 = Mathf.Max(0, x - 1);
            int x1 = Mathf.Min(w - 1, x + 1);
            int y0 = Mathf.Max(0, y - 1);
            int y1 = Mathf.Min(h - 1, y + 1);

            float dx = heightmap[x1, y] - heightmap[x0, y];
            float dz = heightmap[x, y1] - heightmap[x, y0];

            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private static void ShuffleList<T>(List<T> list, System.Random prng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int k = prng.Next(i + 1);
                T tmp = list[i];
                list[i] = list[k];
                list[k] = tmp;
            }
        }
    }
}
