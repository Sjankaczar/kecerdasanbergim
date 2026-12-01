using System.Collections.Generic;
using UnityEngine;

namespace MonsterConqueror.PCG
{
    /// <summary>
    /// Menyediakan operasi morfologi matematika 2D (Dilation, Erosion, Closing, Opening)
    /// pada grid biner untuk menutup lubang-lubang (closing) pada area hutan dan memperhalus bentuk wilayah.
    /// </summary>
    public static class MorphologicalOperations
    {
        /// <summary>
        /// Morphological Closing = Dilation diikuti oleh Erosion.
        /// Efektif menutup lubang-lubang kecil/celah di tengah area tanpa memperbesar ukuran batas luar.
        /// </summary>
        public static bool[,] ApplyClosing(bool[,] input, int radius = 1, int iterations = 1)
        {
            bool[,] result = (bool[,])input.Clone();

            for (int i = 0; i < iterations; i++)
            {
                result = Dilate(result, radius);
            }

            for (int i = 0; i < iterations; i++)
            {
                result = Erode(result, radius);
            }

            return result;
        }

        /// <summary>
        /// Dilasi: Memperluas area aktif untuk mengisi celah/lubang di sekitarnya.
        /// Suatu sel menjadi true jika sel itu sendiri ATAU salah satu tetangga dalam radius adalah true.
        /// </summary>
        public static bool[,] Dilate(bool[,] input, int radius)
        {
            int width = input.GetLength(0);
            int height = input.GetLength(1);
            bool[,] output = new bool[width, height];

            float radiusSq = radius * radius;

            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool active = false;

                    for (int dz = -radius; dz <= radius && !active; dz++)
                    {
                        for (int dx = -radius; dx <= radius; dx++)
                        {
                            if (dx * dx + dz * dz > radiusSq) continue;

                            int nx = x + dx;
                            int nz = z + dz;

                            if (nx >= 0 && nx < width && nz >= 0 && nz < height)
                            {
                                if (input[nx, nz])
                                {
                                    active = true;
                                    break;
                                }
                            }
                        }
                    }

                    output[x, z] = active;
                }
            }

            return output;
        }

        /// <summary>
        /// Erosi: Menyusutkan area kembali.
        /// Suatu sel tetap true HANYA JIKA SEMUA tetangga dalam radius adalah true.
        /// </summary>
        public static bool[,] Erode(bool[,] input, int radius)
        {
            int width = input.GetLength(0);
            int height = input.GetLength(1);
            bool[,] output = new bool[width, height];

            float radiusSq = radius * radius;

            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (!input[x, z])
                    {
                        output[x, z] = false;
                        continue;
                    }

                    bool keep = true;

                    for (int dz = -radius; dz <= radius && keep; dz++)
                    {
                        for (int dx = -radius; dx <= radius; dx++)
                        {
                            if (dx * dx + dz * dz > radiusSq) continue;

                            int nx = x + dx;
                            int nz = z + dz;

                            if (nx < 0 || nx >= width || nz < 0 || nz >= height || !input[nx, nz])
                            {
                                keep = false;
                                break;
                            }
                        }
                    }

                    output[x, z] = keep;
                }
            }

            return output;
        }

        /// <summary>
        /// Konversi dari HashSet koordinat ke array 2D boolean.
        /// </summary>
        public static bool[,] SetToMask(HashSet<Vector2Int> set, int width, int height)
        {
            bool[,] mask = new bool[width, height];
            foreach (Vector2Int p in set)
            {
                if (p.x >= 0 && p.x < width && p.y >= 0 && p.y < height)
                {
                    mask[p.x, p.y] = true;
                }
            }
            return mask;
        }

        /// <summary>
        /// Konversi dari array 2D boolean kembali ke HashSet koordinat.
        /// </summary>
        public static HashSet<Vector2Int> MaskToSet(bool[,] mask)
        {
            HashSet<Vector2Int> set = new HashSet<Vector2Int>();
            int width = mask.GetLength(0);
            int height = mask.GetLength(1);

            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (mask[x, z])
                    {
                        set.Add(new Vector2Int(x, z));
                    }
                }
            }
            return set;
        }
    }
}
