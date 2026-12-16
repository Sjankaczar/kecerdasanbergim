using System.Collections.Generic;
using UnityEngine;

namespace MonsterConqueror.PCG
{
    /// <summary>
    /// Menghasilkan Procedural Surface Texture (1024x1024 atau 2048x2048) dengan Bilinear Filtering.
    /// Mengeliminasi 100% pola tangga / pixel kotak-kotak pada sumbu X dan Z.
    /// Batas area, kawasan hutan, dan jalan setapak ter-render dengan kurva anti-aliased yang halus dan organik.
    /// </summary>
    public static class TerrainTextureGenerator
    {
        public static Texture2D GenerateSurfaceTexture(
            int mapWidth,
            int mapHeight,
            AreaPartitioner.PartitionResult partition,
            WorldFeatures features,
            WorldConfig config,
            Color cArea1,
            Color cArea2,
            Color cArea3,
            Color cForest,
            Color cPath,
            int fungiAreaId,
            Color fungiForestColor,
            int loveBombAreaId,
            Color loveBombForestColor,
            int goblinAreaId,
            Color goblinForestColor)
        {
            int texWidth = config.textureResolution;
            int texHeight = config.textureResolution;

            Texture2D texture = new Texture2D(texWidth, texHeight, TextureFormat.RGBA32, true);
            texture.name = "Procedural_Terrain_Surface_Texture";
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels = new Color32[texWidth * texHeight];

            // 1. PRA-HITUNG JARAK JALAN SECARA KONTINU (FAST RASTERIZATION)
            float[,] roadDistances = new float[texWidth, texHeight];
            for (int y = 0; y < texHeight; y++)
            {
                for (int x = 0; x < texWidth; x++)
                {
                    roadDistances[x, y] = float.MaxValue;
                }
            }

            float roadRadiusPixels = (config.pathWidth * 0.5f / (mapWidth - 1)) * texWidth;
            float searchRadiusPixels = roadRadiusPixels + 4f;

            // Rasterisasi setiap segmen polyline jalan ke dalam distance buffer
            foreach (List<Vector2> polyline in features.roadPolylines)
            {
                for (int i = 0; i < polyline.Count - 1; i++)
                {
                    Vector2 p0 = polyline[i];
                    Vector2 p1 = polyline[i + 1];

                    // Konversi koordinat grid ke koordinat pixel tekstur
                    Vector2 t0 = new Vector2(
                        p0.x / (mapWidth - 1) * (texWidth - 1),
                        p0.y / (mapHeight - 1) * (texHeight - 1)
                    );
                    Vector2 t1 = new Vector2(
                        p1.x / (mapWidth - 1) * (texWidth - 1),
                        p1.y / (mapHeight - 1) * (texHeight - 1)
                    );

                    int minX = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(t0.x, t1.x) - searchRadiusPixels), 0, texWidth - 1);
                    int maxX = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(t0.x, t1.x) + searchRadiusPixels), 0, texWidth - 1);
                    int minY = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(t0.y, t1.y) - searchRadiusPixels), 0, texHeight - 1);
                    int maxY = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(t0.y, t1.y) + searchRadiusPixels), 0, texHeight - 1);

                    Vector2 seg = t1 - t0;
                    float segLenSq = seg.sqrMagnitude;

                    for (int py = minY; py <= maxY; py++)
                    {
                        for (int px = minX; px <= maxX; px++)
                        {
                            Vector2 pt = new Vector2(px, py);
                            float d;

                            if (segLenSq < 0.0001f)
                            {
                                d = Vector2.Distance(pt, t0);
                            }
                            else
                            {
                                float t = Mathf.Clamp01(Vector2.Dot(pt - t0, seg) / segLenSq);
                                Vector2 proj = t0 + t * seg;
                                d = Vector2.Distance(pt, proj);
                            }

                            if (d < roadDistances[px, py])
                            {
                                roadDistances[px, py] = d;
                            }
                        }
                    }
                }
            }

            // 2. SIAPKAN SIGNED DISTANCE FIELD (SDF) HUTAN DENGAN MORPHOLOGICAL CLOSING
            bool hasForest = features.forestCells != null && features.forestCells.Count > 0;
            float[,] forestSDF = null;
            if (hasForest)
            {
                bool[,] forestMask = MorphologicalOperations.SetToMask(features.forestCells, mapWidth, mapHeight);
                forestSDF = ComputeSignedDistanceField(forestMask, mapWidth, mapHeight);
            }

            // 3. GENERASI WARNA SETIAP PIXEL DENGAN TRUE ANTI-ALIASING (BEBAS GRADASI WARNA)
            Color32 c32Area1 = cArea1;
            Color32 c32Area2 = cArea2;
            Color32 c32Area3 = cArea3;
            Color32 c32Forest = cForest;
            Color32 c32Path = cPath;

            float pixelsPerGrid = (float)texWidth / (mapWidth - 1);

            for (int py = 0; py < texHeight; py++)
            {
                float gz = ((float)py / (texHeight - 1)) * (mapHeight - 1);

                for (int px = 0; px < texWidth; px++)
                {
                    float gx = ((float)px / (texWidth - 1)) * (mapWidth - 1);
                    Vector2 gridCoord = new Vector2(gx, gz);

                    // A. Tentukan Area (0, 1, 2) dengan Domain Warping pada koordinat kontinu
                    int areaId = AreaPartitioner.GetAreaAt(gridCoord, partition.seeds, config, partition.warpOffsets);
                    Color baseCol = areaId == 0 ? cArea1 : (areaId == 1 ? cArea2 : cArea3);
                    if (areaId == fungiAreaId)
                        baseCol = Color.Lerp(baseCol, baseCol * fungiForestColor, 0.16f);
                    Color finalColor = baseCol;

                    // B. Evaluasi Hutan: True Anti-Aliasing (1.5 pixel edge, 100% Solid Green di dalam, Bebas Gradasi Lumpur)
                    if (hasForest)
                    {
                        // Domain warping organik pada koordinat sampel hutan agar bentuk tepiannya meliuk alami (bukan kotak grid)
                        float fwX = (Mathf.PerlinNoise(gx * 0.14f + 73.1f, gz * 0.14f + 19.4f) * 2f - 1f) * 1.2f;
                        float fwZ = (Mathf.PerlinNoise(gx * 0.14f + 41.8f, gz * 0.14f + 85.2f) * 2f - 1f) * 1.2f;

                        float sdfGrid = SampleSDFBilinear(forestSDF, gx + fwX, gz + fwZ, mapWidth, mapHeight);
                        float sdfPixels = sdfGrid * pixelsPerGrid;

                        // Anti-Aliasing tajam selebar 1.5 pixel di batas terluar hutan:
                        // sdfPixels <= -0.75px: 100% hijau solid murni (tidak tembus/tidak pudar)
                        // sdfPixels >= +0.75px: 100% warna area dasar
                        // [-0.75px, +0.75px]: transisi sub-pixel mulus anti jaggies
                        if (sdfPixels <= 0.75f)
                        {
                            float forestAlpha = areaId == loveBombAreaId
                                ? Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(-0.75f, 0.75f, sdfPixels))
                                : Mathf.SmoothStep(0.75f, -0.75f, sdfPixels);
                            Color forestSurface = areaId == fungiAreaId ? fungiForestColor :
                                areaId == loveBombAreaId ? loveBombForestColor :
                                areaId == goblinAreaId ? goblinForestColor : cForest;
                            finalColor = Color.Lerp(finalColor, forestSurface, forestAlpha);
                        }
                    }

                    if (areaId == loveBombAreaId)
                    {
                        float patches = Mathf.PerlinNoise(gx * 0.39f, gz * 0.39f);
                        float blades = Mathf.PerlinNoise(gx * 8f, gz * 8f);
                        finalColor *= 0.88f + patches * 0.18f + blades * 0.08f;
                        finalColor.a = 1f;
                    }
                    else if (areaId == goblinAreaId)
                    {
                        float macro = Mathf.PerlinNoise(gx * 0.14f + 11.3f, gz * 0.14f + 5.7f);
                        float patches = Mathf.PerlinNoise(gx * 0.42f + 40.2f, gz * 0.42f + 27.9f);
                        float detail = Mathf.PerlinNoise(gx * 1.8f + 4.4f, gz * 1.8f + 18.6f);
                        float grain = Mathf.PerlinNoise(gx * 7.5f + 22.1f, gz * 7.5f + 9.8f);
                        float ripple = Mathf.Sin(
                            (gx * 1.05f + gz * 0.35f) +
                            Mathf.PerlinNoise(gx * 0.20f + 9.1f, gz * 0.20f + 3.8f) * 5f) * 0.5f + 0.5f;
                        float shade = 0.75f + macro * 0.34f + patches * 0.16f +
                                      (detail - 0.5f) * 0.10f + (ripple - 0.5f) * 0.09f +
                                      (grain - 0.5f) * 0.08f;
                        finalColor *= Mathf.Clamp(shade, 0.58f, 1.18f);

                        float pebble = Mathf.PerlinNoise(gx * 12.5f + 33.7f, gz * 12.5f + 7.2f);
                        if (pebble > 0.77f)
                            finalColor *= Mathf.Lerp(1f, 0.78f, Mathf.InverseLerp(0.77f, 0.83f, pebble));

                        float crackedMask = Mathf.SmoothStep(0.40f, 0.68f,
                            Mathf.PerlinNoise(gx * 0.23f + 61.1f, gz * 0.23f + 14.8f));
                        if (crackedMask > 0.001f)
                        {
                            float ridgeA = Mathf.Abs(Mathf.PerlinNoise(gx * 2.7f + 3.2f, gz * 2.7f + 8.4f) * 2f - 1f);
                            float ridgeB = Mathf.Abs(Mathf.PerlinNoise(gx * 5.4f + 17.1f, gz * 5.4f + 22.6f) * 2f - 1f);
                            float crack = Mathf.SmoothStep(0.22f, 0.05f, Mathf.Min(ridgeA, ridgeB));
                            Color crackedBase = finalColor * new Color(0.82f, 0.72f, 0.56f, 1f);
                            Color crackColor = finalColor * new Color(0.32f, 0.26f, 0.18f, 1f);
                            Color patchCol = Color.Lerp(crackedBase, crackColor, crack);
                            finalColor = Color.Lerp(finalColor, patchCol, crackedMask);
                        }
                        finalColor.a = 1f;
                    }

                    // C. Evaluasi Jalan dengan Kurva Halus & Anti-Aliasing (1.5 pixel)
                    float roadDist = roadDistances[px, py];
                    if (areaId == goblinAreaId && roadDist <= roadRadiusPixels + 8f)
                    {
                        float dustAlpha = Mathf.InverseLerp(roadRadiusPixels + 8f, roadRadiusPixels + 0.5f, roadDist);
                        Color dustColor = Color.Lerp(finalColor, cPath, 0.32f);
                        finalColor = Color.Lerp(finalColor, dustColor, Mathf.SmoothStep(0f, 1f, dustAlpha) * 0.55f);
                    }
                    if (roadDist <= roadRadiusPixels + 1.0f)
                    {
                        float roadAlpha = Mathf.SmoothStep(roadRadiusPixels + 0.75f, roadRadiusPixels - 0.75f, roadDist);
                        Color roadColor = areaId == goblinAreaId ? Color.Lerp(cPath, finalColor, 0.25f) : cPath;
                        finalColor = Color.Lerp(finalColor, roadColor, roadAlpha);
                    }

                    pixels[py * texWidth + px] = finalColor;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        /// <summary>
        /// Menghitung Signed Distance Field (SDF) 2D pada grid menggunakan algoritma 2-pass Chamfer Distance Transform.
        /// Nilai negatif = di dalam hutan. Nilai positif = di luar hutan. Nilai 0 = tepat di perbatasan.
        /// </summary>
        private static float[,] ComputeSignedDistanceField(bool[,] mask, int width, int height)
        {
            float[,] distOutside = new float[width, height];
            float[,] distInside = new float[width, height];

            const float INF = 9999f;
            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (mask[x, z])
                    {
                        distOutside[x, z] = 0f;
                        distInside[x, z] = INF;
                    }
                    else
                    {
                        distOutside[x, z] = INF;
                        distInside[x, z] = 0f;
                    }
                }
            }

            RunChamferPasses(distOutside, width, height);
            RunChamferPasses(distInside, width, height);

            float[,] sdf = new float[width, height];
            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    // Di dalam hutan: distOutside = 0 -> sdf bernilai negatif (-distInside)
                    // Di luar hutan: distInside = 0 -> sdf bernilai positif (+distOutside)
                    sdf[x, z] = distOutside[x, z] - distInside[x, z];
                }
            }

            return sdf;
        }

        private static void RunChamferPasses(float[,] dist, int width, int height)
        {
            // Pass 1: Kiri-Atas ke Kanan-Bawah
            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    float d = dist[x, z];
                    if (x > 0) d = Mathf.Min(d, dist[x - 1, z] + 1.0f);
                    if (z > 0) d = Mathf.Min(d, dist[x, z - 1] + 1.0f);
                    if (x > 0 && z > 0) d = Mathf.Min(d, dist[x - 1, z - 1] + 1.4142f);
                    if (x < width - 1 && z > 0) d = Mathf.Min(d, dist[x + 1, z - 1] + 1.4142f);
                    dist[x, z] = d;
                }
            }

            // Pass 2: Kanan-Bawah ke Kiri-Atas
            for (int z = height - 1; z >= 0; z--)
            {
                for (int x = width - 1; x >= 0; x--)
                {
                    float d = dist[x, z];
                    if (x < width - 1) d = Mathf.Min(d, dist[x + 1, z] + 1.0f);
                    if (z < height - 1) d = Mathf.Min(d, dist[x, z + 1] + 1.0f);
                    if (x < width - 1 && z < height - 1) d = Mathf.Min(d, dist[x + 1, z + 1] + 1.4142f);
                    if (x > 0 && z < height - 1) d = Mathf.Min(d, dist[x - 1, z + 1] + 1.4142f);
                    dist[x, z] = d;
                }
            }
        }

        private static float SampleSDFBilinear(float[,] sdf, float gx, float gz, int width, int height)
        {
            gx = Mathf.Clamp(gx, 0f, width - 1.001f);
            gz = Mathf.Clamp(gz, 0f, height - 1.001f);

            int x0 = Mathf.FloorToInt(gx);
            int z0 = Mathf.FloorToInt(gz);
            int x1 = Mathf.Min(x0 + 1, width - 1);
            int z1 = Mathf.Min(z0 + 1, height - 1);

            float tx = gx - x0;
            float tz = gz - z0;

            float s00 = sdf[x0, z0];
            float s10 = sdf[x1, z0];
            float s01 = sdf[x0, z1];
            float s11 = sdf[x1, z1];

            float s0 = Mathf.Lerp(s00, s10, tx);
            float s1 = Mathf.Lerp(s01, s11, tx);

            return Mathf.Lerp(s0, s1, tz);
        }
    }
}
