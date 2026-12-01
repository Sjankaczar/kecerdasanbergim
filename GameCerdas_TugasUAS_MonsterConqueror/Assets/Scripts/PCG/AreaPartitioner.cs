using System.Collections.Generic;
using UnityEngine;

namespace MonsterConqueror.PCG
{
    /// <summary>
    /// Membagi peta menjadi 3 area menggunakan Voronoi Diagram berbentuk segitiga (Trifecta / Y-Split),
    /// dikombinasikan dengan Domain Warping (Perlin Noise) agar perbatasan antar area acak dan berliku alami.
    /// Mendukung evaluasi koordinat kontinu (floating point) agar perbatasan tidak kotak-kotak.
    /// </summary>
    public static class AreaPartitioner
    {
        public struct PartitionResult
        {
            public int[,] areaMap;
            public int[] areaSizes;
            public Vector2[] seeds;
            public Vector4 warpOffsets; // (ox1, oz1, ox2, oz2)
        }

        public static PartitionResult Partition(int width, int height, WorldConfig config, System.Random prng)
        {
            PartitionResult result = new PartitionResult();
            result.areaMap = new int[width, height];
            result.areaSizes = new int[3];

            // 1. Tentukan 3 titik pusat seed dalam formasi segitiga agar ketiga area bertemu di tengah (Y-junction)
            // Area 0: Utara (Atas)
            // Area 1: Barat Daya (Kiri Bawah)
            // Area 2: Tenggara (Kanan Bawah)
            float jitterRange = 0.08f;
            float jx0 = ((float)prng.NextDouble() * 2f - 1f) * jitterRange;
            float jz0 = ((float)prng.NextDouble() * 2f - 1f) * jitterRange;
            float jx1 = ((float)prng.NextDouble() * 2f - 1f) * jitterRange;
            float jz1 = ((float)prng.NextDouble() * 2f - 1f) * jitterRange;
            float jx2 = ((float)prng.NextDouble() * 2f - 1f) * jitterRange;
            float jz2 = ((float)prng.NextDouble() * 2f - 1f) * jitterRange;

            result.seeds = new Vector2[3]
            {
                new Vector2((0.50f + jx0) * width, (0.74f + jz0) * height), // Area 0 (Utara)
                new Vector2((0.26f + jx1) * width, (0.28f + jz1) * height), // Area 1 (Barat Daya)
                new Vector2((0.74f + jx2) * width, (0.28f + jz2) * height)  // Area 2 (Tenggara)
            };

            // 2. Siapkan offset untuk Domain Warping (distorsi perbatasan)
            result.warpOffsets = new Vector4(
                (float)(prng.NextDouble() * 10000.0),
                (float)(prng.NextDouble() * 10000.0),
                (float)(prng.NextDouble() * 10000.0),
                (float)(prng.NextDouble() * 10000.0)
            );

            // 3. Evaluasi setiap cell grid integer
            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    int area = GetAreaAt(new Vector2(x, z), result.seeds, config, result.warpOffsets);
                    result.areaMap[x, z] = area;
                    result.areaSizes[area]++;
                }
            }

            return result;
        }

        /// <summary>
        /// Mengambil ID area (0, 1, atau 2) pada koordinat kontinu sembarang.
        /// Menggunakan Domain Warping sehingga garis perbatasan melengkung halus dan tidak kotak-kotak.
        /// </summary>
        public static int GetAreaAt(Vector2 coord, Vector2[] seeds, WorldConfig config, Vector4 warpOffsets)
        {
            float nx = coord.x * config.borderWarpScale;
            float nz = coord.y * config.borderWarpScale;

            float warpX = (Mathf.PerlinNoise(nx + warpOffsets.x, nz + warpOffsets.y) * 2f - 1f) * config.borderWarpStrength;
            float warpZ = (Mathf.PerlinNoise(nx + warpOffsets.z, nz + warpOffsets.w) * 2f - 1f) * config.borderWarpStrength;

            Vector2 warpedCoord = new Vector2(coord.x + warpX, coord.y + warpZ);

            int closestArea = 0;
            float minDistSq = float.MaxValue;

            for (int a = 0; a < 3; a++)
            {
                float distSq = (warpedCoord - seeds[a]).sqrMagnitude;
                if (distSq < minDistSq)
                {
                    minDistSq = distSq;
                    closestArea = a;
                }
            }

            return closestArea;
        }

        /// <summary>
        /// Mengambil daftar semua sel yang menjadi milik area tertentu.
        /// </summary>
        public static List<Vector2Int> GetCellsInArea(int[,] areaMap, int areaId)
        {
            List<Vector2Int> cells = new List<Vector2Int>();
            int width = areaMap.GetLength(0);
            int height = areaMap.GetLength(1);

            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (areaMap[x, z] == areaId)
                    {
                        cells.Add(new Vector2Int(x, z));
                    }
                }
            }
            return cells;
        }
    }
}
