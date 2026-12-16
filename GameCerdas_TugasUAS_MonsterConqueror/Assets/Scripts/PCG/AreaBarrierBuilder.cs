using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MonsterConqueror.PCG
{
    /// <summary>
    /// Membuat dinding hologram transparan di sepanjang perbatasan 3 area.
    /// Garis batas diambil dari evaluasi kontinu <see cref="AreaPartitioner"/> (Voronoi + Domain Warping)
    /// memakai Marching Squares + pencarian biner. Dengan begitu dinding mengikuti lengkungan batas
    /// wilayah yang mulus, bukan tangga grid kasar.
    /// Dinding visual memakai satu mesh gabungan (1 draw call) dan shader "Area Barrier Hologram".
    /// Barrier selalu menutup penuh perbatasan, termasuk saat memotong jalan penghubung antar area.
    /// </summary>
    public static class AreaBarrierBuilder
    {
        private struct Crossing
        {
            public Vector2 point;
            public int areaA;
            public int areaB;
        }

        private const float ColliderThickness = 0.3f;

        public static GameObject Build(
            AreaPartitioner.PartitionResult partition,
            float[,] heightmap,
            WorldConfig config,
            Transform parent,
            Material overrideMaterial = null, int first = 0, int second = 1)
        {
            if (partition.areaMap == null || heightmap == null || config == null)
                return null;
            if (!config.spawnAreaBarriers)
                return null;

            int width = partition.areaMap.GetLength(0);
            int height = partition.areaMap.GetLength(1);
            if (width < 2 || height < 2)
                return null;

            Shader shader = null;
            if (overrideMaterial == null)
            {
                shader = Resources.Load<Shader>("AreaBarrierHologram");
                if (shader == null)
                    shader = Shader.Find("MonsterConqueror/Area Barrier Hologram");
                if (shader == null)
                {
                    Debug.LogWarning("[AreaBarrierBuilder] Shader hologram tidak ditemukan, barrier dilewati.");
                    return null;
                }
            }

            List<Vector3> vertices = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> triangles = new List<int>();

            List<Vector3> colliderVertices = new List<Vector3>();
            List<int> colliderTriangles = new List<int>();

            int segmentCount = 0;

            // Cache area untuk setiap titik sudut grid (lattice) agar tidak dihitung berulang kali.
            int[,] cornerAreas = new int[width, height];
            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    cornerAreas[x, z] = AreaPartitioner.GetAreaAt(
                        new Vector2(x, z), partition.seeds, config, partition.warpOffsets);
                }
            }

            for (int z = 0; z < height - 1; z++)
            {
                for (int x = 0; x < width - 1; x++)
                {
                    int a00 = cornerAreas[x, z];
                    int a10 = cornerAreas[x + 1, z];
                    int a11 = cornerAreas[x + 1, z + 1];
                    int a01 = cornerAreas[x, z + 1];

                    if (a00 == a10 && a10 == a11 && a11 == a01)
                        continue;

                    Vector2 p00 = new Vector2(x, z);
                    Vector2 p10 = new Vector2(x + 1, z);
                    Vector2 p11 = new Vector2(x + 1, z + 1);
                    Vector2 p01 = new Vector2(x, z + 1);

                    List<Crossing> crossings = new List<Crossing>(4);
                    AddCrossing(crossings, p00, a00, p10, a10, partition, config);
                    AddCrossing(crossings, p10, a10, p11, a11, partition, config);
                    AddCrossing(crossings, p11, a11, p01, a01, partition, config);
                    AddCrossing(crossings, p01, a01, p00, a00, partition, config);

                    switch (crossings.Count)
                    {
                        case 0:
                            break;

                        case 2:
                            AddWall(crossings[0], crossings[1].point);
                            break;

                        case 3:
                        {
                            // Tiga area bertemu di dalam sel -> sambungkan ke titik pertemuan (triple point).
                            Vector2 triplePoint = (crossings[0].point + crossings[1].point + crossings[2].point) / 3f;
                            AddWall(crossings[0], triplePoint);
                            AddWall(crossings[1], triplePoint);
                            AddWall(crossings[2], triplePoint);
                            break;
                        }

                        case 4:
                        {
                            // Kasus saddle: pilih pasangan yang menghasilkan total panjang paling pendek.
                            float pairingA =
                                (crossings[0].point - crossings[1].point).sqrMagnitude +
                                (crossings[2].point - crossings[3].point).sqrMagnitude;
                            float pairingB =
                                (crossings[1].point - crossings[2].point).sqrMagnitude +
                                (crossings[3].point - crossings[0].point).sqrMagnitude;

                            if (pairingA <= pairingB)
                            {
                                AddWall(crossings[0], crossings[1].point);
                                AddWall(crossings[2], crossings[3].point);
                            }
                            else
                            {
                                AddWall(crossings[1], crossings[2].point);
                                AddWall(crossings[3], crossings[0].point);
                            }
                            break;
                        }

                        default:
                        {
                            // Fallback aman untuk kasus yang sangat jarang.
                            for (int i = 0; i + 1 < crossings.Count; i += 2)
                                AddWall(crossings[i], crossings[i + 1].point);
                            break;
                        }
                    }
                }
            }

            void AddWall(Crossing edge, Vector2 b)
            {
                if (Mathf.Min(edge.areaA, edge.areaB) != first ||
                    Mathf.Max(edge.areaA, edge.areaB) != second) return;
                Vector2 a = edge.point;
                if ((a - b).sqrMagnitude < 0.0001f)
                    return;

                AddWallQuad(vertices, normals, uvs, triangles, a, b, heightmap, config);
                segmentCount++;

                if (config.areaBarrierBlocksMovement)
                    AddWallColliderBox(colliderVertices, colliderTriangles, a, b, heightmap, config);
            }

            if (segmentCount == 0)
                return null;

            Material material = overrideMaterial;
            if (material == null)
            {
                material = new Material(shader);
                material.name = "Mat_AreaBarrier_Hologram";
                material.SetColor("_BaseColor", config.areaBarrierColor);
                material.renderQueue = 3000;
            }

            GameObject root = new GameObject($"Gate_{first}_{second}");
            root.transform.SetParent(parent, false);

            GameObject visual = new GameObject("Area_Barriers_Mesh");
            visual.transform.SetParent(root.transform, false);

            Mesh mesh = new Mesh();
            mesh.name = "AreaBarrierMesh";
            if (vertices.Count > 65000)
                mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();

            MeshRenderer meshRenderer = visual.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.lightProbeUsage = LightProbeUsage.Off;
            meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            meshRenderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;

            visual.AddComponent<MeshFilter>().sharedMesh = mesh;

            if (config.areaBarrierBlocksMovement)
            {
                GameObject collision = new GameObject("Area_Barriers_Collision");
                collision.transform.SetParent(root.transform, false);

                Mesh colliderMesh = new Mesh();
                colliderMesh.name = "AreaBarrierColliderMesh";
                if (colliderVertices.Count > 65000)
                    colliderMesh.indexFormat = IndexFormat.UInt32;
                colliderMesh.SetVertices(colliderVertices);
                colliderMesh.SetTriangles(colliderTriangles, 0);
                colliderMesh.RecalculateBounds();

                MeshCollider meshCollider = collision.AddComponent<MeshCollider>();
                meshCollider.sharedMesh = colliderMesh;
                meshCollider.convex = false;
            }

            Debug.Log($"[AreaBarrierBuilder] {segmentCount} panel dinding hologram dibuat di perbatasan 3 area.");
            return root;
        }

        private static void AddCrossing(
            List<Crossing> crossings,
            Vector2 a,
            int areaA,
            Vector2 b,
            int areaB,
            AreaPartitioner.PartitionResult partition,
            WorldConfig config)
        {
            if (areaA == areaB)
                return;

            float lo = 0f;
            float hi = 1f;
            for (int i = 0; i < 12; i++)
            {
                float mid = (lo + hi) * 0.5f;
                int areaMid = AreaPartitioner.GetAreaAt(
                    Vector2.Lerp(a, b, mid), partition.seeds, config, partition.warpOffsets);
                if (areaMid == areaA)
                    lo = mid;
                else
                    hi = mid;
            }

            crossings.Add(new Crossing
            {
                point = Vector2.Lerp(a, b, (lo + hi) * 0.5f),
                areaA = areaA,
                areaB = areaB
            });
        }

        private static void AddWallQuad(
            List<Vector3> vertices,
            List<Vector3> normals,
            List<Vector2> uvs,
            List<int> triangles,
            Vector2 a,
            Vector2 b,
            float[,] heightmap,
            WorldConfig config)
        {
            float tileSize = config.tileSize;
            float hA = HeightmapGenerator.GetInterpolatedHeight(heightmap, a.x, a.y);
            float hB = HeightmapGenerator.GetInterpolatedHeight(heightmap, b.x, b.y);

            // Tanam sedikit ke bawah tanah agar tidak ada celah akibat kontur mesh yang tidak rata.
            float bottomA = hA - config.areaBarrierEmbedDepth;
            float bottomB = hB - config.areaBarrierEmbedDepth;
            float topA = hA + config.areaBarrierHeight;
            float topB = hB + config.areaBarrierHeight;

            Vector3 paBottom = new Vector3(a.x * tileSize, bottomA, a.y * tileSize);
            Vector3 paTop = new Vector3(a.x * tileSize, topA, a.y * tileSize);
            Vector3 pbTop = new Vector3(b.x * tileSize, topB, b.y * tileSize);
            Vector3 pbBottom = new Vector3(b.x * tileSize, bottomB, b.y * tileSize);

            Vector3 along = pbBottom - paBottom;
            along.y = 0f;
            Vector3 side = Vector3.Cross(Vector3.up, along).normalized;

            int start = vertices.Count;
            vertices.Add(paBottom);
            vertices.Add(paTop);
            vertices.Add(pbTop);
            vertices.Add(pbBottom);

            normals.Add(side);
            normals.Add(side);
            normals.Add(side);
            normals.Add(side);

            // uv.x = tinggi ternormalisasi (0 dasar, 1 puncak) dipakai shader untuk fade/rim.
            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(1f, 0f));
            uvs.Add(new Vector2(1f, 1f));
            uvs.Add(new Vector2(0f, 1f));

            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);

            triangles.Add(start);
            triangles.Add(start + 2);
            triangles.Add(start + 3);
        }

        private static void AddWallColliderBox(
            List<Vector3> vertices,
            List<int> triangles,
            Vector2 a,
            Vector2 b,
            float[,] heightmap,
            WorldConfig config)
        {
            float tileSize = config.tileSize;
            float hA = HeightmapGenerator.GetInterpolatedHeight(heightmap, a.x, a.y);
            float hB = HeightmapGenerator.GetInterpolatedHeight(heightmap, b.x, b.y);

            float bottomA = hA - config.areaBarrierEmbedDepth;
            float bottomB = hB - config.areaBarrierEmbedDepth;
            float topA = hA + config.areaBarrierHeight;
            float topB = hB + config.areaBarrierHeight;

            Vector3 paBottom = new Vector3(a.x * tileSize, bottomA, a.y * tileSize);
            Vector3 pbBottom = new Vector3(b.x * tileSize, bottomB, b.y * tileSize);

            Vector3 along = pbBottom - paBottom;
            along.y = 0f;
            // Orient the box faces outward so controllers hit the entry face on either side.
            Vector3 side = Vector3.Cross(along, Vector3.up).normalized * (ColliderThickness * 0.5f);

            int start = vertices.Count;

            // 0..3 dasar, 4..7 puncak
            vertices.Add(paBottom - side);
            vertices.Add(paBottom + side);
            vertices.Add(pbBottom - side);
            vertices.Add(pbBottom + side);
            vertices.Add(new Vector3(paBottom.x - side.x, topA, paBottom.z - side.z));
            vertices.Add(new Vector3(paBottom.x + side.x, topA, paBottom.z + side.z));
            vertices.Add(new Vector3(pbBottom.x - side.x, topB, pbBottom.z - side.z));
            vertices.Add(new Vector3(pbBottom.x + side.x, topB, pbBottom.z + side.z));

            // Bawah
            AddTriangle(triangles, start + 0, start + 2, start + 3);
            AddTriangle(triangles, start + 0, start + 3, start + 1);
            // Atas
            AddTriangle(triangles, start + 4, start + 5, start + 7);
            AddTriangle(triangles, start + 4, start + 7, start + 6);
            // Sisi A
            AddTriangle(triangles, start + 0, start + 1, start + 5);
            AddTriangle(triangles, start + 0, start + 5, start + 4);
            // Sisi B
            AddTriangle(triangles, start + 2, start + 6, start + 7);
            AddTriangle(triangles, start + 2, start + 7, start + 3);
            // Sisi samping 1
            AddTriangle(triangles, start + 0, start + 4, start + 6);
            AddTriangle(triangles, start + 0, start + 6, start + 2);
            // Sisi samping 2
            AddTriangle(triangles, start + 1, start + 3, start + 7);
            AddTriangle(triangles, start + 1, start + 7, start + 5);
        }

        private static void AddTriangle(List<int> triangles, int a, int b, int c)
        {
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
        }
    }
}
