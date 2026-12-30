using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using MonsterConqueror.UI;

namespace MonsterConqueror.AI
{
    public static class ForestEnemySpawner
    {
        // Level-one solo duel: 26 light hits, before companions become available.
        private const int QueenHp = 260, QueenArmor = 2, QueenDamage = 13;
        // Level tetap tiap boss per area: Love Bomb 20, Goblin 10, Fungi 30.
        private static readonly int[] BossLevels = { 20, 10, 30 };
        private const float CharacterVisualScale = 0.5f;
        private static Material sharedEnemyMaterial;

        // Rumus stat boss (sama untuk semua boss, hanya level yang membedakan):
        // HP  = 100 + 30 x level
        // DMG = 8 + level
        // DEF = level / 5
        private static int BossHealth(int level) => 100 + 30 * level;
        private static int BossDamage(int level) => 8 + level;
        private static int BossDefense(int level) => level / 5;

        public static void Spawn(
            List<Vector3> forestCells,
            int packCount,
            int enemiesPerPack,
            float packSeparation,
            float roamRadius,
            float perceptionRange,
            float perceptionAngle,
            float tileSize,
            GameObject playerPrefab,
            Transform parent,
            List<Vector3> loveBombCells = null,
            GameObject smallMonster = null,
            GameObject mediumMonster = null,
            Collider ground = null,
            int smallMonsterCount = 1,
            int mediumMonsterCount = 1,
            List<AreaSpawnCandidate> areaSpawnCandidates = null,
            List<Vector3> fungiCells = null,
            GameObject smallFungi = null,
            int smallFungiCount = 0,
            GameObject mediumFungi = null,
            int mediumFungiCount = 0,
            GameObject bossFungi = null,
            int bossFungiCount = 0,
            GameObject guardianFungi = null,
            int guardianFungiCount = 0,
            bool hasFungiArena = false,
            Vector3 fungiArenaBossPosition = default,
            int seed = 0,
            GameObject[] goblinEnemyPrefabs = null,
            List<Vector3> loveBombVillageCells = null,
            GameObject goblinBoss = null,
            Vector3 goblinBossPosition = default,
            PCG.LoveBombBiomeConfig loveBiome = null, System.Func<Vector3, int> areaAt = null)
        {
            bool spawnForestPacks = forestCells != null && forestCells.Count > 0 && packCount > 0 && enemiesPerPack > 0;
            bool spawnLoveBomb = loveBombCells != null && (loveBombCells.Count > 0 || (parent && parent.GetComponentInChildren<PCG.LoveBombCourt>())) &&
                ((loveBiome != null && ((loveBiome.queen != null && loveBiome.queenCount > 0) ||
                  (loveBiome.guardian != null && loveBiome.guardianCount > 0))) ||
                 (smallMonster != null && smallMonsterCount > 0) || (mediumMonster != null && mediumMonsterCount > 0));
            bool spawnLoveBombVillage = loveBombVillageCells != null && loveBombVillageCells.Count > 0 &&
                (smallMonster != null || mediumMonster != null);
            bool spawnFungi = fungiCells != null && fungiCells.Count > 0 &&
                ((smallFungi != null && smallFungiCount > 0) || (mediumFungi != null && mediumFungiCount > 0) ||
                 (bossFungi != null && bossFungiCount > 0) || (guardianFungi != null && guardianFungiCount > 0));
            bool spawnGoblinBoss = goblinBoss != null;
            if (!spawnForestPacks && !spawnLoveBomb && !spawnLoveBombVillage && !spawnFungi && !spawnGoblinBoss)
            {
                Debug.LogWarning("Forest enemy tidak dibuat: sel hutan kosong atau jumlah pack 0.");
                return;
            }

            GameObject root = new GameObject("Forest_Enemy_Packs");
            if (parent != null)
                root.transform.SetParent(parent, true);

            var campaign = root.AddComponent<Campaign>();
            campaign.AreaAt = areaAt;
            var safeSpawnZones = CreateAreaSpawnZones(areaSpawnCandidates, parent, tileSize, ground, areaAt);
            List<Vector3> candidates = spawnForestPacks ? new List<Vector3>(forestCells) : new List<Vector3>();
            HashSet<Vector2Int> forestCellSet = new HashSet<Vector2Int>();
            foreach (Vector3 point in candidates)
                forestCellSet.Add(ToCell(point, tileSize));

            List<Vector3> packCenters = new List<Vector3>();
            int maxAttempts = Mathf.Max(packCount * 30, 30);

            for (int attempt = 0; attempt < maxAttempts && packCenters.Count < packCount && candidates.Count > 0; attempt++)
            {
                Vector3 candidate = candidates[Random.Range(0, candidates.Count)];
                bool spaced = true;
                foreach (Vector3 center in packCenters)
                {
                    if (Vector3.Distance(center, candidate) < packSeparation)
                    {
                        spaced = false;
                        break;
                    }
                }

                if (spaced && TrySampleForestPosition(candidate, tileSize, forestCellSet, out NavMeshHit hit))
                    packCenters.Add(hit.position);

                candidates.Remove(candidate);
            }

            int spawned = 0;
            for (int packIndex = 0; packIndex < packCenters.Count; packIndex++)
            {
                Vector3 center = packCenters[packIndex];
                GameObject pack = new GameObject($"Enemy_Pack_{packIndex + 1}");
                pack.transform.SetParent(root.transform, true);
                List<Vector3> memberPositions = new List<Vector3>();

                for (int member = 0; member < enemiesPerPack; member++)
                {
                    NavMeshHit hit;
                    bool foundPosition;
                    if (member == 0)
                    {
                        foundPosition = TrySampleForestPosition(center, tileSize, forestCellSet, out hit);
                    }
                    else
                    {
                        foundPosition = TryFindPackMemberPosition(forestCells, forestCellSet, center, tileSize,
                            Mathf.Min(roamRadius * 0.35f, 3f), memberPositions, out hit);
                    }
                    if (!foundPosition)
                        continue;

                    GameObject goblinPrefab = SelectRandomPrefab(goblinEnemyPrefabs);
                    CreateEnemy($"GoblinEnemy_{packIndex + 1}_{member + 1}", pack.transform, hit.position,
                        center, roamRadius, perceptionRange, perceptionAngle, goblinPrefab, 1f, ground);
                    memberPositions.Add(hit.position);
                    spawned++;
                }
            }

            if (spawnLoveBomb)
            {
                spawned += SpawnLoveBombMonsters(loveBombCells, root.transform, smallMonster, mediumMonster,
                    smallMonsterCount, mediumMonsterCount, tileSize, roamRadius, perceptionRange, perceptionAngle, ground,
                    biome: loveBiome, seed: seed);
            }

            if (spawnLoveBombVillage)
            {
                spawned += SpawnLoveBombMonsters(loveBombVillageCells, root.transform, smallMonster, mediumMonster,
                    2, 1, tileSize, Mathf.Min(roamRadius, 4f), perceptionRange, perceptionAngle, ground,
                    "Love_Bomb_Village_Monsters");
            }

            if (spawnFungi)
            {
                spawned += SpawnFungiMonsters(fungiCells, root.transform, smallFungi, smallFungiCount,
                    mediumFungi, mediumFungiCount, bossFungi, bossFungiCount, guardianFungi, guardianFungiCount, tileSize, roamRadius,
                    perceptionRange, perceptionAngle, ground, seed, hasFungiArena, fungiArenaBossPosition);
            }

            if (spawnGoblinBoss)
            {
                spawned += SpawnGoblinBoss(root.transform, goblinBoss, goblinBossPosition, tileSize,
                    roamRadius, perceptionRange, perceptionAngle, ground);
            }

            // A blocked throne or a sparse forest must not remove a progression milestone.
            void EnsureBoss(int area, GameObject prefab, string groupName, string bossName, float size)
            {
                if (campaign.Bosses[area] || !prefab) return;
                var start = safeSpawnZones.Find(z => z.AreaId == area).SpawnPoint;
                foreach (var point in NavMesh.CalculateTriangulation().vertices)
                {
                    float distance = HorizontalDistance(start, point);
                    if (distance < 10 || distance > 35 || areaAt(point) != area) continue;
                    var path = new NavMeshPath();
                    if (!NavMesh.CalculatePath(start, point, NavMesh.AllAreas, path) ||
                        path.status != NavMeshPathStatus.PathComplete) continue;
                    var group = new GameObject(groupName).transform;
                    group.SetParent(root.transform, false);
                    CreateEnemy(bossName, group, point, point, 3, perceptionRange, perceptionAngle,
                        prefab, size, ground, area == 0 ? QueenHp : area == 1 ? 420 : 520,
                        area == 0 ? QueenArmor : area == 1 ? 5 : 6,
                        area == 0 ? QueenDamage : area == 1 ? 18 : 20, 2, area == 1 ? 250 : 300);
                    spawned++;
                    return;
                }
                Debug.LogError($"No reachable position for {bossName}.");
            }
            if (loveBiome && loveBiome.queenCount > 0)
                EnsureBoss(0, loveBiome.queen, "Love_Bomb_Monsters", "Love_Bomb_Queen_1", 3);
            EnsureBoss(1, goblinBoss, "Goblin_Boss", "GoblinBoss_1", 4.4f);
            if (bossFungiCount > 0) EnsureBoss(2, bossFungi, "Fungal_Enemies", "Fungi_Boss_1", 4.2f);
            GameObject player = FindPlayer();
            if (player == null && playerPrefab != null) player = Object.Instantiate(playerPrefab);
            if (player == null)
            {
                player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                player.name = "Player";
            }
            if (player != null)
            {
                player.tag = "Player";
                player.transform.localScale = Vector3.one * CharacterVisualScale;
                SetupPlayerController(player);
                var spawnZone = safeSpawnZones.Find(zone => zone.AreaId == DeveloperProgressState.StartArea);
                if (!spawnZone) throw new System.InvalidOperationException("Missing Goblin checkpoint");
                var respawn = player.GetComponent<PlayerRespawnController>();
                respawn.AreaAt = areaAt;
                respawn.SetSpawn(spawnZone);
                respawn.PlaceAtCheckpoint();
                campaign.Begin(player, parent);
                RestoreDefeatedBosses(campaign);
                Vector3 sample = spawnZone.SpawnPoint + new Vector3(1.1f, 0, 1.2f);
                MeatPickup.Spawn(campaign.transform, NavMesh.SamplePosition(sample, out var pickup, 1f,
                    NavMesh.AllAreas) ? pickup.position : spawnZone.SpawnPoint, false);
                foreach (EnemyPerception perception in root.GetComponentsInChildren<EnemyPerception>())
                    perception.SetTarget(player.transform);
                foreach (EnemyHealthBar healthBar in root.GetComponentsInChildren<EnemyHealthBar>())
                    healthBar.SetPlayerTarget(player.transform);

                Camera mainCamera = Camera.main;
                if (mainCamera == null)
                    mainCamera = Object.FindAnyObjectByType<Camera>();
                if (mainCamera != null)
                {
                    PlayerCameraFollow cameraFollow = mainCamera.GetComponent<PlayerCameraFollow>();
                    if (cameraFollow == null)
                        cameraFollow = mainCamera.gameObject.AddComponent<PlayerCameraFollow>();
                    cameraFollow.SetTarget(player.transform);
                }
            }

            Debug.Log($"[ForestEnemySpawner] {packCenters.Count} pack(s), {spawned} enemy(s) dibuat di sel hutan dan biome; Player ditempatkan di safe zone Goblin (area awal).");
        }

        private static List<SafeSpawnZone> CreateAreaSpawnZones(List<AreaSpawnCandidate> candidates,
            Transform parent, float tileSize, Collider ground, System.Func<Vector3, int> areaAt)
        {
            var zones = new List<SafeSpawnZone>();
            Physics.SyncTransforms();
            for (int area = 0; area < 3; area++)
            {
                var origin = candidates.Find(c => c.AreaId == area).Position;
                bool TryPlace(Vector3 point)
                {
                    if (!NavMesh.SamplePosition(point, out var hit, Mathf.Max(2, tileSize * 3), NavMesh.AllAreas)
                        || (areaAt != null && areaAt(hit.position) != area)) return false;
                    var floor = hit.position;
                    if (ground)
                    {
                        if (!ground.Raycast(new Ray(floor + Vector3.up * 2, Vector3.down), out var ray, 4)
                            || ray.normal.y < .75f || Mathf.Abs(ray.point.y - floor.y) > .45f) return false;
                        floor = ray.point;
                    }
                    if (Physics.CheckCapsule(floor + Vector3.up * .39f, floor + Vector3.up * .95f,
                        .26f, ~0, QueryTriggerInteraction.Ignore)) return false;
                    zones.Add(SafeSpawnZone.Create(floor, parent, area));
                    return true;
                }
                if (TryPlace(origin)) continue;
                var vertices = NavMesh.CalculateTriangulation().vertices;
                System.Array.Sort(vertices, (a,b) => (a-origin).sqrMagnitude.CompareTo((b-origin).sqrMagnitude));
                foreach (var vertex in vertices)
                    if (TryPlace(vertex)) break;
                if (zones.Count != area + 1)
                    throw new System.InvalidOperationException($"No clear NavMesh checkpoint for area {area}");
            }
            return zones;
        }

        private static int SpawnLoveBombMonsters(List<Vector3> cells, Transform root, GameObject smallMonster,
            GameObject mediumMonster, int smallCount, int mediumCount, float tileSize, float roamRadius,
            float perceptionRange, float perceptionAngle, Collider ground,
            string groupName = "Love_Bomb_Monsters", PCG.LoveBombBiomeConfig biome = null, int seed = 0)
        {
            smallCount = smallMonster != null ? Mathf.Max(0, smallCount) : 0;
            mediumCount = mediumMonster != null ? Mathf.Max(0, mediumCount) : 0;
            var shuffled = new List<Vector3>(cells);
            var cellSet = new HashSet<Vector2Int>();
            foreach (Vector3 cell in cells)
                cellSet.Add(ToCell(cell, tileSize));
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int other = Random.Range(0, i + 1);
                (shuffled[i], shuffled[other]) = (shuffled[other], shuffled[i]);
            }

            var occupied = new List<Vector3>();
            foreach (NavMeshAgent agent in root.GetComponentsInChildren<NavMeshAgent>())
                occupied.Add(agent.transform.position);

            Transform group = new GameObject(groupName).transform;
            group.SetParent(root, false);
            int elites = 0;
            if (biome != null)
            {
                var random = new System.Random(seed ^ 0x10BE);
                var tower = root.root.GetComponentInChildren<PCG.LoveBombWatchtower>();
                float towerHeight = tower != null ? tower.Height : 8.3f;
                float queenHeight = towerHeight * 0.75f;
                var arena = root.root.GetComponentInChildren<PCG.LoveBombCourt>();
                if (biome.queen && biome.queenCount > 0 && arena &&
                    NavMesh.SamplePosition(arena.transform.position, out var throne, 2f, NavMesh.AllAreas))
                {
                    CreateEnemy("Love_Bomb_Queen_1", group, throne.position, throne.position, 3f,
                        perceptionRange, perceptionAngle, biome.queen, queenHeight, ground,
                        QueenHp, QueenArmor, QueenDamage, 2.1f, 300, 1.25f, 2.15f);
                    occupied.Add(throne.position);
                    elites++;
                }
                else
                    elites += SpawnVariant(shuffled, cellSet, occupied, group, biome.queen, Mathf.Clamp(biome.queenCount, 0, 1),
                    tileSize, roamRadius, perceptionRange, perceptionAngle, ground,
                    "Love_Bomb_Queen", queenHeight, QueenHp, QueenArmor, QueenDamage, 2.1f, 300, 1.25f, 2.15f, 7.5f, random);
                elites += SpawnVariant(shuffled, cellSet, occupied, group, biome.guardian, biome.guardianCount,
                    tileSize, roamRadius, perceptionRange, perceptionAngle, ground,
                    "Love_Bomb_Guardian", towerHeight * 0.5f, 190, 5, 14, 1.8f, 90, 1.35f, 2f, 5f, random);
            }
            int smallSpawned = 0;
            int mediumSpawned = 0;
            foreach (Vector3 point in shuffled)
            {
                if (smallSpawned >= smallCount && mediumSpawned >= mediumCount)
                    break;
                if (!TrySampleForestPosition(point, tileSize, cellSet, out NavMeshHit hit) ||
                    occupied.Exists(position => HorizontalDistance(position, hit.position) < 3f))
                    continue;

                bool useSmall = smallSpawned < smallCount &&
                    (mediumSpawned >= mediumCount || smallSpawned <= mediumSpawned);
                GameObject prefab = useSmall ? smallMonster : mediumMonster;
                int index = useSmall ? ++smallSpawned : ++mediumSpawned;
                CreateEnemy($"{prefab.name}_{index}", group, hit.position, hit.position, roamRadius,
                    perceptionRange, perceptionAngle, prefab, useSmall ? 0.9f : 1.4f,
                    ground);
                occupied.Add(hit.position);
            }

            return elites + smallSpawned + mediumSpawned;
        }

        private static int SpawnFungiMonsters(List<Vector3> cells, Transform root,
            GameObject smallPrefab, int smallCount, GameObject mediumPrefab, int mediumCount,
            GameObject bossPrefab, int bossCount, GameObject guardianPrefab, int guardianCount, float tileSize, float roamRadius,
            float perceptionRange, float perceptionAngle, Collider ground, int seed,
            bool hasArenaPosition, Vector3 arenaPosition)
        {
            smallCount = smallPrefab != null ? Mathf.Max(0, smallCount) : 0;
            mediumCount = mediumPrefab != null ? Mathf.Max(0, mediumCount) : 0;
            bossCount = bossPrefab != null ? Mathf.Clamp(bossCount, 0, 1) : 0;
            guardianCount = guardianPrefab != null ? Mathf.Max(0, guardianCount) : 0;

            var shuffled = new List<Vector3>(cells);
            var cellSet = new HashSet<Vector2Int>();
            foreach (Vector3 cell in cells) cellSet.Add(ToCell(cell, tileSize));
            var random = new System.Random(seed ^ 0x2D41A7);
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int other = random.Next(i + 1);
                (shuffled[i], shuffled[other]) = (shuffled[other], shuffled[i]);
            }

            var occupied = new List<Vector3>();
            foreach (NavMeshAgent agent in root.GetComponentsInChildren<NavMeshAgent>())
                occupied.Add(agent.transform.position);

            Transform group = new GameObject("Fungal_Enemies").transform;
            group.SetParent(root, false);
            int spawned = 0;
            // Place the boss first so the area can still get its signature encounter if space is tight.
            NavMeshHit arenaHit = default;
            bool arenaBossPlaced = hasArenaPosition && bossPrefab != null && bossCount > 0 &&
                NavMesh.SamplePosition(arenaPosition, out arenaHit, Mathf.Max(2f, tileSize * 3f), NavMesh.AllAreas);
            if (arenaBossPlaced)
            {
                CreateEnemy("Fungi_Boss_1", group, arenaHit.position, arenaHit.position,
                    7.5f, perceptionRange * 1.2f, perceptionAngle, bossPrefab, 4.2f, ground,
                    520, 6, 20, 2.1f, 300, 1.25f, 2.15f);
                occupied.Add(arenaHit.position);
                spawned++;
            }
            spawned += SpawnVariant(shuffled, cellSet, occupied, group, bossPrefab, bossCount - (arenaBossPlaced ? 1 : 0),
                tileSize, roamRadius, perceptionRange * 1.2f, perceptionAngle, ground,
                "Fungi_Boss", 4.2f, 520, 6, 20, 2.1f, 300, 1.25f, 2.15f, 7.5f, random);
            spawned += SpawnVariant(shuffled, cellSet, occupied, group, guardianPrefab, guardianCount,
                tileSize, roamRadius, perceptionRange * 1.1f, perceptionAngle, ground,
                "Fungi_Guardian", 2.25f, 235, 5, 16, 1.9f, 130, 1.35f, 2.05f, 5.25f, random);
            spawned += SpawnVariant(shuffled, cellSet, occupied, group, mediumPrefab, mediumCount,
                tileSize, roamRadius * 0.85f, perceptionRange, perceptionAngle, ground,
                "Fungi_Medium", 1.75f, 125, 2, 12, 1.5f, 70, 1.45f, 2.15f, 4f, random);
            spawned += SpawnVariant(shuffled, cellSet, occupied, group, smallPrefab, smallCount,
                tileSize, roamRadius * 0.7f, perceptionRange * 0.8f, perceptionAngle, ground,
                "Fungi_Small", 1f, 45, 0, 6, 1.2f, 25, 1.75f, 2.6f, 2.8f, random);
            return spawned;
        }

        private static int SpawnVariant(List<Vector3> shuffled, HashSet<Vector2Int> cellSet,
            List<Vector3> occupied, Transform group, GameObject prefab, int count, float tileSize,
            float roamRadius, float perceptionRange, float perceptionAngle, Collider ground,
            string namePrefix, float height, int health, int defense, int damage, float cooldown,
            int reward, float patrolSpeed, float chaseSpeed, float minimumSpacing, System.Random random)
        {
            if (prefab == null || count <= 0) return 0;
            int spawned = 0;
            for (int i = 0; i < shuffled.Count && spawned < count; i++)
            {
                if (!TrySampleForestPosition(shuffled[i], tileSize, cellSet, out NavMeshHit hit))
                    continue;
                float spacing = minimumSpacing + (float)random.NextDouble() * 1.25f;
                if (occupied.Exists(position => HorizontalDistance(position, hit.position) < spacing))
                    continue;

                Vector3 position = hit.position;
                CreateEnemy($"{namePrefix}_{spawned + 1}", group, position, position,
                    roamRadius, perceptionRange, perceptionAngle, prefab, height, ground,
                    health, defense, damage, cooldown, reward, patrolSpeed, chaseSpeed);
                occupied.Add(position);
                spawned++;
            }
            return spawned;
        }

        // Boss goblin sengaja tidak memakai TrySampleForestPosition: posisinya di tengah
        // kawasan perumahan (desa) area goblin, bukan di sel hutan. Jumlahnya dipaku 1.
        private static int SpawnGoblinBoss(Transform root, GameObject prefab, Vector3 position, float tileSize,
            float roamRadius, float perceptionRange, float perceptionAngle, Collider ground)
        {
            if (prefab == null) return 0;

            float sampleRadius = Mathf.Max(2f, tileSize * 3f);
            if (!NavMesh.SamplePosition(position, out NavMeshHit hit, sampleRadius, NavMesh.AllAreas))
            {
                Debug.LogWarning("ForestEnemySpawner: titik tengah desa goblin tidak berada di NavMesh; Goblin Boss tidak dibuat.");
                return 0;
            }

            Transform group = new GameObject("Goblin_Boss").transform;
            group.SetParent(root, false);
            CreateEnemy("GoblinBoss_1", group, hit.position, hit.position, Mathf.Max(2f, roamRadius * 0.6f),
                perceptionRange * 1.2f, perceptionAngle, prefab, 4.4f, ground,
                420, 5, 18, 2f, 250, 1.5f, 2.1f);
            Debug.Log("[ForestEnemySpawner] 1 Goblin Boss dibuat di kawasan perumahan area goblin.");
            return 1;
        }

        private static void CreateEnemy(string name, Transform parent, Vector3 position, Vector3 center,
            float roamRadius, float perceptionRange, float perceptionAngle, GameObject prefab = null,
            float height = 1f, Collider ground = null,
            int configuredHealth = -1, int configuredDefense = -1, int configuredDamage = 8,
            float configuredCooldown = 1.4f, int configuredReward = 25,
            float patrolSpeed = 1.8f, float chaseSpeed = 2f)
        {
            var campaign = parent.GetComponentInParent<Campaign>();
            int area = parent.name.StartsWith("Love_Bomb") ? 0 : parent.name == "Fungal_Enemies" ? 2 : 1;
            bool boss = name.StartsWith("Love_Bomb_Queen") || name.StartsWith("GoblinBoss") || name.StartsWith("Fungi_Boss");
            int level = boss ? BossLevels[Mathf.Clamp(area, 0, BossLevels.Length - 1)]
                : ResolveArchetypeLevel(area, name, prefab, height);
            GameObject enemy = new GameObject(name);
            enemy.transform.SetParent(parent, false);
            enemy.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));

            GameObject visual = null;
            if (prefab == null)
            {
                GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                visual = body;
                body.name = "VisualBody";
                body.transform.SetParent(enemy.transform, false);
                body.transform.localPosition = Vector3.up * CharacterVisualScale;
                body.transform.localScale = Vector3.one * CharacterVisualScale;
                Object.Destroy(body.GetComponent<Collider>());
                Material material = GetEnemyMaterial();
                if (material != null)
                    body.GetComponent<Renderer>().sharedMaterial = material;
            }
            else
            {
                visual = Object.Instantiate(prefab, enemy.transform, false);
                Bounds bounds = GetVisualBounds(visual);
                if (bounds.size.y > 0.001f)
                {
                    float scale = height / bounds.size.y;
                    Vector3 bottom = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                    visual.transform.localScale *= scale;
                    visual.transform.position = position + (visual.transform.position - bottom) * scale;
                }
            }

            NavMeshAgent agent = enemy.AddComponent<NavMeshAgent>();
            agent.radius = 0.2f;
            agent.height = height;
            agent.speed = 1.8f;
            agent.acceleration = 8f;
            agent.angularSpeed = 360f;
            agent.stoppingDistance = 0.25f;
            agent.autoBraking = true;
            CapsuleCollider combatCollider = enemy.AddComponent<CapsuleCollider>();
            combatCollider.height = Mathf.Max(height, 0.8f);
            combatCollider.radius = Mathf.Clamp(height * 0.22f, 0.2f, 0.45f);
            combatCollider.center = Vector3.up * combatCollider.height * 0.5f;
            CombatantHealth health = enemy.AddComponent<CombatantHealth>();
            int resolvedHealth = configuredHealth > 0 ? configuredHealth : Mathf.RoundToInt(height < 1.1f ? 45 : 75);
            int resolvedDefense = configuredDefense >= 0 ? configuredDefense : Mathf.RoundToInt(height < 1.1f ? 1 : 3);
            int attackDamage = configuredDamage;

            if (boss)
            {
                // Boss memakai rumus level, bukan base stat per boss yang berbeda-beda.
                resolvedHealth = BossHealth(level);
                resolvedDefense = BossDefense(level);
                attackDamage = BossDamage(level);
            }
            float difficultyMultiplier = campaign && campaign.Progress
                ? campaign.Progress.GetDifficultyMultiplier(area) : 1f;
            resolvedHealth = Mathf.Max(1, Mathf.RoundToInt(resolvedHealth * difficultyMultiplier));
            attackDamage = Mathf.Max(1, Mathf.RoundToInt(attackDamage * difficultyMultiplier));

            health.Configure(resolvedHealth, resolvedDefense);
            enemy.AddComponent<MonsterConqueror.UI.EnemyHealthBar>().Configure(height);
            bool fungalPlant = area == 2 && prefab != null &&
                (prefab.name.Contains("Capmauler") || prefab.name.Contains("CarnivorousPlant"));
            float attackRange = fungalPlant ? 8.5f : height > 2.5f ? 2.6f : height > 1.4f ? 1.9f : 1.5f;
            enemy.AddComponent<EnemyCombatAI>().Configure(attackDamage, configuredReward, configuredCooldown, attackRange);
            if (visual != null && visual.TryGetComponent(out LoveBombMonsterGait gait))
            {
                agent.radius = Mathf.Clamp(height * 0.22f, 0.2f, 0.9f);
                combatCollider.radius = agent.radius;
                gait.Configure(ground, agent);
            }

            EnemyPerception perception = enemy.AddComponent<EnemyPerception>();
            perception.Configure(perceptionRange, perceptionAngle);
            ForestEnemyFSM fsm = enemy.AddComponent<ForestEnemyFSM>();
            // Enemy hanya boleh berpatroli dan mengejar target di wilayah areanya sendiri.
            fsm.Configure(center, roamRadius, patrolSpeed, chaseSpeed, area, campaign.AreaAt);
            var combat = enemy.GetComponent<EnemyCombatAI>();
            combat.BindVisual(visual.transform);
            combat.Campaign = campaign;
            combat.Area = area;
            combat.Level = level;
            if (area == 2)
                enemy.AddComponent<FungiEnemyAnimation>().Bind(visual.transform);
            if (boss)
                campaign.RegisterBoss(area, combat, prefab);
            else
            {
                int baseDamage = configuredDamage;
                campaign.RegisterMember(parent, area, combat, () =>
                    CreateEnemy(name, parent, position, center, roamRadius, perceptionRange, perceptionAngle,
                        prefab, height, ground, configuredHealth, configuredDefense, baseDamage,
                        configuredCooldown, configuredReward, patrolSpeed, chaseSpeed));
            }
        }

        private static int ResolveArchetypeLevel(int area, string enemyName, GameObject prefab, float height)
        {
            string type = (enemyName + " " + (prefab ? prefab.name : string.Empty)).ToLowerInvariant();
            // Area progression floors: Goblin small starts at 1, Love Bomb at 10,
            // and Fungi at 20. Variants within an area step up from that floor.
            int areaFloor = area == DeveloperProgressState.StartArea ? 1
                : area == DeveloperProgressState.SecondArea ? 10 : 20;
            int variantOffset = type.Contains("guardian") || type.Contains("elite") ? 7
                : type.Contains("medium") || height >= 1.35f ? 4 : 0;
            return areaFloor + variantOffset;
        }

        public static Bounds GetVisualBounds(GameObject visual)
        {
            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>();
            bool hasBounds = false;
            Bounds bounds = default;
            foreach (Renderer renderer in renderers)
            {
                if (renderer is SkinnedMeshRenderer skinned && skinned.sharedMesh != null)
                {
                    Mesh baked = new Mesh();
                    try
                    {
                        skinned.BakeMesh(baked);
                        Quaternion rotation = skinned.transform.rotation;
                        Vector3 origin = skinned.transform.position;
                        foreach (Vector3 vertex in baked.vertices)
                        {
                            Vector3 point = origin + rotation * vertex;
                            if (!hasBounds)
                            {
                                bounds = new Bounds(point, Vector3.zero);
                                hasBounds = true;
                            }
                            else bounds.Encapsulate(point);
                        }
                    }
                    finally
                    {
                        if (Application.isPlaying) Object.Destroy(baked);
                        else Object.DestroyImmediate(baked);
                    }
                    continue;
                }
                if (!hasBounds)
                {
                    bounds = renderer.bounds;
                    hasBounds = true;
                }
                else bounds.Encapsulate(renderer.bounds);
            }
            return hasBounds ? bounds : new Bounds(visual.transform.position, Vector3.zero);
        }

        // Boss yang sudah dikalahkan di sesi ini dipulihkan sebagai corpse recruitable,
        // bukan sebagai boss aktif yang harus dilawan ulang.
        private static void RestoreDefeatedBosses(Campaign campaign)
        {
            if (campaign == null || campaign.Progress == null)
                return;

            bool changed = false;
            for (int area = 0; area < campaign.Bosses.Length; area++)
            {
                BossEncounter boss = campaign.Bosses[area];
                if (boss == null || !campaign.Progress.IsBossDefeated(area))
                    continue;
                if (!boss.Defeated)
                    boss.RestoreDefeatedState();
                changed = true;
            }
            if (changed)
                campaign.Refresh();
        }

        private static GameObject FindPlayer()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            return player != null ? player : GameObject.Find("Player");
        }

        private static GameObject SelectRandomPrefab(GameObject[] prefabs)
        {
            if (prefabs == null || prefabs.Length == 0)
                return null;

            int start = Random.Range(0, prefabs.Length);
            for (int offset = 0; offset < prefabs.Length; offset++)
            {
                GameObject prefab = prefabs[(start + offset) % prefabs.Length];
                if (prefab != null)
                    return prefab;
            }
            return null;
        }

        private static bool TryFindPackMemberPosition(
            List<Vector3> forestCells,
            HashSet<Vector2Int> forestCellSet,
            Vector3 center,
            float tileSize,
            float spread,
            List<Vector3> existingMembers,
            out NavMeshHit result)
        {
            for (int attempt = 0; attempt < 40; attempt++)
            {
                Vector3 candidate = forestCells[Random.Range(0, forestCells.Count)];
                if (HorizontalDistance(candidate, center) > spread)
                    continue;
                if (!TrySampleForestPosition(candidate, tileSize, forestCellSet, out NavMeshHit hit))
                    continue;
                if (HorizontalDistance(hit.position, center) > spread + tileSize * 0.5f)
                    continue;

                bool overlaps = false;
                foreach (Vector3 existing in existingMembers)
                {
                    if (HorizontalDistance(existing, hit.position) < 1.5f)
                    {
                        overlaps = true;
                        break;
                    }
                }
                if (overlaps)
                    continue;

                result = hit;
                return true;
            }

            result = default;
            return false;
        }

        private static bool TrySampleForestPosition(
            Vector3 candidate,
            float tileSize,
            HashSet<Vector2Int> forestCellSet,
            out NavMeshHit hit)
        {
            float sampleRadius = Mathf.Max(0.5f, tileSize * 0.55f);
            if (NavMesh.SamplePosition(candidate, out hit, sampleRadius, NavMesh.AllAreas) &&
                forestCellSet.Contains(ToCell(hit.position, tileSize)))
                return true;

            hit = default;
            return false;
        }

        private static Vector2Int ToCell(Vector3 position, float tileSize)
        {
            float safeTileSize = Mathf.Max(0.01f, tileSize);
            return new Vector2Int(
                Mathf.RoundToInt(position.x / safeTileSize),
                Mathf.RoundToInt(position.z / safeTileSize));
        }

        private static float HorizontalDistance(Vector3 a, Vector3 b)
        {
            return Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
        }

        private static void SetupPlayerController(GameObject player)
        {
            CapsuleCollider oldCapsule = player.GetComponent<CapsuleCollider>();
            if (oldCapsule != null)
                Object.Destroy(oldCapsule);

            CharacterController controller = player.GetComponent<CharacterController>();
            if (controller == null)
                controller = player.AddComponent<CharacterController>();

            controller.skinWidth = .025f;
            controller.height = 2f;
            controller.radius = 0.45f;
            controller.center = Vector3.zero;
            controller.slopeLimit = 45f;
            controller.stepOffset = 0.3f;

            if (player.GetComponent<SimplePlayerController>() == null)
                player.AddComponent<SimplePlayerController>();

            if (player.GetComponent<CombatantHealth>() == null)
                player.AddComponent<CombatantHealth>();
            PlayerRuntimeStats stats = player.GetComponent<PlayerRuntimeStats>();
            if (stats == null) stats = player.AddComponent<PlayerRuntimeStats>();
            player.GetComponent<CombatantHealth>().Configure(stats.MaxHp, stats.Defense);
            if (player.GetComponent<PlayerActionController>() == null)
                player.AddComponent<PlayerActionController>();
            if (player.GetComponent<PlayerInteractionController>() == null)
                player.AddComponent<PlayerInteractionController>();
            if (player.GetComponent<PlayerCommandInput>() == null)
                player.AddComponent<PlayerCommandInput>();
            if (player.GetComponent<PlayerRespawnController>() == null)
                player.AddComponent<PlayerRespawnController>();
            if (player.GetComponent<DeveloperProgressState>() == null)
                player.AddComponent<DeveloperProgressState>();
            if (player.GetComponent<PlayerExperience>() == null)
                player.AddComponent<PlayerExperience>();
            if (player.GetComponent<MonsterConqueror.UI.PlayerStatusHUD>() == null)
                player.AddComponent<MonsterConqueror.UI.PlayerStatusHUD>();
            if (player.GetComponent<MonsterConqueror.UI.PauseMenu>() == null)
                player.AddComponent<MonsterConqueror.UI.PauseMenu>();
            if (player.GetComponent<MonsterConqueror.UI.UpgradePanel>() == null)
                player.AddComponent<MonsterConqueror.UI.UpgradePanel>();
        }

        private static Material GetEnemyMaterial()
        {
            if (sharedEnemyMaterial != null)
                return sharedEnemyMaterial;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            if (shader == null)
                shader = Shader.Find("Hidden/InternalErrorShader");

            if (shader == null)
            {
                Debug.LogError("ForestEnemySpawner: tidak menemukan shader untuk material enemy.");
                return null;
            }

            sharedEnemyMaterial = new Material(shader)
            {
                name = "Runtime_Forest_Enemy_Material",
                color = new Color(0.75f, 0.12f, 0.08f)
            };
            return sharedEnemyMaterial;
        }
    }
}
