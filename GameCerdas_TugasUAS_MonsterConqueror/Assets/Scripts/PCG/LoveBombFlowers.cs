using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.Rendering;

namespace MonsterConqueror.PCG
{
    public sealed class LoveBombFlowers : MonoBehaviour
    {
        private static readonly Color32[] Palette =
        {
            new Color32(76, 146, 27, 255),
            new Color32(239, 104, 146, 255),
            new Color32(207, 53, 91, 255),
            new Color32(167, 113, 224, 255),
            new Color32(99, 159, 230, 255),
            new Color32(247, 183, 54, 255),
            new Color32(244, 232, 204, 255),
            new Color32(76, 146, 27, 255),
            new Color32(112, 181, 34, 255),
            new Color32(139, 197, 37, 255),
            new Color32(255, 211, 81, 255)
        };

        private const int FirstGrassColor = 7;
        private const int PollenColor = 10;

        private enum ClumpType
        {
            BaseGrass,
            TallGrass,
            SmallLeaf,
            FlowerBush
        }

        // Clockwise outline from the notch, in the plane of the bloom.
        private static readonly Vector2[] Heart =
        {
            new Vector2(0f, 0.22f), new Vector2(0.10f, 0.35f), new Vector2(0.24f, 0.43f),
            new Vector2(0.37f, 0.41f), new Vector2(0.46f, 0.33f), new Vector2(0.50f, 0.21f),
            new Vector2(0.48f, 0.08f), new Vector2(0.40f, -0.06f), new Vector2(0.26f, -0.21f),
            new Vector2(0f, -0.46f), new Vector2(-0.26f, -0.21f), new Vector2(-0.40f, -0.06f),
            new Vector2(-0.48f, 0.08f), new Vector2(-0.50f, 0.21f), new Vector2(-0.46f, 0.33f),
            new Vector2(-0.37f, 0.41f), new Vector2(-0.24f, 0.43f), new Vector2(-0.10f, 0.35f)
        };

        private Mesh mesh;
        private Material material;
        private Texture2D paletteTexture;

        public static void Place(GameObject terrain, AreaPartitioner.PartitionResult partition,
            WorldFeatures features, WorldConfig world, int areaId, int seed)
        {
            MeshCollider ground = terrain.GetComponent<MeshCollider>();
            Bounds bounds = ground.sharedMesh.bounds;
            System.Random random = new System.Random(seed ^ 71387);
            System.Random grassRandom = new System.Random(seed ^ 49681);
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var windWeights = new List<Vector2>();
            var triangles = new List<int>();
            int[,] areas = partition.areaMap;
            float tile = world.tileSize;
            float spacing = Mathf.Max(0.46f / tile, Mathf.Sqrt(partition.areaSizes[areaId] / 21000f));
            float clumpScale = Mathf.Max(0.84f, spacing * tile / 0.64f);
            float roadClearance = world.pathWidth * 0.5f + (0.53f * clumpScale + 0.11f) / tile;
            int columns = Mathf.FloorToInt((areas.GetLength(0) - 1) / spacing);
            int rows = Mathf.FloorToInt((areas.GetLength(1) - 1) / spacing);
            float noiseOffset = (float)random.NextDouble() * 100f;
            Transform surface = terrain.transform;
            float rayDistance = (bounds.size.y + 2f) * Mathf.Abs(surface.lossyScale.y);

            Physics.SyncTransforms();
            for (int z = 0; z < rows; z++)
            for (int x = 0; x < columns; x++)
            {
                Vector2 grid = new Vector2(x + Mathf.Lerp(0.30f, 0.70f, (float)random.NextDouble()),
                    z + Mathf.Lerp(0.30f, 0.70f, (float)random.NextDouble())) * spacing;
                Vector2Int cell = Vector2Int.RoundToInt(grid);
                if (areas[cell.x, cell.y] != areaId ||
                    features.blockedForestSpawnCells.Contains(cell) ||
                    AreaPartitioner.GetAreaAt(grid, partition.seeds, world, partition.warpOffsets) != areaId ||
                    features.IsPointOnRoad(grid, roadClearance) ||
                    features.villages.Exists(village => (grid - village.center).sqrMagnitude < village.radius * village.radius) ||
                    features.outposts.Exists(outpost => (grid - outpost.position).sqrMagnitude <
                        world.outpostFenceRadius * world.outpostFenceRadius))
                    continue;

                float patch = Mathf.PerlinNoise(grid.x * 0.28f + noiseOffset, grid.y * 0.28f);
                double choice = grassRandom.NextDouble();
                float flowerChance = Mathf.Lerp(0.07f, 0.23f, patch);
                ClumpType type = choice < flowerChance ? ClumpType.FlowerBush
                    : choice < flowerChance + Mathf.Lerp(0.08f, 0.18f, patch) ? ClumpType.TallGrass
                    : choice < 0.56 ? ClumpType.SmallLeaf : ClumpType.BaseGrass;

                Vector3 top = new Vector3(grid.x * tile, bounds.max.y + 1f, grid.y * tile);
                Ray ray = new Ray(surface.TransformPoint(top), -surface.up);
                if (!ground.Raycast(ray, out RaycastHit hit, rayDistance))
                    continue;

                Vector3 foot = surface.InverseTransformPoint(hit.point);
                int firstGrassVertex = vertices.Count;
                AddGrassClump(foot, type, clumpScale, grassRandom, vertices, uvs, triangles);
                while (windWeights.Count < firstGrassVertex)
                    windWeights.Add(Vector2.zero);
                for (int i = firstGrassVertex; i < vertices.Count; i++)
                {
                    float heightAboveRoot = Mathf.Clamp01((vertices[i].y - foot.y) / 0.45f);
                    windWeights.Add(new Vector2(heightAboveRoot * heightAboveRoot, 0f));
                }
                if (type != ClumpType.FlowerBush)
                    continue;

                int flowerCount = random.Next(2, 4);
                float heading = (float)random.NextDouble() * 2f * Mathf.PI;
                for (int flower = 0; flower < flowerCount; flower++)
                {
                    float angle = heading + 2f * Mathf.PI * flower / flowerCount;
                    float radius = clumpScale * Mathf.Lerp(0.12f, 0.21f, (float)random.NextDouble());
                    Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                    Ray flowerRay = new Ray(surface.TransformPoint(top + offset), -surface.up);
                    if (ground.Raycast(flowerRay, out RaycastHit flowerHit, rayDistance))
                        AddFlower(surface.InverseTransformPoint(flowerHit.point), random, vertices, uvs, triangles);
                }
            }

            if (vertices.Count == 0)
                return;

            GameObject flowers = new GameObject("Love_Bomb_Meadow");
            flowers.transform.SetParent(terrain.transform, false);
            flowers.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            while (windWeights.Count < vertices.Count)
                windWeights.Add(Vector2.zero);
            flowers.AddComponent<LoveBombFlowers>().SetGeometry(vertices, uvs, windWeights, triangles,
                terrain.GetComponent<MeshRenderer>().sharedMaterial);
        }

        private static void AddFlower(Vector3 foot, System.Random random,
            List<Vector3> vertices, List<Vector2> uvs, List<int> triangles)
        {
            float size = Mathf.Lerp(0.23f, 0.40f, (float)random.NextDouble());
            float height = size * Mathf.Lerp(1.0f, 1.40f, (float)random.NextDouble());
            Quaternion rotation = Quaternion.Euler(
                Mathf.Lerp(-66f, -43f, (float)random.NextDouble()),
                (float)random.NextDouble() * 360f,
                Mathf.Lerp(-20f, 20f, (float)random.NextDouble()));
            Vector3 bloom = foot + Vector3.up * (height + 0.045f);
            int stem = vertices.Count;
            vertices.Add(foot + new Vector3(-0.026f, -0.035f, -0.017f));
            vertices.Add(foot + new Vector3(0.026f, -0.035f, -0.017f));
            vertices.Add(foot + new Vector3(0f, -0.035f, 0.030f));
            vertices.Add(bloom + rotation * (new Vector3(0f, -0.36f, 0.06f) * size));
            for (int i = 0; i < 3; i++)
            {
                triangles.Add(stem + i);
                triangles.Add(stem + 3);
                triangles.Add(stem + (i + 1) % 3);
            }
            for (int i = 0; i < 4; i++)
                uvs.Add(PaletteUv(0, 0.45f));

            Vector3 leafDirection = rotation * Vector3.right;
            Vector3 leafEdge = Vector3.Cross(Vector3.up, leafDirection) * (size * 0.16f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 start = foot + Vector3.up * (side < 0 ? height * 0.32f : height * 0.48f);
                Vector3 reach = leafDirection * (size * 0.59f * side);
                AddLeaf(start, start + reach * 0.48f + Vector3.up * (size * 0.24f),
                    start + reach + Vector3.up * (size * 0.19f), leafEdge, 0.15f,
                    FirstGrassColor + 1, vertices, uvs, triangles);
            }

            int flowerColor = random.NextDouble() < 0.65
                ? random.Next(1, 3)
                : random.Next(3, FirstGrassColor);
            int front = vertices.Count;
            int back = front + 1;
            vertices.Add(bloom + rotation * (new Vector3(0f, -0.04f, -0.05f) * size));
            vertices.Add(bloom + rotation * (Vector3.back * (size * 0.27f)));
            uvs.Add(PaletteUv(flowerColor, 0f));
            uvs.Add(PaletteUv(flowerColor, 0.22f));
            for (int i = 0; i < Heart.Length; i++)
            {
                float petalHeight = Mathf.InverseLerp(-0.46f, 0.43f, Heart[i].y);
                Vector3 rim = (Vector3)Heart[i] + Vector3.forward * Mathf.Lerp(0.01f, 0.25f, petalHeight);
                vertices.Add(bloom + rotation * (rim * size));
                uvs.Add(PaletteUv(flowerColor, Mathf.Lerp(0.37f, 1f, petalHeight)));
                int current = front + 2 + i;
                int next = front + 2 + (i + 1) % Heart.Length;
                triangles.Add(front);
                triangles.Add(next);
                triangles.Add(current);
                triangles.Add(back);
                triangles.Add(current);
                triangles.Add(next);
            }
            Vector3 center = bloom + rotation * (new Vector3(0f, -0.20f, 0.045f) * size);
            Vector3 across = rotation * Vector3.right * size;
            Vector3 up = rotation * Vector3.up * size;
            Vector3 forward = rotation * Vector3.forward * size;
            for (int stamen = -1; stamen <= 1; stamen++)
            {
                Vector3 head = center + across * (stamen * 0.115f)
                    + up * (stamen == 0 ? 0.29f : 0.23f) + forward * 0.135f;
                Vector3 lower = Vector3.Lerp(center, head, 0.76f);
                AddLeaf(center, lower, head, across * 0.013f, 0.6f, PollenColor, vertices, uvs, triangles);
                Vector3 radius = across * 0.033f;
                Vector3 crown = up * 0.034f;
                AddLeaf(head - crown, head, head + crown, radius, 0.35f,
                    PollenColor, vertices, uvs, triangles);
            }
        }

        private static void AddGrassClump(Vector3 foot, ClumpType type, float clumpScale, System.Random random,
            List<Vector3> vertices, List<Vector2> uvs, List<int> triangles)
        {
            (int blades, float height, float spread, float width, float curl) profile = type switch
            {
                ClumpType.TallGrass => (5, 0.68f, 0.39f, 0.087f, 1.02f),
                ClumpType.SmallLeaf => (6, 0.22f, 0.40f, 0.14f, 1.02f),
                ClumpType.FlowerBush => (6, 0.32f, 0.43f, 0.12f, 0.94f),
                _ => (6, 0.42f, 0.44f, 0.115f, 0.88f)
            };
            float scale = clumpScale * Mathf.Lerp(0.86f, 1.15f, (float)random.NextDouble());
            float heading = (float)random.NextDouble() * 2f * Mathf.PI;
            for (int blade = 0; blade < profile.blades; blade++)
            {
                float angle = heading + 2f * Mathf.PI * (blade + (float)random.NextDouble() * 0.5f) / profile.blades;
                Vector3 outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 across = new Vector3(-outward.z, 0f, outward.x);
                float height = scale * profile.height * Mathf.Lerp(0.64f, 1f, (float)random.NextDouble());
                float bend = scale * profile.spread * Mathf.Lerp(0.72f, 1f, (float)random.NextDouble());
                float width = scale * profile.width * Mathf.Lerp(0.7f, 1f, (float)random.NextDouble());
                Vector3 start = foot + outward * (0.027f * scale) + Vector3.down * 0.035f;
                Vector3 middle = start + Vector3.up * (height * profile.curl) + outward * (bend * 0.48f);
                Vector3 tip = start + Vector3.up * height + outward * bend;
                AddLeaf(start, middle, tip, across * width, 0.24f,
                    random.Next(FirstGrassColor, PollenColor), vertices, uvs, triangles);
            }
        }

        private static void AddLeaf(Vector3 start, Vector3 middle, Vector3 tip, Vector3 halfWidth, float rootWidth,
            int color, List<Vector3> vertices, List<Vector2> uvs, List<int> triangles)
        {
            Vector3 shoulder = Vector3.Lerp(middle, tip, 0.69f);
            Vector3 ridge = middle + Vector3.Cross(halfWidth, tip - start).normalized * (halfWidth.magnitude * 0.55f);
            // Separate vertices for each side keep the normals correct with backface culling.
            for (int side = -1; side <= 1; side += 2)
            {
                int first = vertices.Count;
                Vector3 edge = halfWidth * side;
                vertices.Add(start - edge * rootWidth);
                vertices.Add(start + edge * rootWidth);
                vertices.Add(middle - edge);
                vertices.Add(middle + edge);
                vertices.Add(shoulder - edge * 0.63f);
                vertices.Add(shoulder + edge * 0.63f);
                vertices.Add(tip);
                vertices.Add(ridge);
                uvs.Add(PaletteUv(color, 0.03f));
                uvs.Add(PaletteUv(color, 0.03f));
                uvs.Add(PaletteUv(color, 0.58f));
                uvs.Add(PaletteUv(color, 0.58f));
                uvs.Add(PaletteUv(color, 0.85f));
                uvs.Add(PaletteUv(color, 0.85f));
                uvs.Add(PaletteUv(color, 1f));
                uvs.Add(PaletteUv(color, 0.73f));

                triangles.Add(first + 4);
                triangles.Add(first + 5);
                triangles.Add(first + 6);
                triangles.Add(first);
                triangles.Add(first + 1);
                triangles.Add(first + 7);
                triangles.Add(first);
                triangles.Add(first + 7);
                triangles.Add(first + 2);
                triangles.Add(first + 7);
                triangles.Add(first + 1);
                triangles.Add(first + 3);
                triangles.Add(first + 2);
                triangles.Add(first + 7);
                triangles.Add(first + 4);
                triangles.Add(first + 4);
                triangles.Add(first + 7);
                triangles.Add(first + 5);
                triangles.Add(first + 7);
                triangles.Add(first + 3);
                triangles.Add(first + 5);
            }
        }

        private static Vector2 PaletteUv(int color, float highlight)
        {
            return new Vector2((color + 0.5f) / Palette.Length, Mathf.Lerp(1f / 6f, 5f / 6f, highlight));
        }

        private void SetGeometry(List<Vector3> vertices, List<Vector2> uvs, List<Vector2> windWeights,
            List<int> triangles, Material terrainMaterial)
        {
            mesh = new Mesh { name = "Love Bomb Meadow" };
            if (vertices.Count > ushort.MaxValue)
                mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetUVs(1, windWeights);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            Bounds animatedBounds = mesh.bounds;
            animatedBounds.Expand(0.26f);
            mesh.bounds = animatedBounds;
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;

            paletteTexture = new Texture2D(Palette.Length, 3, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int i = 0; i < Palette.Length; i++)
            {
                Color baseColor = Palette[i];
                bool petal = i > 0 && i < FirstGrassColor;
                Color dark = petal ? Color.Lerp(baseColor, new Color(0.95f, 0.43f, 0.24f), 0.38f)
                    : Color.Lerp(baseColor, (Color)new Color32(50, 101, 21, 255), 0.63f);
                dark.a = 1f;
                Color light = petal || i == PollenColor ? Color.Lerp(baseColor, Color.white, 0.34f)
                    : Color.Lerp(baseColor, (Color)new Color32(164, 217, 54, 255), 0.64f);
                paletteTexture.SetPixel(i, 0, dark);
                paletteTexture.SetPixel(i, 1, baseColor);
                paletteTexture.SetPixel(i, 2, light);
            }
            paletteTexture.Apply(false, true);
            Shader windShader = Resources.Load<Shader>("LoveBombMeadowWind");
            material = windShader != null && windShader.isSupported
                ? new Material(windShader)
                : new Material(terrainMaterial);
            material.name = "Love Bomb Meadow Palette";
            material.mainTexture = paletteTexture;
            MeshRenderer renderer = gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private void OnDestroy()
        {
            if (Application.isPlaying)
            {
                Destroy(mesh);
                Destroy(material);
                Destroy(paletteTexture);
            }
            else
            {
                DestroyImmediate(mesh);
                DestroyImmediate(material);
                DestroyImmediate(paletteTexture);
            }
        }
    }
}
