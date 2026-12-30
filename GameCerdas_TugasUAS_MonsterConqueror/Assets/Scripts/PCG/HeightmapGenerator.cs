using System.Collections.Generic;
using UnityEngine;

namespace MonsterConqueror.PCG
{
    /// <summary>
    /// Menghasilkan peta ketinggian (heightmap) menggunakan multi-octave Perlin Noise,
    /// serta menyediakan fungsi perataan (smoothing/flattening) untuk desa dan jalan.
    /// </summary>
    public static class HeightmapGenerator
    {
        public static float[,] Generate(int width, int height, WorldConfig config, System.Random prng)
        {
            float[,] heightmap = new float[width, height];

            Vector2[] octaveOffsets = new Vector2[config.noiseOctaves];
            for (int i = 0; i < config.noiseOctaves; i++)
            {
                float offsetX = (float)(prng.NextDouble() * 200000.0 - 100000.0);
                float offsetZ = (float)(prng.NextDouble() * 200000.0 - 100000.0);
                octaveOffsets[i] = new Vector2(offsetX, offsetZ);
            }

            float minHeight = float.MaxValue;
            float maxHeight = float.MinValue;

            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    float amplitude = 1f;
                    float frequency = 1f;
                    float currentElevation = 0f;

                    for (int o = 0; o < config.noiseOctaves; o++)
                    {
                        float sampleX = (x * config.noiseScale * frequency) + octaveOffsets[o].x;
                        float sampleZ = (z * config.noiseScale * frequency) + octaveOffsets[o].y;

                        float perlin = Mathf.PerlinNoise(sampleX, sampleZ) * 2f - 1f;
                        currentElevation += perlin * amplitude;

                        amplitude *= config.persistence;
                        frequency *= config.lacunarity;
                    }

                    heightmap[x, z] = currentElevation;

                    if (currentElevation < minHeight) minHeight = currentElevation;
                    if (currentElevation > maxHeight) maxHeight = currentElevation;
                }
            }

            float range = Mathf.Max(0.0001f, maxHeight - minHeight);
            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    float normalized = (heightmap[x, z] - minHeight) / range;
                    // Beri kurva lembut agar bukit tampak natural
                    heightmap[x, z] = Mathf.SmoothStep(0f, 1f, normalized) * config.heightMultiplier;
                }
            }

            return heightmap;
        }

        /// <summary>
        /// Meratakan ketinggian tanah di sekitar pusat desa agar bangunan tidak miring/mengambang.
        /// </summary>
        public static void FlattenVillages(float[,] heightmap, List<VillageData> villages, WorldConfig config)
        {
            int width = heightmap.GetLength(0);
            int height = heightmap.GetLength(1);

            foreach (VillageData village in villages)
            {
                float targetHeight = heightmap[village.center.x, village.center.y];
                float radius = config.villageFlattenRadius;
                int intRadius = Mathf.CeilToInt(radius);

                int minX = Mathf.Max(0, village.center.x - intRadius);
                int maxX = Mathf.Min(width - 1, village.center.x + intRadius);
                int minZ = Mathf.Max(0, village.center.y - intRadius);
                int maxZ = Mathf.Min(height - 1, village.center.y + intRadius);

                for (int z = minZ; z <= maxZ; z++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        float dist = Vector2.Distance(new Vector2(x, z), new Vector2(village.center.x, village.center.y));
                        if (dist <= radius)
                        {
                            float t = dist / radius;
                            // Bagian dalam dibuat sangat rata (0.0 - 0.5), bagian tepi transisi halus (0.5 - 1.0)
                            float blendFactor = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.4f) / 0.6f));
                            heightmap[x, z] = Mathf.Lerp(targetHeight, heightmap[x, z], blendFactor);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Meratakan ketinggian tanah di sekitar posko penjagaan agar bangunan dan pagar posko berdiri kokoh dan datar.
        /// </summary>
        public static void FlattenOutposts(float[,] heightmap, List<OutpostData> outposts, WorldConfig config)
        {
            if (outposts == null || outposts.Count == 0) return;

            int width = heightmap.GetLength(0);
            int height = heightmap.GetLength(1);

            foreach (OutpostData outpost in outposts)
            {
                float targetHeight = heightmap[outpost.position.x, outpost.position.y];
                float radius = config.outpostFenceRadius + 1.5f;
                int intRadius = Mathf.CeilToInt(radius);

                int minX = Mathf.Max(0, outpost.position.x - intRadius);
                int maxX = Mathf.Min(width - 1, outpost.position.x + intRadius);
                int minZ = Mathf.Max(0, outpost.position.y - intRadius);
                int maxZ = Mathf.Min(height - 1, outpost.position.y + intRadius);

                for (int z = minZ; z <= maxZ; z++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        float dist = Vector2.Distance(new Vector2(x, z), new Vector2(outpost.position.x, outpost.position.y));
                        if (dist <= radius)
                        {
                            float t = dist / radius;
                            float blendFactor = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.4f) / 0.6f));
                            heightmap[x, z] = Mathf.Lerp(targetHeight, heightmap[x, z], blendFactor);
                        }
                    }
                }
            }
        }

        public static void FlattenGoblinHousePads(float[,] heightmap, WorldFeatures features, WorldConfig config)
        {
            if (heightmap == null || features == null || config == null)
                return;

            int width = heightmap.GetLength(0);
            int height = heightmap.GetLength(1);

            if (features.goblinFenceCompounds != null)
            {
                foreach (GoblinFenceCompound compound in features.goblinFenceCompounds)
                {
                    int cx = Mathf.Clamp(Mathf.RoundToInt(compound.center.x), 0, width - 1);
                    int cz = Mathf.Clamp(Mathf.RoundToInt(compound.center.y), 0, height - 1);
                    float targetHeight = heightmap[cx, cz];
                    float flatRadius = compound.radiusTiles + 0.35f;
                    FlattenCircularPad(heightmap, compound.center, flatRadius, flatRadius + 1.8f, targetHeight);
                }
            }

            if (features.goblinHouseCells == null || features.goblinHouseCells.Count == 0)
                return;

            float flatRadiusTiles = Mathf.Max(2f, features.goblinHouseRadiusTiles);
            int count = features.goblinHouseCells.Count;
            float[] targets = new float[count];
            for (int i = 0; i < count; i++)
            {
                Vector2Int cell = features.goblinHouseCells[i];
                if (cell.x >= 0 && cell.y >= 0 && cell.x < width && cell.y < height)
                    targets[i] = heightmap[cell.x, cell.y];
            }
            for (int i = 0; i < count; i++)
            {
                Vector2Int cell = features.goblinHouseCells[i];
                float housePadRadius = i == 0 && features.goblinBossHouseRadiusTiles > 0f
                    ? features.goblinBossHouseRadiusTiles
                    : flatRadiusTiles;
                FlattenCircularPad(heightmap, new Vector2(cell.x, cell.y), housePadRadius,
                    housePadRadius + 1.15f,
                    targets[i]);
            }
        }

        private static void FlattenCircularPad(float[,] heightmap, Vector2 center, float flatRadius,
            float blendRadius, float targetHeight)
        {
            int width = heightmap.GetLength(0);
            int height = heightmap.GetLength(1);
            int minX = Mathf.Max(0, Mathf.FloorToInt(center.x - blendRadius));
            int maxX = Mathf.Min(width - 1, Mathf.CeilToInt(center.x + blendRadius));
            int minZ = Mathf.Max(0, Mathf.FloorToInt(center.y - blendRadius));
            int maxZ = Mathf.Min(height - 1, Mathf.CeilToInt(center.y + blendRadius));
            for (int z = minZ; z <= maxZ; z++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float dx = x - center.x;
                    float dz = z - center.y;
                    float dist = Mathf.Sqrt(dx * dx + dz * dz);
                    if (dist > blendRadius) continue;
                    if (dist <= flatRadius)
                    {
                        heightmap[x, z] = targetHeight;
                    }
                    else
                    {
                        float t = (dist - flatRadius) / (blendRadius - flatRadius);
                        float blend = Mathf.SmoothStep(0f, 1f, t);
                        heightmap[x, z] = Mathf.Lerp(targetHeight, heightmap[x, z], blend);
                    }
                }
            }
        }

        public static void FlattenGoblinArena(float[,] heightmap, WorldFeatures features)
        {
            if (features == null || !features.goblinArenaSitePlaced) return;

            int width = heightmap.GetLength(0);
            int height = heightmap.GetLength(1);
            RectInt footprint = features.goblinArenaFootprintTiles;
            Vector2Int arenaCell = features.goblinArenaCell;
            float targetHeight = heightmap[Mathf.Clamp(arenaCell.x, 0, width - 1), Mathf.Clamp(arenaCell.y, 0, height - 1)];
            float blendTiles = 2f;
            int minX = Mathf.Max(0, footprint.xMin - Mathf.CeilToInt(blendTiles));
            int maxX = Mathf.Min(width - 1, footprint.xMax - 1 + Mathf.CeilToInt(blendTiles));
            int minZ = Mathf.Max(0, footprint.yMin - Mathf.CeilToInt(blendTiles));
            int maxZ = Mathf.Min(height - 1, footprint.yMax - 1 + Mathf.CeilToInt(blendTiles));

            for (int z = minZ; z <= maxZ; z++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float dx = x < footprint.xMin ? footprint.xMin - x : x > footprint.xMax - 1 ? x - (footprint.xMax - 1) : 0f;
                    float dz = z < footprint.yMin ? footprint.yMin - z : z > footprint.yMax - 1 ? z - (footprint.yMax - 1) : 0f;
                    float dist = Mathf.Sqrt(dx * dx + dz * dz);
                    if (dist <= 0f)
                    {
                        heightmap[x, z] = targetHeight;
                    }
                    else if (dist < blendTiles)
                    {
                        float blend = Mathf.SmoothStep(0f, 1f, dist / blendTiles);
                        heightmap[x, z] = Mathf.Lerp(targetHeight, heightmap[x, z], blend);
                    }
                }
            }
        }

        /// <summary>
        /// Meratakan medan di sepanjang jalur jalan secara melintang (cross-section) sehingga jalan TIDAK miring ke samping.
        /// Sepanjang arah jalan, ketinggian naik/turun secara halus dan gradual (longitudinal grading).
        /// Di tepi jalan, lereng bahu jalan (shoulder) menyatu secara mulus (smoothstep) ke lereng bukit alami.
        /// </summary>
        public static void GradeRoadsAndPaths(
            float[,] heightmap,
            List<List<Vector2>> roadPolylines,
            WorldConfig config)
        {
            if (roadPolylines == null || roadPolylines.Count == 0) return;

            int width = heightmap.GetLength(0);
            int height = heightmap.GetLength(1);

            float[,] bestDist = new float[width, height];
            float[,] bestTargetHeight = new float[width, height];

            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    bestDist[x, z] = float.MaxValue;
                }
            }

            // Zona jalan 100% datar melintang (kiri-kanan)
            float flatRadius = (config.pathWidth * 0.5f) + 0.35f;
            // Zona transisi bahu jalan ke bukit
            float blendRadius = flatRadius + Mathf.Max(1.5f, config.pathFlattenRadius);

            foreach (List<Vector2> polyline in roadPolylines)
            {
                if (polyline == null || polyline.Count < 2) continue;

                // 1. Ambil profil elevasi di sepanjang garis tengah jalan
                float[] polyHeights = new float[polyline.Count];
                for (int i = 0; i < polyline.Count; i++)
                {
                    polyHeights[i] = GetInterpolatedHeight(heightmap, polyline[i].x, polyline[i].y);
                }

                // 2. Haluskan elevasi secara membujur (longitudinal) agar jalan mendaki/menurun dengan mulus
                // Pertahankan ujung jalan (yang menempel ke desa atau posko)
                for (int pass = 0; pass < 4; pass++)
                {
                    float[] temp = (float[])polyHeights.Clone();
                    for (int i = 1; i < polyline.Count - 1; i++)
                    {
                        polyHeights[i] = 0.25f * temp[i - 1] + 0.5f * temp[i] + 0.25f * temp[i + 1];
                    }
                }

                // 3. Proyeksikan grid cells ke segmen jalan
                for (int i = 0; i < polyline.Count - 1; i++)
                {
                    Vector2 p0 = polyline[i];
                    Vector2 p1 = polyline[i + 1];
                    float h0 = polyHeights[i];
                    float h1 = polyHeights[i + 1];

                    Vector2 seg = p1 - p0;
                    float segLenSq = seg.sqrMagnitude;

                    int minX = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(p0.x, p1.x) - blendRadius), 0, width - 1);
                    int maxX = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(p0.x, p1.x) + blendRadius), 0, width - 1);
                    int minZ = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(p0.y, p1.y) - blendRadius), 0, height - 1);
                    int maxZ = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(p0.y, p1.y) + blendRadius), 0, height - 1);

                    for (int z = minZ; z <= maxZ; z++)
                    {
                        for (int x = minX; x <= maxX; x++)
                        {
                            Vector2 pt = new Vector2(x, z);
                            float t = segLenSq < 0.0001f ? 0f : Mathf.Clamp01(Vector2.Dot(pt - p0, seg) / segLenSq);
                            Vector2 proj = p0 + t * seg;
                            float dist = Vector2.Distance(pt, proj);

                            if (dist < bestDist[x, z])
                            {
                                bestDist[x, z] = dist;
                                bestTargetHeight[x, z] = Mathf.Lerp(h0, h1, t);
                            }
                        }
                    }
                }
            }

            // 4. Terapkan elevasi melintang datar pada heightmap
            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dist = bestDist[x, z];
                    if (dist > blendRadius) continue;

                    float targetH = bestTargetHeight[x, z];
                    if (dist <= flatRadius)
                    {
                        // Rata 100% secara melintang! Bebas miring ke samping!
                        heightmap[x, z] = targetH;
                    }
                    else
                    {
                        // Transisi bahu jalan halus menyatu ke tanah sekitarnya
                        float t = (dist - flatRadius) / (blendRadius - flatRadius);
                        float blend = Mathf.SmoothStep(0f, 1f, t);
                        heightmap[x, z] = Mathf.Lerp(targetH, heightmap[x, z], blend);
                    }
                }
            }
        }

        /// <summary>
        /// Melakukan perataan lembut di sepanjang jalan setapak agar jalur jalan nyaman dilalui.
        /// </summary>
        public static void FlattenPaths(float[,] heightmap, HashSet<Vector2Int> pathCells, WorldConfig config)
        {
            // Backward compatibility
        }

        /// <summary>
        /// Mengambil ketinggian tanah terinterpolasi secara bilinear pada koordinat grid desimal.
        /// </summary>
        public static float GetInterpolatedHeight(float[,] heightmap, float gx, float gz)
        {
            int width = heightmap.GetLength(0);
            int height = heightmap.GetLength(1);

            gx = Mathf.Clamp(gx, 0f, width - 1.001f);
            gz = Mathf.Clamp(gz, 0f, height - 1.001f);

            int x0 = Mathf.FloorToInt(gx);
            int z0 = Mathf.FloorToInt(gz);
            int x1 = Mathf.Min(x0 + 1, width - 1);
            int z1 = Mathf.Min(z0 + 1, height - 1);

            float tx = gx - x0;
            float tz = gz - z0;

            float h00 = heightmap[x0, z0];
            float h10 = heightmap[x1, z0];
            float h01 = heightmap[x0, z1];
            float h11 = heightmap[x1, z1];

            float h0 = Mathf.Lerp(h00, h10, tx);
            float h1 = Mathf.Lerp(h01, h11, tx);

            return Mathf.Lerp(h0, h1, tz);
        }
    }
}
