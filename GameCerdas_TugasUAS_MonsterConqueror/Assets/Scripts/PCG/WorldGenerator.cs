using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.AI.Navigation;
using MonsterConqueror.AI;
using MonsterConqueror.UI;

namespace MonsterConqueror.PCG
{
    /// <summary>
    /// Controller utama Procedural Content Generation (PCG) untuk dunia Monster Conqueror.
    /// Mengorkestrasi pembuatan medan miring kontinu, partisi 3 area saling terhubung,
    /// penempatan desa, hutan dengan morphological closing, posko penjagaan, jaringan jalan A*,
    /// serta barrier hologram transparan di perbatasan antar area.
    /// </summary>
    public class WorldGenerator : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private WorldConfig config;

        [Header("Surface Colors / Materials (Optional Override)")]
        [Tooltip("Material opsional untuk mengambil warna Area 1 (jika kosong, menggunakan warna di config)")]
        [SerializeField] private Material matArea1;

        [Tooltip("Material opsional untuk mengambil warna Area 2")]
        [SerializeField] private Material matArea2;

        [Tooltip("Material opsional untuk mengambil warna Area 3")]
        [SerializeField] private Material matArea3;

        [Tooltip("Material opsional untuk mengambil warna Hutan")]
        [SerializeField] private Material matForest;

        [Tooltip("Material opsional untuk mengambil warna Jalan")]
        [SerializeField] private Material matPath;

        [Header("Object Prefabs")]
        [Tooltip("Prefab kubus bangunan (untuk rumah desa & posko)")]
        [SerializeField] private GameObject buildingPrefab;

        [Tooltip("Prefab tembok pagar")]
        [SerializeField] private GameObject fencePrefab;

        [Tooltip("Prefab Player yang digunakan bila belum ada GameObject Player di Scene")]
        [SerializeField] private GameObject playerPrefab;

        [Header("Fungal Wildlands Biome")]
        [SerializeField] private FungiBiomeConfig fungiBiome;

        [Header("Love Bomb Biome")]
        [SerializeField] private LoveBombBiomeConfig loveBombBiome;

        [Header("Goblin Biome")]
        [SerializeField] private GoblinBiomeConfig goblinBiome;

        [Header("Area Barrier (Hologram)")]
        [Tooltip("Material opsional untuk dinding hologram. Kosongkan agar material dibuat otomatis dari shader bawaan.")]
        [SerializeField] private Material areaBarrierMaterial;

        [Header("Navigation (Optional)")]
        [SerializeField] private NavMeshSurface navMeshSurface;

        [Header("Forest Enemies")]
        [SerializeField, Min(0)] private int forestEnemyPackCount = 3;
        [SerializeField, Min(1)] private int enemiesPerPack = 4;
        [SerializeField, Min(1f)] private float forestPackSeparation = 18f;
        [SerializeField, Min(1f)] private float forestPackRoamRadius = 9f;
        [SerializeField, Min(1f)] private float enemyPerceptionRange = 6f;
        [SerializeField, Range(1f, 360f)] private float enemyPerceptionAngle = 80f;

        [Header("Runtime Info")]
        [SerializeField] private int currentSeed;
        [SerializeField] private int totalVillages;
        [SerializeField] private int totalOutposts;

        private Transform levelRoot;
        private Coroutine generationRoutine;
        private WorldMapUI worldMap;

        private const float MusicVolume = 0.35f;
        private const float MusicFadeSeconds = 0.4f;
        private AudioSource areaMusic;
        private AudioClip[] areaTracks;
        private int[,] musicAreaMap;
        private AreaPartitioner.PartitionResult currentPartition;
        private Transform musicPlayer;

        private void Awake()
        {
            FungiBiomeConfig resourceFungiBiome = Resources.Load<FungiBiomeConfig>("FungiBiomeConfig");
            if (resourceFungiBiome != null)
                fungiBiome = resourceFungiBiome;
            if (loveBombBiome == null)
                loveBombBiome = Resources.Load<LoveBombBiomeConfig>("LoveBombBiomeConfig");
            if (goblinBiome == null)
                goblinBiome = Resources.Load<GoblinBiomeConfig>("GoblinBiomeConfig");
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<WorldConfig>();
                config.name = "Default_Runtime_WorldConfig";
            }
        }

        private void Start()
        {
            EnsurePlayerCameraFollow();
            BossHealthPanelUI.EnsureExists(transform);
            GenerateWorld();
        }

        private static void EnsurePlayerCameraFollow()
        {
            Camera camera = Camera.main;
            if (camera == null)
                camera = FindAnyObjectByType<Camera>();
            if (camera == null)
                return;

            PlayerCameraFollow cameraFollow = camera.GetComponent<PlayerCameraFollow>();
            if (cameraFollow == null)
                cameraFollow = camera.gameObject.AddComponent<PlayerCameraFollow>();

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
                player = GameObject.Find("Player");
            if (player != null)
                cameraFollow.SetTarget(player.transform);
        }

        private void Update()
        {
            // Tekan tombol R untuk mengacak ulang dunia dengan seed baru
            if (WasRegeneratePressed())
            {
                if (config != null)
                {
                    config.seed++;
                }
                GenerateWorld();
            }
        }

        /// <summary>
        /// Mendeteksi tombol R pada kedua sistem input Unity.
        /// Proyek ini menggunakan Input System baru (activeInputHandler = 1),
        /// di mana API lama UnityEngine.Input tidak aktif.
        /// </summary>
        private static bool WasRegeneratePressed()
        {
#if ENABLE_INPUT_SYSTEM
            UnityEngine.InputSystem.Keyboard keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
            {
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.R);
#else
            return false;
#endif
        }

        [ContextMenu("Generate World")]
        public void GenerateWorld()
        {
            if (generationRoutine != null)
            {
                StopCoroutine(generationRoutine);
                generationRoutine = null;
            }

            if (config == null)
            {
                config = ScriptableObject.CreateInstance<WorldConfig>();
            }

            FungiBiomeConfig resourceFungiBiome = Resources.Load<FungiBiomeConfig>("FungiBiomeConfig");
            if (resourceFungiBiome != null)
                fungiBiome = resourceFungiBiome;
            if (loveBombBiome == null)
                loveBombBiome = Resources.Load<LoveBombBiomeConfig>("LoveBombBiomeConfig");
            if (goblinBiome == null)
                goblinBiome = Resources.Load<GoblinBiomeConfig>("GoblinBiomeConfig");

            ClearWorld();

            // 1. Inisialisasi Seed
            if (config.randomSeed)
            {
                config.seed = System.DateTime.Now.GetHashCode();
            }
            currentSeed = config.seed;
            Random.InitState(currentSeed);
            System.Random prng = new System.Random(currentSeed);

            // 2. Siapkan root container
            GameObject rootObj = new GameObject("LevelRoot");
            rootObj.transform.SetParent(transform, false);
            levelRoot = rootObj.transform;

            int width = config.mapWidth;
            int height = config.mapHeight;

            // 3. Generate Heightmap (Perlin Noise)
            float[,] heightmap = HeightmapGenerator.Generate(width, height, config, prng);

            // 4. Partisi 3 Area Saling Terhubung (Voronoi + Domain Warping)
            AreaPartitioner.PartitionResult partition = AreaPartitioner.Partition(width, height, config, prng);

            // 5. Penempatan Fitur (Desa, Hutan dengan Morphological Closing, Posko Proporsional)
            int loveBombAreaId = loveBombBiome != null ? loveBombBiome.territoryAreaId : -1;
            bool useLoveBombBiome = loveBombAreaId >= 0 &&
                (fungiBiome == null || !fungiBiome.enabled || loveBombAreaId != fungiBiome.territoryAreaId);
            WorldFeatures features = ZonePlacer.PlaceFeatures(
                partition.areaMap,
                partition.areaSizes,
                heightmap,
                partition.seeds,
                config,
                prng,
                useLoveBombBiome ? loveBombAreaId : -1
            );

            // 5b. Tentukan lokasi Goblin Arena (arena + ramp) sebelum jalan dibuat agar
            //     jalan, posko, rumah, dan pohon menghindari footprint arena.
            if (goblinBiome != null && goblinBiome.enabled && goblinBiome.arenaPrefab != null)
                WorldBuilder.PlaceGoblinArenaSite(features, partition.areaMap, heightmap, config, goblinBiome);

            // 6. Bangun Jalan Utama A* lalu tempatkan posko di luar jalan utama,
            //    lalu bangun jalan cabang buntu dari gerbang posko ke jalan utama.
            PathBuilder.BuildMainRoads(features, heightmap, config);
            PathBuilder.BuildGoblinArenaAccessPath(features, heightmap, config);
            ZonePlacer.PlaceOutposts(features, partition.areaMap, partition.areaSizes, heightmap, config, prng);
            PathBuilder.BuildOutpostBranches(features, heightmap, config);
            if (goblinBiome != null && goblinBiome.enabled)
                WorldBuilder.PlanGoblinVillageLayout(features, config, partition.areaMap, goblinBiome);

            // 7. Ratakan Heightmap di sekitar desa, posko, dan sepanjang jalan (Jalan tidak miring ke samping)
            HeightmapGenerator.FlattenVillages(heightmap, features.villages, config);
            HeightmapGenerator.FlattenOutposts(heightmap, features.outposts, config);
            HeightmapGenerator.FlattenGoblinHousePads(heightmap, features, config);
            HeightmapGenerator.GradeRoadsAndPaths(heightmap, features.roadPolylines, config);
            HeightmapGenerator.FlattenGoblinArena(heightmap, features);

            // 8. Tentukan Warna Permukaan (Ambil dari Material jika ada, atau gunakan warna di config)
            Color cArea1 = matArea1 != null ? matArea1.color : config.area1Color;
            Color cArea2 = matArea2 != null ? matArea2.color : config.area2Color;
            Color cArea3 = matArea3 != null ? matArea3.color : config.area3Color;
            Color cForest = matForest != null ? matForest.color : config.forestColor;
            Color cPath = matPath != null ? matPath.color : config.pathColor;

            if (fungiBiome != null && fungiBiome.enabled)
            {
                Color fungiTerrain = fungiBiome.terrainColor;
                if (fungiBiome.territoryAreaId == 0) cArea1 = fungiTerrain;
                else if (fungiBiome.territoryAreaId == 1) cArea2 = fungiTerrain;
                else cArea3 = fungiTerrain;
            }

            if (useLoveBombBiome)
            {
                if (loveBombAreaId == 0) cArea1 = loveBombBiome.terrainColor;
                else if (loveBombAreaId == 1) cArea2 = loveBombBiome.terrainColor;
                else if (loveBombAreaId == 2) cArea3 = loveBombBiome.terrainColor;
            }

            if (goblinBiome != null && goblinBiome.enabled)
            {
                if (goblinBiome.territoryAreaId == 0) cArea1 = goblinBiome.terrainColor;
                else if (goblinBiome.territoryAreaId == 1) cArea2 = goblinBiome.terrainColor;
                else if (goblinBiome.territoryAreaId == 2) cArea3 = goblinBiome.terrainColor;
            }

            // 9. Buat Procedural Continuous 3D Mesh + High-Res Anti-Aliased Surface Texture
            // Mengeliminasi 100% pola tangga / kotak-kotak pada sumbu X dan Z!
            GameObject terrain = TerrainMeshGenerator.CreateTerrainObject(
                heightmap,
                partition,
                features,
                config,
                cArea1,
                cArea2,
                cArea3,
                cForest,
                cPath,
                fungiBiome != null && fungiBiome.enabled ? fungiBiome.territoryAreaId : -1,
                fungiBiome != null ? fungiBiome.forestFloorColor : cForest,
                useLoveBombBiome ? loveBombAreaId : -1,
                loveBombBiome != null ? loveBombBiome.forestFloorColor : cForest,
                goblinBiome != null && goblinBiome.enabled ? goblinBiome.territoryAreaId : -1,
                goblinBiome != null ? goblinBiome.forestFloorColor : cForest,
                levelRoot
            );

            if (Application.isPlaying)
            {
                if (worldMap == null)
                {
                    GameObject map = new GameObject("WorldMap", typeof(RectTransform));
                    map.transform.SetParent(transform, false);
                    worldMap = map.AddComponent<WorldMapUI>();
                }
                ConfigureAreaMusic(partition.areaMap);
                worldMap.SetTerrain(terrain);
                string[] mapAreaNames = { "AREA 1", "AREA 2", "AREA 3" };
                if (fungiBiome != null && fungiBiome.enabled)
                    mapAreaNames[fungiBiome.territoryAreaId] = "FUNGI AREA";
                if (goblinBiome != null && goblinBiome.enabled)
                    mapAreaNames[goblinBiome.territoryAreaId] = "GOBLIN AREA";
                if (useLoveBombBiome)
                    mapAreaNames[loveBombAreaId] = "LOVE BOMB AREA";
                worldMap.SetAreaData(partition.areaMap, config.tileSize, mapAreaNames);
                BindMapPlayer();
            }

            // 10. Instansiasi Objek Fisik (Bangunan Desa, Posko, Pagar)
            WorldBuilder.BuildWorldObjects(
                features,
                heightmap,
                config,
                buildingPrefab,
                fencePrefab,
                fungiBiome,
                useLoveBombBiome ? loveBombBiome : null,
                levelRoot,
                goblinBiome,
                partition.areaMap
            );

            FungiBiomeBuilder.Build(
                fungiBiome,
                partition.areaMap,
                features,
                heightmap,
                config,
                currentSeed,
                levelRoot
            );

            if (goblinBiome != null && goblinBiome.enabled)
            {
                goblinBiome.PlaceTrees(partition.areaMap, features, heightmap, config, currentSeed, levelRoot);
                GoblinDesertEnvironment.PlaceDesertScatter(features, partition.areaMap, heightmap, config,
                    goblinBiome, currentSeed, levelRoot);
            }

            if (useLoveBombBiome)
            {
                loveBombBiome.PlaceTrees(partition.areaMap, features, heightmap, config, currentSeed, levelRoot);
                LoveBombFlowers.Place(terrain, partition, features, config, loveBombBiome, currentSeed);
            }

            // Bake a continuous surface so opening a gate also opens agent paths.
            currentPartition = partition;
            for (int a = 0; a < 2; a++)
                for (int b = a + 1; b < 3; b++)
                    AreaBarrierBuilder.Build(partition, heightmap, config, levelRoot, areaBarrierMaterial, a, b)?.SetActive(false);

            totalVillages = features.villages.Count;
            totalOutposts = features.outposts.Count;

            Debug.Log($"[WorldGenerator] Sukses men-generate dunia mulus! Seed: {currentSeed} | Desa: {totalVillages} | Posko: {totalOutposts} | Garis Jalan: {features.roadPolylines.Count} | Sel Hutan (Closed): {features.forestCells.Count}");

            // 11. Tentukan titik spawn Goblin Boss: permukaan Goblin Arena di desa area goblin.
            GameObject goblinBossPrefab = null;
            Vector3 goblinBossPosition = default;
            if (goblinBiome != null && goblinBiome.enabled)
            {
                goblinBossPrefab = goblinBiome.bossEnemy;
                if (goblinBossPrefab != null)
                {
                    if (features.hasGoblinArena)
                    {
                        goblinBossPosition = features.goblinArenaBossPosition;
                    }
                    else
                    {
                        foreach (VillageData village in features.villages)
                        {
                            if (village.areaId != goblinBiome.territoryAreaId)
                                continue;
                            float bossY = HeightmapGenerator.GetInterpolatedHeight(heightmap, village.center.x, village.center.y);
                            goblinBossPosition = new Vector3(village.center.x * config.tileSize, bossY,
                                village.center.y * config.tileSize);
                            break;
                        }
                    }
                }
            }

            // 12. Bake NavMesh jika ada komponen NavMeshSurface
            if (navMeshSurface == null)
            {
                navMeshSurface = FindAnyObjectByType<NavMeshSurface>();
            }

            // This scene has no authored NavMeshSurface; create one for generated terrain.
            if (navMeshSurface == null)
            {
                navMeshSurface = gameObject.AddComponent<NavMeshSurface>();
                navMeshSurface.collectObjects = CollectObjects.All;
                // NavMeshSurface defaults to RenderMeshes, which matches our generated terrain mesh.
            }

            if (navMeshSurface != null)
            {
                List<Vector3> forestSpawnPoints = new List<Vector3>();
                List<Vector3> genericForestSpawnPoints = new List<Vector3>();
                List<Vector3> loveBombSpawnPoints = new List<Vector3>();
                List<Vector3> fungiSpawnPoints = new List<Vector3>();
                foreach (Vector2Int cell in features.forestCells)
                {
                    if (features.blockedForestSpawnCells.Contains(cell))
                        continue;
                    float y = HeightmapGenerator.GetInterpolatedHeight(heightmap, cell.x, cell.y);
                    Vector3 point = new Vector3(cell.x * config.tileSize, y, cell.y * config.tileSize);
                    forestSpawnPoints.Add(point);
                    if (useLoveBombBiome && partition.areaMap[cell.x, cell.y] == loveBombAreaId)
                        loveBombSpawnPoints.Add(point);
                    else if (fungiBiome != null && fungiBiome.enabled && partition.areaMap[cell.x, cell.y] == fungiBiome.territoryAreaId)
                        fungiSpawnPoints.Add(point);
                    else
                        genericForestSpawnPoints.Add(point);
                }
                List<AreaSpawnCandidate> areaSpawnCandidates = BuildAreaSpawnCandidates(
                    partition.areaMap, forestSpawnPoints, config.tileSize);
                List<Vector3> villageSpawnPoints = useLoveBombBiome
                    ? FindLoveBombVillageSpawnPoints(features, partition.areaMap, heightmap, loveBombAreaId)
                    : null;
                generationRoutine = StartCoroutine(BakeNavMeshRoutine(genericForestSpawnPoints, loveBombSpawnPoints,
                    fungiSpawnPoints,
                    terrain.GetComponent<Collider>(), areaSpawnCandidates, villageSpawnPoints,
                    goblinBossPrefab, goblinBossPosition,
                    features.hasFungiArena, features.fungiArenaBossPosition));
            }

            // Ambil snapshot peta setelah seluruh prefab (rumah, pohon, posko) selesai dibuat.
            if (worldMap != null)
                worldMap.RequestCapture();
        }

        private List<Vector3> FindLoveBombVillageSpawnPoints(WorldFeatures features, int[,] areaMap,
            float[,] heightmap, int areaId)
        {
            var points = new List<Vector3>();
            foreach (VillageData village in features.villages)
            {
                if (village.areaId != areaId)
                    continue;

                float outerRadius = village.radius + 1f;
                int search = Mathf.CeilToInt(outerRadius);
                for (int z = Mathf.Max(1, village.center.y - search);
                    z <= Mathf.Min(areaMap.GetLength(1) - 2, village.center.y + search); z++)
                {
                    for (int x = Mathf.Max(1, village.center.x - search);
                        x <= Mathf.Min(areaMap.GetLength(0) - 2, village.center.x + search); x++)
                    {
                        var cell = new Vector2Int(x, z);
                        float distance = Vector2.Distance(cell, village.center);
                        if (areaMap[x, z] != areaId || distance < village.radius * 0.6f ||
                            distance > outerRadius || features.pathCells.Contains(cell) ||
                            village.buildingPositions.Exists(house => Vector2.Distance(house, cell) * config.tileSize < 3.5f))
                            continue;

                        points.Add(new Vector3(x * config.tileSize, heightmap[x, z], z * config.tileSize));
                    }
                }
            }
            return points;
        }
        private static List<AreaSpawnCandidate> BuildAreaSpawnCandidates(int[,] areaMap,
            List<Vector3> forestSpawnPoints, float tileSize)
        {
            List<AreaSpawnCandidate> result = new List<AreaSpawnCandidate>();
            if (areaMap == null) return result;
            int maxAreaId = -1;
            for (int z = 0; z < areaMap.GetLength(1); z++)
                for (int x = 0; x < areaMap.GetLength(0); x++)
                    maxAreaId = Mathf.Max(maxAreaId, areaMap[x, z]);

            for (int areaId = 0; areaId <= maxAreaId; areaId++)
            {
                double sumX = 0d, sumZ = 0d;
                int count = 0;
                for (int z = 0; z < areaMap.GetLength(1); z++)
                    for (int x = 0; x < areaMap.GetLength(0); x++)
                        if (areaMap[x, z] == areaId) { sumX += x; sumZ += z; count++; }
                if (count == 0) continue;

                float centerX = (float)(sumX / count);
                float centerZ = (float)(sumZ / count);
                Vector3 areaCenter = new Vector3(centerX * tileSize, 0f, centerZ * tileSize);
                Vector3 selected = areaCenter;
                float closestSqr = float.MaxValue;
                if (forestSpawnPoints != null)
                {
                    foreach (Vector3 candidate in forestSpawnPoints)
                    {
                        int x = Mathf.RoundToInt(candidate.x / tileSize);
                        int z = Mathf.RoundToInt(candidate.z / tileSize);
                        if (x < 0 || z < 0 || x >= areaMap.GetLength(0) || z >= areaMap.GetLength(1) ||
                            areaMap[x, z] != areaId) continue;
                        float distance = (candidate - areaCenter).sqrMagnitude;
                        if (distance < closestSqr) { closestSqr = distance; selected = candidate; }
                    }
                }
                result.Add(new AreaSpawnCandidate(areaId, selected));
            }
            return result;
        }

        public void ClearWorld()
        {
            if (generationRoutine != null)
            {
                StopCoroutine(generationRoutine);
                generationRoutine = null;
            }

            if (levelRoot != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(levelRoot.gameObject);
                }
                else
                {
                    DestroyImmediate(levelRoot.gameObject);
                }
                levelRoot = null;
            }

            Transform oldRoot = transform.Find("LevelRoot");
            if (oldRoot != null)
            {
                if (Application.isPlaying) Destroy(oldRoot.gameObject);
                else DestroyImmediate(oldRoot.gameObject);
            }
        }

        private IEnumerator BakeNavMeshRoutine(List<Vector3> forestSpawnPoints, List<Vector3> loveBombSpawnPoints,
            List<Vector3> fungiSpawnPoints,
            Collider ground, List<AreaSpawnCandidate> areaSpawnCandidates, List<Vector3> villageSpawnPoints,
            GameObject goblinBossPrefab, Vector3 goblinBossPosition,
            bool hasFungiArena, Vector3 fungiArenaBossPosition)
        {
            yield return null;

            if (levelRoot == null)
            {
                generationRoutine = null;
                yield break;
            }

            if (navMeshSurface != null)
            {
                navMeshSurface.BuildNavMesh();
                foreach (Transform child in levelRoot)
                    if (child.name.StartsWith("Gate_")) child.gameObject.SetActive(true);
                Debug.Log("[WorldGenerator] Runtime NavMesh berhasil di-bake!");
                ForestEnemySpawner.Spawn(
                    forestSpawnPoints,
                    forestEnemyPackCount,
                    enemiesPerPack,
                    forestPackSeparation,
                    forestPackRoamRadius,
                    enemyPerceptionRange,
                    enemyPerceptionAngle,
                    config != null ? config.tileSize : 1f,
                    playerPrefab,
                    levelRoot,
                    loveBombSpawnPoints,
                    loveBombBiome != null ? loveBombBiome.smallMonster : null,
                    loveBombBiome != null ? loveBombBiome.mediumMonster : null,
                    ground,
                    loveBombBiome != null ? loveBombBiome.smallMonsterCount : 0,
                    loveBombBiome != null ? loveBombBiome.mediumMonsterCount : 0,
                    areaSpawnCandidates,
                    fungiSpawnPoints,
                    fungiBiome != null ? fungiBiome.smallEnemy : null,
                    fungiBiome != null ? fungiBiome.smallEnemyCount : 0,
                    fungiBiome != null ? fungiBiome.mediumEnemy : null,
                    fungiBiome != null ? fungiBiome.mediumEnemyCount : 0,
                    fungiBiome != null ? fungiBiome.bossEnemy : null,
                    fungiBiome != null ? fungiBiome.bossEnemyCount : 0,
                    fungiBiome != null ? fungiBiome.guardianEnemy : null,
                    fungiBiome != null ? fungiBiome.guardianEnemyCount : 0,
                    hasFungiArena,
                    fungiArenaBossPosition,
                    currentSeed,
                    goblinBiome != null && goblinBiome.enabled ? goblinBiome.enemyPrefabs : null,
                    villageSpawnPoints,
                    goblinBossPrefab,
                    goblinBossPosition,
                    loveBombBiome,
                    point => AreaPartitioner.GetAreaAt(new Vector2(point.x, point.z) / config.tileSize,
                        currentPartition.seeds, config, currentPartition.warpOffsets)
                );
                BindMapPlayer();
            }
            generationRoutine = null;
        }

        private void BindMapPlayer()
        {
            if (worldMap == null)
                return;

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            musicPlayer = player != null ? player.transform : null;
            worldMap.SetPlayer(musicPlayer);
        }

        private void ConfigureAreaMusic(int[,] areaMap)
        {
            musicAreaMap = areaMap;
            if (areaMusic != null)
                return;

            // Music by Marllon Silva (xDeviruchi), 16-bit Fantasy & Adventure.
            areaTracks = new[]
            {
                Resources.Load<AudioClip>("AreaMusic/LoveBomb"),
                Resources.Load<AudioClip>("AreaMusic/Goblin"),
                Resources.Load<AudioClip>("AreaMusic/FungalWildlands")
            };

            areaMusic = gameObject.AddComponent<AudioSource>();
            areaMusic.playOnAwake = false;
            areaMusic.loop = true;
            areaMusic.spatialBlend = 0f;
            areaMusic.volume = 0f;
        }

        private void LateUpdate()
        {
            if (areaMusic == null || musicPlayer == null || levelRoot == null)
                return;

            Vector3 position = levelRoot.InverseTransformPoint(musicPlayer.position);
            int x = Mathf.Clamp(Mathf.RoundToInt(position.x / config.tileSize), 0, musicAreaMap.GetLength(0) - 1);
            int z = Mathf.Clamp(Mathf.RoundToInt(position.z / config.tileSize), 0, musicAreaMap.GetLength(1) - 1);
            AudioClip nextTrack = areaTracks[musicAreaMap[x, z]];
            float volumeStep = MusicVolume * Time.unscaledDeltaTime / MusicFadeSeconds;

            if (areaMusic.clip != nextTrack)
            {
                areaMusic.volume = Mathf.MoveTowards(areaMusic.volume, 0f, volumeStep);
                if (areaMusic.volume > 0f)
                    return;

                areaMusic.Stop();
                areaMusic.clip = nextTrack;
                if (nextTrack != null)
                    areaMusic.Play();
            }

            areaMusic.volume = Mathf.MoveTowards(areaMusic.volume, MusicVolume, volumeStep);
        }
    }
}
