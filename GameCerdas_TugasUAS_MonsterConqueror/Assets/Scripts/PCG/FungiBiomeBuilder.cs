using System.Collections.Generic;
using UnityEngine;

namespace MonsterConqueror.PCG
{
    /// <summary>Populates one existing territory with reusable fungal biome prefabs.</summary>
    public static class FungiBiomeBuilder
    {
        private static readonly Dictionary<string, Material> ArenaMaterials = new Dictionary<string, Material>();

        public static void Build(
            FungiBiomeConfig biome,
            int[,] areaMap,
            WorldFeatures features,
            float[,] heightmap,
            WorldConfig world,
            int seed,
            Transform parent)
        {
            if (biome == null || !biome.enabled || parent == null || areaMap == null || features == null)
                return;

            // Load the arena directly from Resources as a runtime-safe fallback if a
            // scene's serialized biome reference predates the custom arena assignment.
            if (biome.bossArenaEnvironment == null)
                biome.bossArenaEnvironment = Resources.Load<GameObject>("FungiBossArena_Environment");

            System.Random random = new System.Random(seed ^ 0x5F3759DF);
            Transform root = new GameObject("Fungal_Wildlands").transform;
            root.SetParent(parent, false);

            BuildVillage(biome, features, heightmap, world, random, root);
            BuildOutposts(biome, features, heightmap, world, random, root);
            ScatterForest(biome, areaMap, features, heightmap, world, random, root);
        }

        private static void BuildVillage(FungiBiomeConfig biome, WorldFeatures features, float[,] heights,
            WorldConfig world, System.Random random, Transform parent)
        {
            VillageData village = FindVillage(features, biome.territoryAreaId);
            if (village == null) return;

            Transform root = new GameObject("Fungal_Central_Village").transform;
            root.SetParent(parent, false);
            for (int i = 0; i < village.buildingPositions.Count; i++)
            {
                Vector2Int cell = village.buildingPositions[i];
                if (biome.bossArenaEnvironment != null &&
                    Vector2.Distance(cell, village.center) * world.tileSize < 12f)
                    continue;
                GameObject prefab = Pick(biome.villageHuts, random);
                if (prefab == null) continue;
                Vector3 point = GridPoint(cell.x, cell.y, heights, world);
                Place(prefab, point, Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f), root,
                    Scale(random, biome, 0.88f, 1.08f));
            }

            if (biome.bossArenaEnvironment == null && biome.chieftainHouse != null)
            {
                Vector2Int houseCell = village.center + new Vector2Int(5, 5);
                houseCell.x = Mathf.Clamp(houseCell.x, 2, heights.GetLength(0) - 3);
                houseCell.y = Mathf.Clamp(houseCell.y, 2, heights.GetLength(1) - 3);
                Vector3 housePoint = GridPoint(houseCell.x, houseCell.y, heights, world);
                Place(biome.chieftainHouse, housePoint, Quaternion.Euler(0f, 45f, 0f), root, 1f);
            }

            BuildVillageLandmarks(biome, village, features, heights, world, random, root);

            if (biome.bossArenaEnvironment == null)
            {
                PlaceVillagePerimeter(biome, village, features, heights, world, random, root);
                PlaceVillageLanterns(biome, village, heights, world, random, root);
            }
        }

        private static void BuildVillageLandmarks(FungiBiomeConfig biome, VillageData village, WorldFeatures features, float[,] heights,
            WorldConfig world, System.Random random, Transform parent)
        {
            Vector2Int center = village.center;
            if (biome.bossArenaEnvironment != null)
            {
                Vector3 arenaPoint = GridPoint(center.x, center.y, heights, world);
                GameObject arena = Place(biome.bossArenaEnvironment, arenaPoint, Quaternion.identity, parent, 1f);
                if (arena != null)
                {
                    arena.name = "Fungi_Boss_Arena_Environment";
                    ApplyArenaMaterialsAndColliders(arena);
                }
                features.hasFungiArena = true;
                features.fungiArenaBossPosition = arenaPoint + Vector3.up * 0.1f;
                return;
            }

            // Keep the arena centre open for the boss. Existing public CC0 props mark its perimeter.
            if (biome.arenaPaving != null)
            {
                for (int z = -3; z <= 3; z++)
                for (int x = -3; x <= 3; x++)
                {
                    if (x * x + z * z > 12) continue;
                    Vector3 point = GridPoint(center.x + x, center.y + z, heights, world);
                    Place(biome.arenaPaving, point, Quaternion.Euler(0f, ((x + z) & 3) * 90f, 0f), parent,
                        Mathf.Max(0.7f, world.tileSize * 0.9f));
                }

                features.hasFungiArena = true;
                features.fungiArenaBossPosition = GridPoint(center.x, center.y, heights, world) + Vector3.up * 0.05f;
            }

            // CC0 crystal clusters form four visible fungal pylons around the open combat floor.
            PlaceLandmark(biome.crystals, center + new Vector2Int(0, 5), heights, world, random, parent, 1.35f);
            PlaceLandmark(biome.crystals, center + new Vector2Int(5, 0), heights, world, random, parent, 1.35f);
            PlaceLandmark(biome.crystals, center + new Vector2Int(0, -5), heights, world, random, parent, 1.35f);
            PlaceLandmark(biome.crystals, center + new Vector2Int(-5, 0), heights, world, random, parent, 1.35f);

            if (biome.fountain != null)
                Place(biome.fountain, GridPoint(center.x + 7, center.y, heights, world), Quaternion.identity, parent, 0.9f);

            PlaceLandmark(biome.benches, center + new Vector2Int(0, 7), heights, world, random, parent, 0.9f);
            PlaceLandmark(biome.benches, center + new Vector2Int(0, -7), heights, world, random, parent, 0.9f);

            if (biome.sporeVfx != null)
            {
                GameObject spores = Place(biome.sporeVfx, GridPoint(center.x, center.y, heights, world),
                    Quaternion.identity, parent, 1f);
                if (spores != null) spores.name = "Fungal_Spore_Mist_Village";
            }
        }

        private static void PlaceLandmark(GameObject[] prefabs, Vector2Int cell, float[,] heights, WorldConfig world,
            System.Random random, Transform parent, float scale)
        {
            GameObject prefab = Pick(prefabs, random);
            if (prefab == null) return;
            Place(prefab, GridPoint(cell.x, cell.y, heights, world), RandomRotation(random), parent, scale);
        }

        private static void PlaceVillagePerimeter(FungiBiomeConfig biome, VillageData village, WorldFeatures features,
            float[,] heights, WorldConfig world, System.Random random, Transform parent)
        {
            GameObject fence = Pick(biome.rootFences, random);
            if (fence == null) return;
            int radius = Mathf.CeilToInt(village.radius + 2f);
            int segmentsPerSide = radius;
            Vector2 entrance = DirectionToNearestRoad(village.center, features);
            const int entranceHalfWidth = 1;

            for (int side = 0; side < 4; side++)
            {
                Vector2 normal = side == 0 ? Vector2.right : side == 1 ? Vector2.left :
                    side == 2 ? Vector2.up : Vector2.down;
                bool gateSide = Vector2.Dot(normal, entrance) > 0.65f;
                for (int i = 0; i < segmentsPerSide; i++)
                {
                    if (gateSide && Mathf.Abs(i - (segmentsPerSide - 1) * 0.5f) <= entranceHalfWidth)
                        continue;
                    float along = -radius + (i + 0.5f) * (radius * 2f / segmentsPerSide);
                    Vector2 offset = side < 2 ? new Vector2(normal.x * radius, along) : new Vector2(along, normal.y * radius);
                    int x = village.center.x + Mathf.RoundToInt(offset.x);
                    int z = village.center.y + Mathf.RoundToInt(offset.y);
                    Vector3 point = GridPoint(x, z, heights, world);
                    Quaternion rotation = side < 2 ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);
                    float panelScale = Mathf.Max(0.7f, world.tileSize * 2f / 2.2f);
                    Place(fence, point, rotation, parent, panelScale);
                }
            }

            if (biome.gate != null)
            {
                int gx = village.center.x + Mathf.RoundToInt(entrance.x * radius);
                int gz = village.center.y + Mathf.RoundToInt(entrance.y * radius);
                Place(biome.gate, GridPoint(gx, gz, heights, world),
                    Quaternion.Euler(0f, Mathf.Atan2(entrance.x, entrance.y) * Mathf.Rad2Deg, 0f), parent, 1f);
            }
        }

        private static Vector2 DirectionToNearestRoad(Vector2Int center, WorldFeatures features)
        {
            Vector2 nearest = new Vector2(center.x, center.y);
            float bestDistance = float.MaxValue;
            foreach (List<Vector2> line in features.roadPolylines)
            {
                foreach (Vector2 point in line)
                {
                    float distance = (point - new Vector2(center.x, center.y)).sqrMagnitude;
                    if (distance > 0.25f && distance < bestDistance)
                    {
                        nearest = point;
                        bestDistance = distance;
                    }
                }
            }
            Vector2 direction = (nearest - new Vector2(center.x, center.y)).normalized;
            return direction.sqrMagnitude < 0.01f ? Vector2.up : direction;
        }

        private static void PlaceVillageLanterns(FungiBiomeConfig biome, VillageData village, float[,] heights,
            WorldConfig world, System.Random random, Transform parent)
        {
            if (biome.lanterns == null || biome.lanterns.Length == 0) return;
            // Keep the village centre open as a readable combat arena.
            for (int i = 0; i < 4; i++)
            {
                float angle = (i * 90f + 45f) * Mathf.Deg2Rad;
                int x = Mathf.RoundToInt(village.center.x + Mathf.Cos(angle) * 8f);
                int z = Mathf.RoundToInt(village.center.y + Mathf.Sin(angle) * 8f);
                Place(Pick(biome.lanterns, random), GridPoint(x, z, heights, world),
                    Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f), parent, 1f);
            }
        }

        private static void BuildOutposts(FungiBiomeConfig biome, WorldFeatures features, float[,] heights,
            WorldConfig world, System.Random random, Transform parent)
        {
            VillageData village = FindVillage(features, biome.territoryAreaId);
            foreach (OutpostData outpost in features.outposts)
            {
                if (outpost.areaId != biome.territoryAreaId) continue;
                Transform root = new GameObject("Fungal_Outpost").transform;
                root.SetParent(parent, false);
                Vector2Int center = outpost.position;
                Vector3 centerPoint = GridPoint(center.x, center.y, heights, world);

                GameObject hut = Pick(biome.outpostHuts, random);
                if (hut != null)
                    Place(hut, centerPoint, Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f), root, 0.92f);
                if (biome.watchtower != null)
                {
                    Vector3 tower = GridPoint(center.x + 3, center.y + 2, heights, world);
                    Place(biome.watchtower, tower, Quaternion.identity, root, 0.85f);
                }

                Vector2 towardVillage = village == null ? Vector2.up :
                    new Vector2(village.center.x - center.x, village.center.y - center.y).normalized;
                BuildOutpostFence(biome, center, towardVillage, heights, world, random, root);
                GameObject prop = Pick(biome.props, random);
                if (prop != null)
                {
                    Place(prop, GridPoint(center.x - 2, center.y - 1, heights, world), Quaternion.identity, root, 0.9f);
                    Place(Pick(biome.lanterns, random), GridPoint(center.x + 2, center.y - 1, heights, world), Quaternion.identity, root, 1f);
                }
            }
        }

        private static void BuildOutpostFence(FungiBiomeConfig biome, Vector2Int center, Vector2 entranceDirection,
            float[,] heights, WorldConfig world, System.Random random, Transform parent)
        {
            GameObject fence = Pick(biome.rootFences, random);
            if (fence == null) return;
            const float halfSide = 4f;
            const int segmentsPerSide = 4;
            // Three sides of a compact square; the fourth stays open as the entrance.
            for (int side = 0; side < 4; side++)
            {
                Vector2 normal = side == 0 ? Vector2.right : side == 1 ? Vector2.left : side == 2 ? Vector2.up : Vector2.down;
                if (Vector2.Dot(normal, entranceDirection) > 0.65f) continue;
                for (int segment = 0; segment < segmentsPerSide; segment++)
                {
                    float t = -halfSide + (segment + 0.5f) * (halfSide * 2f / segmentsPerSide);
                    Vector2 offset = side < 2 ? new Vector2(normal.x * halfSide, t) : new Vector2(t, normal.y * halfSide);
                    int x = center.x + Mathf.RoundToInt(offset.x);
                    int z = center.y + Mathf.RoundToInt(offset.y);
                    Vector3 point = GridPoint(x, z, heights, world);
                    Quaternion rotation = side < 2 ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);
                    Place(fence, point, rotation, parent, Mathf.Max(0.7f, world.tileSize * 2f / 2.2f));
                }
            }
            if (biome.gate != null)
            {
                int gx = center.x + Mathf.RoundToInt(entranceDirection.x * halfSide);
                int gz = center.y + Mathf.RoundToInt(entranceDirection.y * halfSide);
                Place(biome.gate, GridPoint(gx, gz, heights, world),
                    Quaternion.Euler(0f, Mathf.Atan2(entranceDirection.x, entranceDirection.y) * Mathf.Rad2Deg, 0f), parent, 1f);
            }
        }

        private static void ScatterForest(FungiBiomeConfig biome, int[,] areaMap, WorldFeatures features,
            float[,] heights, WorldConfig world, System.Random random, Transform parent)
        {
            Transform root = new GameObject("Fungal_Forest_Dressing").transform;
            root.SetParent(parent, false);
            List<Vector2> largePlacements = new List<Vector2>();
            List<Vector2Int> cells = new List<Vector2Int>(features.forestCells);
            // Shuffle deterministically so spacing is independent of HashSet iteration ordering.
            for (int i = cells.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (cells[i], cells[j]) = (cells[j], cells[i]);
            }

            foreach (Vector2Int cell in cells)
            {
                if (cell.x < 1 || cell.x >= areaMap.GetLength(0) - 1 || cell.y < 1 || cell.y >= areaMap.GetLength(1) - 1 ||
                    areaMap[cell.x, cell.y] != biome.territoryAreaId) continue;
                if (LocalSlope(heights, cell.x, cell.y) > biome.maxSlope) continue;
                Vector2 grid = new Vector2(cell.x, cell.y);
                if (features.IsPointOnRoad(grid, biome.roadClearance / Mathf.Max(0.01f, world.tileSize))) continue;
                if (NearSettlement(grid, features, biome.territoryAreaId, biome.settlementClearance / Mathf.Max(0.01f, world.tileSize))) continue;

                Vector3 point = GridPoint(cell.x, cell.y, heights, world);
                if (random.NextDouble() < biome.giantMushroomChance &&
                    Spaced(grid, largePlacements, biome.largeObjectMinSpacing / Mathf.Max(0.01f, world.tileSize)))
                {
                    Place(Pick(biome.giantMushrooms, random), point, RandomRotation(random), root, Scale(random, biome, 0.9f, 1.14f));
                    largePlacements.Add(grid);
                    BlockSpawnCells(features, cell, Mathf.CeilToInt(2.5f / Mathf.Max(0.01f, world.tileSize)));
                }
                else if (random.NextDouble() < biome.rockChance &&
                    Spaced(grid, largePlacements, biome.largeObjectMinSpacing * 0.65f / Mathf.Max(0.01f, world.tileSize)))
                {
                    Place(Pick(biome.rocks, random), point, RandomRotation(random), root, Scale(random, biome, 0.86f, 1.16f));
                    largePlacements.Add(grid);
                    BlockSpawnCells(features, cell, Mathf.CeilToInt(1.25f / Mathf.Max(0.01f, world.tileSize)));
                }
                if (random.NextDouble() < biome.clusterChance)
                    Place(Pick(biome.mushroomClusters, random), point, RandomRotation(random), root, Scale(random, biome, 0.84f, 1.18f));
                if (random.NextDouble() < biome.plantChance)
                    Place(Pick(biome.plants, random), point, RandomRotation(random), root, Scale(random, biome, 0.88f, 1.12f));
                if (biome.groundCover != null && biome.groundCover.Length > 0 && random.NextDouble() < 0.28)
                    Place(Pick(biome.groundCover, random), point, RandomRotation(random), root, Scale(random, biome, 0.75f, 1.2f));
            }
        }

        private static bool NearSettlement(Vector2 point, WorldFeatures features, int areaId, float clearance)
        {
            foreach (VillageData village in features.villages)
                if (village.areaId == areaId && Vector2.Distance(point, village.center) < village.radius + clearance) return true;
            foreach (OutpostData outpost in features.outposts)
                if (outpost.areaId == areaId && Vector2.Distance(point, outpost.position) < clearance) return true;
            return false;
        }

        private static bool Spaced(Vector2 point, List<Vector2> previous, float distance)
        {
            float sqr = distance * distance;
            foreach (Vector2 other in previous) if ((point - other).sqrMagnitude < sqr) return false;
            return true;
        }

        private static void BlockSpawnCells(WorldFeatures features, Vector2Int center, int radius)
        {
            for (int z = -radius; z <= radius; z++)
            {
                for (int x = -radius; x <= radius; x++)
                {
                    if (x * x + z * z <= radius * radius)
                        features.blockedForestSpawnCells.Add(new Vector2Int(center.x + x, center.y + z));
                }
            }
        }

        private static float LocalSlope(float[,] heights, int x, int z)
        {
            return Mathf.Abs(heights[x + 1, z] - heights[x - 1, z]) + Mathf.Abs(heights[x, z + 1] - heights[x, z - 1]);
        }

        private static VillageData FindVillage(WorldFeatures features, int areaId)
        {
            foreach (VillageData village in features.villages) if (village.areaId == areaId) return village;
            return null;
        }

        private static GameObject Pick(GameObject[] prefabs, System.Random random)
        {
            if (prefabs == null || prefabs.Length == 0) return null;
            List<GameObject> usable = new List<GameObject>();
            foreach (GameObject prefab in prefabs) if (prefab != null) usable.Add(prefab);
            return usable.Count == 0 ? null : usable[random.Next(usable.Count)];
        }

        private static Vector3 GridPoint(int x, int z, float[,] heights, WorldConfig world)
        {
            x = Mathf.Clamp(x, 0, heights.GetLength(0) - 1);
            z = Mathf.Clamp(z, 0, heights.GetLength(1) - 1);
            return new Vector3(x * world.tileSize, heights[x, z], z * world.tileSize);
        }

        private static Quaternion RandomRotation(System.Random random) =>
            Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);

        private static float Scale(System.Random random, FungiBiomeConfig biome, float low, float high)
        {
            float center = Mathf.Lerp(low, high, (float)random.NextDouble());
            return center * (1f + Mathf.Lerp(-biome.scaleVariation, biome.scaleVariation, (float)random.NextDouble()));
        }

        private static GameObject Place(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent, float scale)
        {
            if (prefab == null) return null;
            GameObject instance = Object.Instantiate(prefab, position, rotation, parent);
            instance.transform.localScale *= scale;
            return instance;
        }

        private static void ApplyArenaMaterialsAndColliders(GameObject arena)
        {
            Renderer[] renderers = arena.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer renderer in renderers)
            {
                Material[] current = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < current.Length; i++)
                {
                    string objectName = renderer.gameObject.name;
                    string sourceMaterial = current[i] != null ? current[i].name.Replace(" (Instance)", "") : "";
                    (string resource, Color color, string textureName) = objectName switch
                    {
                        string n when n.Contains("moss ground") => ("Arena Moss", new Color(0.34f, 0.46f, 0.26f), null),
                        string n when n.Contains("Spore crystal") => ("Arena Crystal", Color.white, "diffuse_003"),
                        string n when n.Contains("Spore spring") => ("Arena Spore Spring", Color.white, "diffuse_004"),
                        string n when n.Contains("Citadel house") => ("Arena Architecture", Color.white, "diffuse_002"),
                        string n when n.Contains("Cartoon cap") => ("Arena Cartoon Cap", Color.white, "diffuse"),
                        string n when n.Contains("Crimson toadstool") => ("Arena Crimson Toadstool", Color.white, "diffuse_001"),
                        string n when n.Contains("architecture") => ("Arena Architecture Detail", Color.white, "texture_pbr_20260108"),
                        _ => sourceMaterial switch
                        {
                            "Fungi biome | layered moss" => ("Arena Moss", new Color(0.34f, 0.46f, 0.26f), null),
                            "Material_0.002" => ("Arena Stone", Color.white, "diffuse_002"),
                            "Material_0.003" => ("Arena Crystal", Color.white, "diffuse_003"),
                            "Material_0.004" => ("Arena Spore Spring", Color.white, "diffuse_004"),
                            "Material" => ("Arena Architecture", Color.white, "texture_pbr_20260108"),
                            "Material_0" => ("Arena Cartoon Cap", Color.white, "diffuse"),
                            "Material_0.001" => ("Arena Crimson Toadstool", Color.white, "diffuse_001"),
                            "Material.001" => ("Arena Architecture Detail", Color.white, "texture_pbr_20260108"),
                            _ => ("Arena Stone", new Color(0.58f, 0.46f, 0.37f), null)
                        }
                    };
                    if (!ArenaMaterials.TryGetValue(resource, out Material mapped))
                    {
                        // Use the project's authored URP material as a template. Falling
                        // back to the built-in Standard shader makes these runtime-created
                        // materials render magenta in a URP project.
                        Material template = Resources.Load<Material>("FungiArenaMaterials/" + resource);
                        if (template == null)
                            template = Resources.Load<Material>("FungiArenaMaterials/Arena Stone");
                        if (template == null || template.shader == null || !template.shader.isSupported)
                        {
                            Debug.LogError("Fungi arena: no supported authored URP material was found for arena materials.");
                            continue;
                        }
                        mapped = new Material(template) { name = resource, color = color };
                        if (!string.IsNullOrEmpty(textureName))
                        {
                            Texture2D texture = Resources.Load<Texture2D>("FungiBossArena_Environment.fbm/" + textureName);
                            if (texture != null)
                            {
                                mapped.SetTexture("_BaseMap", texture);
                                mapped.SetTexture("_MainTex", texture);
                                mapped.color = Color.white;
                            }
                        }
                        ArenaMaterials.Add(resource, mapped);
                    }
                    current[i] = mapped;
                    changed = true;
                }
                if (changed) renderer.materials = current;
            }

            // Several FBX props are authored around a centered origin, so their mesh
            // bounds extend below the soil plane. Lift each arena mesh to ground contact.
            float groundY = arena.transform.position.y - 0.055f;
            foreach (Renderer renderer in renderers)
            {
                float lift = groundY - renderer.bounds.min.y;
                if (lift > 0.025f)
                    renderer.transform.position += Vector3.up * lift;
            }
            MeshFilter[] meshes = arena.GetComponentsInChildren<MeshFilter>(true);
            foreach (MeshFilter meshFilter in meshes)
            {
                if (meshFilter.sharedMesh == null || meshFilter.GetComponent<MeshCollider>() != null) continue;
                MeshCollider collider = meshFilter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = meshFilter.sharedMesh;
            }
        }
    }
}
