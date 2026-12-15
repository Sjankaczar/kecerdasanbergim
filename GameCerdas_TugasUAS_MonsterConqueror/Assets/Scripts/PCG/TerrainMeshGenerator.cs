using System.Collections.Generic;
using UnityEngine;

namespace MonsterConqueror.PCG
{
    /// <summary>
    /// Menghasilkan Procedural Continuous 3D Mesh untuk medan tanah yang miring dan mulus.
    /// Dilengkapi:
    /// 1. Vertex Jittering pada sumbu X & Z agar kontur topologi tidak berupa grid bujur sangkar kaku.
    /// 2. Integrasi Tekstur Permukaan Prosedural Resolusi Tinggi (TerrainTextureGenerator)
    ///    yang mengeliminasi 100% pola tangga/pixel kotak pada jalan, hutan, dan batas area.
    /// 3. Menghasilkan MeshCollider satu kesatuan untuk physics dan NavMesh baking.
    /// </summary>
    public static class TerrainMeshGenerator
    {
        public static GameObject CreateTerrainObject(
            float[,] heightmap,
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
            Color goblinForestColor,
            Transform parent)
        {
            int width = heightmap.GetLength(0);
            int height = heightmap.GetLength(1);
            float tileSize = config.tileSize;

            GameObject terrainObj = new GameObject("Procedural_Terrain");
            terrainObj.transform.SetParent(parent, false);
            terrainObj.transform.localPosition = Vector3.zero;

            MeshFilter meshFilter = terrainObj.AddComponent<MeshFilter>();
            MeshRenderer meshRenderer = terrainObj.AddComponent<MeshRenderer>();
            MeshCollider meshCollider = terrainObj.AddComponent<MeshCollider>();

            Mesh mesh = new Mesh();
            mesh.name = "ContinuousTerrainMesh";

            Vector3[] vertices = new Vector3[width * height];
            Vector2[] uvs = new Vector2[width * height];

            // 1. GENERASI TITIK VERTEX DENGAN X & Z JITTERING
            float maxJitter = config.vertexJitterStrength * tileSize;

            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    int index = z * width + x;

                    float jx = 0f;
                    float jz = 0f;

                    // Jangan jitter tepi luar agar batas map tetap lurus dan rapi
                    if (x > 0 && x < width - 1 && z > 0 && z < height - 1)
                    {
                        jx = (Mathf.PerlinNoise(x * 0.18f + 14.2f, z * 0.18f + 32.7f) * 2f - 1f) * maxJitter;
                        jz = (Mathf.PerlinNoise(x * 0.18f + 71.9f, z * 0.18f + 55.4f) * 2f - 1f) * maxJitter;

                        // Redam jitter di badan jalan agar geometri jalan tetap rata dan stabil
                        if (features != null && features.IsPointOnRoad(new Vector2(x, z), config.pathWidth * 0.5f + 0.6f))
                        {
                            jx *= 0.1f;
                            jz *= 0.1f;
                        }
                    }

                    float worldX = (x * tileSize) + jx;
                    float worldZ = (z * tileSize) + jz;
                    float worldY = heightmap[x, z];

                    vertices[index] = new Vector3(worldX, worldY, worldZ);
                    uvs[index] = new Vector2((float)x / (width - 1), (float)z / (height - 1));
                }
            }

            // 2. GENERASI SEGITIGA (TRIANGLES)
            int numQuads = (width - 1) * (height - 1);
            int[] triangles = new int[numQuads * 6];
            int triIndex = 0;

            for (int z = 0; z < height - 1; z++)
            {
                for (int x = 0; x < width - 1; x++)
                {
                    int iBottomLeft = z * width + x;
                    int iBottomRight = z * width + (x + 1);
                    int iTopLeft = (z + 1) * width + x;
                    int iTopRight = (z + 1) * width + (x + 1);

                    // Alternating diagonals agar orientasi segitiga alami dan tidak bergaris miring searah
                    bool flip = ((x + z) % 2 == 0);
                    if (flip)
                    {
                        triangles[triIndex++] = iBottomLeft;
                        triangles[triIndex++] = iTopLeft;
                        triangles[triIndex++] = iTopRight;

                        triangles[triIndex++] = iBottomLeft;
                        triangles[triIndex++] = iTopRight;
                        triangles[triIndex++] = iBottomRight;
                    }
                    else
                    {
                        triangles[triIndex++] = iBottomLeft;
                        triangles[triIndex++] = iTopLeft;
                        triangles[triIndex++] = iBottomRight;

                        triangles[triIndex++] = iBottomRight;
                        triangles[triIndex++] = iTopLeft;
                        triangles[triIndex++] = iTopRight;
                    }
                }
            }

            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;

            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            meshFilter.sharedMesh = mesh;
            meshCollider.sharedMesh = mesh;

            // 3. GENERASI TEKSTUR PERMUKAAN RESOLUSI TINGGI
            // Menggambar batas wilayah 3 area, hutan tertutup, dan jalan setapak secara kontinu anti-aliased
            Texture2D surfaceTexture = TerrainTextureGenerator.GenerateSurfaceTexture(
                width,
                height,
                partition,
                features,
                config,
                cArea1,
                cArea2,
                cArea3,
                cForest,
                cPath,
                fungiAreaId,
                fungiForestColor,
                loveBombAreaId,
                loveBombForestColor,
                goblinAreaId,
                goblinForestColor
            );

            // Pasang shader URP Lit atau Standard
            Shader terrainShader = Shader.Find("Universal Render Pipeline/Lit");
            if (terrainShader == null) terrainShader = Shader.Find("Standard");

            Material terrainMaterial = new Material(terrainShader);
            terrainMaterial.name = "Mat_Procedural_Terrain_Surface";

            if (terrainMaterial.HasProperty("_BaseMap"))
            {
                terrainMaterial.SetTexture("_BaseMap", surfaceTexture);
            }
            if (terrainMaterial.HasProperty("_MainTex"))
            {
                terrainMaterial.SetTexture("_MainTex", surfaceTexture);
            }

            if (terrainMaterial.HasProperty("_Smoothness"))
            {
                terrainMaterial.SetFloat("_Smoothness", 0.05f); // Matte terrain
            }

            meshRenderer.sharedMaterial = terrainMaterial;

            return terrainObj;
        }
    }
}
