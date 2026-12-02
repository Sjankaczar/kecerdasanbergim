using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using MonsterConqueror.UI;

namespace MonsterConqueror.AI
{
    public static class ForestEnemySpawner
    {
        private const float CharacterVisualScale = 0.5f;
        private static Material sharedEnemyMaterial;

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
            Transform parent)
        {
            if (forestCells == null || forestCells.Count == 0 || packCount <= 0 || enemiesPerPack <= 0)
            {
                Debug.LogWarning("Forest enemy tidak dibuat: sel hutan kosong atau jumlah pack 0.");
                return;
            }

            GameObject root = new GameObject("Forest_Enemy_Packs");
            if (parent != null)
                root.transform.SetParent(parent, true);

            List<Vector3> candidates = new List<Vector3>(forestCells);
            HashSet<Vector2Int> forestCellSet = new HashSet<Vector2Int>();
            foreach (Vector3 point in forestCells)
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

                    GameObject enemy = new GameObject($"ForestEnemy_{packIndex + 1}_{member + 1}");
                    enemy.transform.SetParent(pack.transform, true);
                    enemy.transform.position = hit.position;
                    enemy.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

                    GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    body.name = "VisualBody";
                    body.transform.SetParent(enemy.transform, false);
                    body.transform.localPosition = Vector3.up * CharacterVisualScale;
                    body.transform.localScale = Vector3.one * CharacterVisualScale;
                    Collider bodyCollider = body.GetComponent<Collider>();
                    if (bodyCollider != null)
                        Object.Destroy(bodyCollider);

                    Renderer renderer = body.GetComponent<Renderer>();
                    if (renderer != null)
                    {
                        Material enemyMaterial = GetEnemyMaterial();
                        if (enemyMaterial != null)
                            renderer.sharedMaterial = enemyMaterial;
                    }

                    NavMeshAgent agent = enemy.AddComponent<NavMeshAgent>();
                    agent.radius = 0.2f;
                    agent.height = 1f;
                    agent.speed = 1.8f;
                    agent.acceleration = 8f;
                    agent.angularSpeed = 360f;
                    agent.stoppingDistance = 0.25f;
                    agent.autoBraking = true;

                    EnemyPerception perception = enemy.AddComponent<EnemyPerception>();
                    perception.Configure(perceptionRange, perceptionAngle);
                    memberPositions.Add(hit.position);

                    ForestEnemyFSM fsm = enemy.AddComponent<ForestEnemyFSM>();
                    fsm.Configure(center, roamRadius);
                    spawned++;
                }
            }

            GameObject player = FindPlayer();
            if (player == null && playerPrefab != null && packCenters.Count > 0)
                player = Object.Instantiate(playerPrefab);
            if (player == null && packCenters.Count > 0)
            {
                player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                player.name = "Player";
            }

            if (player != null)
            {
                player.tag = "Player";
                player.transform.localScale = Vector3.one * CharacterVisualScale;
                if (packCenters.Count > 0 &&
                    TryFindPlayerSpawn(forestCells, forestCellSet, packCenters[0], tileSize,
                        Mathf.Min(6f, roamRadius), out NavMeshHit playerHit))
                {
                    PlaceColliderOnGround(player, playerHit.position);
                }

                SetupPlayerController(player);
                foreach (EnemyPerception perception in root.GetComponentsInChildren<EnemyPerception>())
                    perception.SetTarget(player.transform);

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
            else if (player == null)
            {
                Debug.LogWarning("ForestEnemySpawner: objek Player tidak ditemukan dan Player Prefab belum diisi.");
            }

            Debug.Log($"[ForestEnemySpawner] {packCenters.Count} pack(s), {spawned} enemy(s) dibuat di sel hutan; Player ditempatkan dekat pack pertama jika tersedia.");
        }

        private static GameObject FindPlayer()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            return player != null ? player : GameObject.Find("Player");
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

        private static bool TryFindPlayerSpawn(
            List<Vector3> forestCells,
            HashSet<Vector2Int> forestCellSet,
            Vector3 packCenter,
            float tileSize,
            float desiredDistance,
            out NavMeshHit result)
        {
            Vector3 best = default;
            float bestDistanceError = float.MaxValue;
            bool found = false;
            foreach (Vector3 candidate in forestCells)
            {
                float distance = HorizontalDistance(candidate, packCenter);
                if (distance < 3f || distance > desiredDistance + 2f)
                    continue;
                if (!TrySampleForestPosition(candidate, tileSize, forestCellSet, out NavMeshHit hit))
                    continue;

                float error = Mathf.Abs(HorizontalDistance(hit.position, packCenter) - desiredDistance);
                if (error < bestDistanceError)
                {
                    best = hit.position;
                    bestDistanceError = error;
                    found = true;
                }
            }

            result = found ? new NavMeshHit { position = best } : default;
            return found;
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

        private static void PlaceColliderOnGround(GameObject player, Vector3 groundPosition)
        {
            Collider playerCollider = player.GetComponentInChildren<Collider>();
            if (playerCollider == null)
            {
                player.transform.position = groundPosition;
                return;
            }

            float colliderBottomOffset = player.transform.position.y - playerCollider.bounds.min.y;
            player.transform.position = groundPosition + Vector3.up * colliderBottomOffset;
        }

        private static void SetupPlayerController(GameObject player)
        {
            CapsuleCollider oldCapsule = player.GetComponent<CapsuleCollider>();
            if (oldCapsule != null)
                Object.Destroy(oldCapsule);

            CharacterController controller = player.GetComponent<CharacterController>();
            if (controller == null)
                controller = player.AddComponent<CharacterController>();

            controller.height = 2f;
            controller.radius = 0.45f;
            controller.center = Vector3.zero;
            controller.slopeLimit = 45f;
            controller.stepOffset = 0.3f;

            if (player.GetComponent<SimplePlayerController>() == null)
                player.AddComponent<SimplePlayerController>();

            PlayerExperience experience = player.GetComponent<PlayerExperience>();
            if (experience == null)
                experience = player.AddComponent<PlayerExperience>();
            ExperienceBarUI.EnsureInstance(experience);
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
