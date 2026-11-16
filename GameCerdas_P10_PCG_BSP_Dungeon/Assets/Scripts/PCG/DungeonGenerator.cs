using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

public class DungeonGenerator : MonoBehaviour
{
    [Header("Dungeon Size")]
    [SerializeField] private int mapWidth = 60;
    [SerializeField] private int mapHeight = 40;
    [SerializeField] private float tileSize = 1f;

    [Header("BSP Settings")]
    [SerializeField] private int minLeafSize = 12;
    [SerializeField] private int maxLeafSize = 20;

    [Header("Room Settings")]
    [SerializeField] private int minRoomSize = 5;
    [SerializeField] private int roomMargin = 2;

    [Header("Corridor Settings")]
    [SerializeField, Min(1)] private int corridorWidth = 3;

    [Header("Generation")]
    [SerializeField] private int seed = 12345;
    [SerializeField] private bool randomSeed;

    [Header("Prefabs")]
    [SerializeField] private GameObject floorPrefab;
    [SerializeField] private GameObject wallPrefab;
    [SerializeField] private GameObject goalPrefab;
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private GameObject itemPrefab;
    [SerializeField] private GameObject bossPrefab;
    [SerializeField] private GameObject treasurePrefab;

    [Header("Navigation")]
    [SerializeField] private NavMeshSurface navMeshSurface;

    [Header("Spawn Settings")]
    [SerializeField] private int enemyCount = 8;
    [SerializeField] private int itemCount = 5;
    [SerializeField] private int safeRoomCount = 1;
    [SerializeField, Min(0f)] private float enemySpawnSeparation = 2.5f;
    [SerializeField, Min(1f)] private float bossScale = 3f;

    private TileType[,] grid;
    private BSPNode rootNode;
    private readonly List<BSPNode> leafNodes = new List<BSPNode>();
    private readonly List<DungeonRoom> rooms = new List<DungeonRoom>();
    private Transform levelRoot;
    private Vector2Int startPosition;
    private Vector2Int goalPosition;
    private Vector2Int bossSpawnPosition;
    private Vector3 bossFacingDirection;
    private DungeonRoom goalRoom;
    private DungeonRoom treasureRoom;
    private SeedDisplayUI seedDisplay;
    private Coroutine generationRoutine;

    private void Start()
    {
        GenerateDungeon();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            seed++;
            GenerateDungeon();
        }
    }

    public void GenerateDungeon()
    {
        if (!HasValidSettings())
        {
            return;
        }

        if (generationRoutine != null)
        {
            StopCoroutine(generationRoutine);
            generationRoutine = null;
        }

        if (navMeshSurface == null)
        {
            navMeshSurface = FindAnyObjectByType<NavMeshSurface>();
        }

        ClearDungeon();
        SetupSeed();
        UpdateSeedDisplay();
        InitializeGrid();
        CreateBSP();
        CreateRooms();

        if (rooms.Count < 2)
        {
            Debug.LogWarning("Dungeon tidak dapat dibuat: minimal dua room diperlukan.", this);
            return;
        }

        PlaceStartAndGoal();
        CreateCorridors();
        if (!PlaceGoalBehindBoss())
        {
            Debug.LogWarning("Dungeon tidak valid: tidak ada tile Goal tepat di belakang boss.", this);
            return;
        }
        MarkStartAndGoalTiles();

        if (!ValidateDungeon())
        {
            Debug.LogWarning("Dungeon tidak valid; level tidak dibangun.", this);
            return;
        }

        BuildDungeon();
        generationRoutine = StartCoroutine(FinishDungeonGeneration());
    }

    private System.Collections.IEnumerator FinishDungeonGeneration()
    {
        // Let Unity finish destroying the previous generated level before collecting scene geometry.
        yield return null;

        if (navMeshSurface == null)
        {
            Debug.LogError("NavMeshSurface tidak ditemukan. Tambahkan NavMeshSurface ke scene dan hubungkan ke DungeonGenerator.", this);
            generationRoutine = null;
            yield break;
        }

        navMeshSurface.BuildNavMesh();
        SpawnGameplayObjects();
        Debug.Log("Dungeon and NavMesh generated with seed: " + seed, this);
        generationRoutine = null;
    }

    private bool HasValidSettings()
    {
        if (mapWidth < 5 || mapHeight < 5 || tileSize <= 0f ||
            minLeafSize < 2 || maxLeafSize < minLeafSize ||
            minRoomSize < 1 || roomMargin < 0 || corridorWidth < 1)
        {
            Debug.LogError("Pengaturan dungeon tidak valid. Periksa ukuran map, BSP, room, dan tile size.", this);
            return false;
        }

        if (floorPrefab == null || wallPrefab == null || goalPrefab == null)
        {
            Debug.LogError("Masukkan Floor, Wall, dan Goal Prefab pada Inspector DungeonGenerator.", this);
            return false;
        }

        return true;
    }

    private void SetupSeed()
    {
        if (randomSeed)
        {
            seed = System.DateTime.Now.GetHashCode();
        }

        Random.InitState(seed);
    }

    private void UpdateSeedDisplay()
    {
        if (seedDisplay == null)
        {
            seedDisplay = FindAnyObjectByType<SeedDisplayUI>();
            if (seedDisplay == null)
            {
                seedDisplay = SeedDisplayUI.CreateInstance();
            }
        }

        seedDisplay.SetSeed(seed);
        seedDisplay.HideGoalReached();
    }

    private void InitializeGrid()
    {
        grid = new TileType[mapWidth, mapHeight];

        for (int x = 0; x < mapWidth; x++)
        {
            for (int y = 0; y < mapHeight; y++)
            {
                grid[x, y] = TileType.Wall;
            }
        }
    }

    private void CreateBSP()
    {
        rootNode = new BSPNode(1, 1, mapWidth - 2, mapHeight - 2);
        leafNodes.Clear();
        SplitNode(rootNode);
    }

    private void SplitNode(BSPNode node)
    {
        if (node.width <= maxLeafSize && node.height <= maxLeafSize)
        {
            leafNodes.Add(node);
            return;
        }

        bool splitHorizontal;
        if (node.width > node.height * 1.25f)
        {
            splitHorizontal = false;
        }
        else if (node.height > node.width * 1.25f)
        {
            splitHorizontal = true;
        }
        else
        {
            splitHorizontal = Random.value > 0.5f;
        }

        if (splitHorizontal)
        {
            SplitHorizontal(node);
        }
        else
        {
            SplitVertical(node);
        }
    }

    private void SplitHorizontal(BSPNode node)
    {
        if (node.height < minLeafSize * 2)
        {
            leafNodes.Add(node);
            return;
        }

        int split = Random.Range(minLeafSize, node.height - minLeafSize);
        node.left = new BSPNode(node.x, node.y, node.width, split);
        node.right = new BSPNode(node.x, node.y + split, node.width, node.height - split);
        SplitNode(node.left);
        SplitNode(node.right);
    }

    private void SplitVertical(BSPNode node)
    {
        if (node.width < minLeafSize * 2)
        {
            leafNodes.Add(node);
            return;
        }

        int split = Random.Range(minLeafSize, node.width - minLeafSize);
        node.left = new BSPNode(node.x, node.y, split, node.height);
        node.right = new BSPNode(node.x + split, node.y, node.width - split, node.height);
        SplitNode(node.left);
        SplitNode(node.right);
    }

    private void CreateRooms()
    {
        rooms.Clear();

        foreach (BSPNode leaf in leafNodes)
        {
            int maxWidth = leaf.width - roomMargin * 2;
            int maxHeight = leaf.height - roomMargin * 2;
            if (maxWidth < minRoomSize || maxHeight < minRoomSize)
            {
                continue;
            }

            int roomWidth = Random.Range(minRoomSize, maxWidth + 1);
            int roomHeight = Random.Range(minRoomSize, maxHeight + 1);
            int maxXOffset = leaf.width - roomWidth - roomMargin;
            int maxYOffset = leaf.height - roomHeight - roomMargin;
            int roomX = leaf.x + Random.Range(roomMargin, maxXOffset + 1);
            int roomY = leaf.y + Random.Range(roomMargin, maxYOffset + 1);

            DungeonRoom room = new DungeonRoom(roomX, roomY, roomWidth, roomHeight);
            leaf.room = room;
            rooms.Add(room);
            CarveRoom(room);
        }
    }

    private void CarveRoom(DungeonRoom room)
    {
        for (int x = room.x; x < room.x + room.width; x++)
        {
            for (int y = room.y; y < room.y + room.height; y++)
            {
                if (IsInsideGrid(x, y))
                {
                    grid[x, y] = TileType.Floor;
                }
            }
        }
    }

    private bool IsInsideGrid(int x, int y)
    {
        return x >= 0 && x < mapWidth && y >= 0 && y < mapHeight;
    }

    private void CreateCorridors()
    {
        List<DungeonRoom> chain = new List<DungeonRoom>();
        foreach (DungeonRoom room in rooms)
        {
            if (room != goalRoom)
            {
                chain.Add(room);
            }
        }

        for (int i = 0; i < chain.Count - 1; i++)
        {
            CreateCorridorAvoidingGoal(chain[i].Center, chain[i + 1].Center);
        }

        if (goalRoom != null && chain.Count > 0)
        {
            DungeonRoom connector = FindNearestRoom(goalRoom, chain);
            CreateGoalRoomCorridor(connector);
            SealGoalRoomOpenings(connector.Center);
        }
    }

    private void CreateGoalRoomCorridor(DungeonRoom connector)
    {
        Vector2Int target = connector.Center;
        Vector2Int delta = target - goalRoom.Center;
        bool horizontalFirst = Mathf.Abs(delta.x) >= Mathf.Abs(delta.y);

        List<(bool horizontal, bool positive)> options = new List<(bool, bool)>();
        if (horizontalFirst)
        {
            options.Add((true, delta.x >= 0));
            options.Add((true, delta.x < 0));
            options.Add((false, delta.y >= 0));
            options.Add((false, delta.y < 0));
        }
        else
        {
            options.Add((false, delta.y >= 0));
            options.Add((false, delta.y < 0));
            options.Add((true, delta.x >= 0));
            options.Add((true, delta.x < 0));
        }

        foreach ((bool horizontal, bool positive) in options)
        {
            if (TryCarveGoalDoor(horizontal, positive, out Vector2Int outer))
            {
                CreateCorridorAvoidingGoal(outer, target);
                return;
            }
        }

        CreateLCorridor(goalRoom.Center, target);
    }

    private bool TryCarveGoalDoor(bool horizontal, bool positive, out Vector2Int outer)
    {
        Vector2Int center = goalRoom.Center;
        int minOffset = -(corridorWidth / 2);
        int maxOffset = minOffset + corridorWidth - 1;

        int margin = GoalKeepOutMargin;

        if (horizontal)
        {
            int perimeterX = positive ? goalRoom.x + goalRoom.width : goalRoom.x - 1;
            int outerX = perimeterX + (positive ? margin : -margin);
            if (outerX < 1 || outerX > mapWidth - 2)
            {
                outer = center;
                return false;
            }

            outer = new Vector2Int(outerX, center.y);
            int start = Mathf.Min(center.x, outerX);
            int end = Mathf.Max(center.x, outerX);
            for (int x = start; x <= end; x++)
            {
                for (int offset = minOffset; offset <= maxOffset; offset++)
                {
                    int y = center.y + offset;
                    if (IsInsideGrid(x, y))
                    {
                        grid[x, y] = TileType.Floor;
                    }
                }
            }
        }
        else
        {
            int perimeterY = positive ? goalRoom.y + goalRoom.height : goalRoom.y - 1;
            int outerY = perimeterY + (positive ? margin : -margin);
            if (outerY < 1 || outerY > mapHeight - 2)
            {
                outer = center;
                return false;
            }

            outer = new Vector2Int(center.x, outerY);
            int start = Mathf.Min(center.y, outerY);
            int end = Mathf.Max(center.y, outerY);
            for (int y = start; y <= end; y++)
            {
                for (int offset = minOffset; offset <= maxOffset; offset++)
                {
                    int x = center.x + offset;
                    if (IsInsideGrid(x, y))
                    {
                        grid[x, y] = TileType.Floor;
                    }
                }
            }
        }

        return true;
    }

    private void CreateCorridorAvoidingGoal(Vector2Int from, Vector2Int to)
    {
        bool[,] visited = new bool[mapWidth, mapHeight];
        Vector2Int[,] previous = new Vector2Int[mapWidth, mapHeight];
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        queue.Enqueue(from);
        visited[from.x, from.y] = true;
        bool found = from == to;

        Vector2Int[] directions =
        {
            Vector2Int.up,
            Vector2Int.down,
            Vector2Int.left,
            Vector2Int.right
        };

        while (!found && queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            foreach (Vector2Int direction in directions)
            {
                Vector2Int next = current + direction;
                if (!IsInsideGrid(next.x, next.y) || visited[next.x, next.y])
                {
                    continue;
                }

                if (next.x < 1 || next.x > mapWidth - 2 || next.y < 1 || next.y > mapHeight - 2)
                {
                    continue;
                }

                if (next != to && IsInGoalKeepOut(next.x, next.y))
                {
                    continue;
                }

                visited[next.x, next.y] = true;
                previous[next.x, next.y] = current;
                if (next == to)
                {
                    found = true;
                    break;
                }

                queue.Enqueue(next);
            }
        }

        if (!found)
        {
            CreateLCorridor(from, to);
            return;
        }

        Vector2Int step = to;
        while (true)
        {
            CarveCorridorBlock(step);
            if (step == from)
            {
                break;
            }

            step = previous[step.x, step.y];
        }
    }

    private void CarveCorridorBlock(Vector2Int position)
    {
        int minOffset = -(corridorWidth / 2);
        int maxOffset = minOffset + corridorWidth - 1;

        for (int x = position.x + minOffset; x <= position.x + maxOffset; x++)
        {
            for (int y = position.y + minOffset; y <= position.y + maxOffset; y++)
            {
                if (x >= 1 && x <= mapWidth - 2 && y >= 1 && y <= mapHeight - 2)
                {
                    grid[x, y] = TileType.Floor;
                }
            }
        }
    }

    private int GoalKeepOutMargin
    {
        get { return corridorWidth / 2 + 1; }
    }

    private bool IsInGoalKeepOut(int x, int y)
    {
        if (goalRoom == null)
        {
            return false;
        }

        int margin = GoalKeepOutMargin;
        return x >= goalRoom.x - margin &&
               x <= goalRoom.x + goalRoom.width - 1 + margin &&
               y >= goalRoom.y - margin &&
               y <= goalRoom.y + goalRoom.height - 1 + margin;
    }

    private DungeonRoom FindNearestRoom(DungeonRoom from, List<DungeonRoom> candidates)
    {
        DungeonRoom nearest = null;
        float nearestDistance = float.MaxValue;

        foreach (DungeonRoom room in candidates)
        {
            float distance = Vector2Int.Distance(from.Center, room.Center);
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = room;
            }
        }

        return nearest;
    }

    private void SealGoalRoomOpenings(Vector2Int connectorCenter)
    {
        List<Vector2Int> openings = GetCorridorOpenings(goalRoom);
        if (openings.Count <= 1)
        {
            return;
        }

        Vector2Int nearestOpening = openings[0];
        float keepDistance = float.MaxValue;
        foreach (Vector2Int opening in openings)
        {
            float distance = Vector2Int.Distance(opening, connectorCenter);
            if (distance < keepDistance)
            {
                keepDistance = distance;
                nearestOpening = opening;
            }
        }

        // Keep the whole contiguous opening (one corridor may be several tiles wide).
        HashSet<Vector2Int> keep = new HashSet<Vector2Int> { nearestOpening };
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        queue.Enqueue(nearestOpening);
        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            foreach (Vector2Int opening in openings)
            {
                if (keep.Contains(opening))
                {
                    continue;
                }

                if (Mathf.Abs(current.x - opening.x) + Mathf.Abs(current.y - opening.y) == 1)
                {
                    keep.Add(opening);
                    queue.Enqueue(opening);
                }
            }
        }

        foreach (Vector2Int opening in openings)
        {
            if (keep.Contains(opening))
            {
                continue;
            }

            grid[opening.x, opening.y] = TileType.Wall;
            if (!AllRoomsReachable())
            {
                grid[opening.x, opening.y] = TileType.Floor;
            }
        }
    }

    private bool AllRoomsReachable()
    {
        if (!IsInsideGrid(startPosition.x, startPosition.y) ||
            grid[startPosition.x, startPosition.y] == TileType.Wall)
        {
            return false;
        }

        bool[,] visited = new bool[mapWidth, mapHeight];
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        queue.Enqueue(startPosition);
        visited[startPosition.x, startPosition.y] = true;

        Vector2Int[] directions =
        {
            Vector2Int.up,
            Vector2Int.down,
            Vector2Int.left,
            Vector2Int.right
        };

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            foreach (Vector2Int direction in directions)
            {
                Vector2Int next = current + direction;
                if (!IsInsideGrid(next.x, next.y) || visited[next.x, next.y] ||
                    grid[next.x, next.y] == TileType.Wall)
                {
                    continue;
                }

                visited[next.x, next.y] = true;
                queue.Enqueue(next);
            }
        }

        foreach (DungeonRoom room in rooms)
        {
            Vector2Int center = room.Center;
            if (!IsInsideGrid(center.x, center.y) || !visited[center.x, center.y])
            {
                return false;
            }
        }

        return true;
    }

    private void CreateLCorridor(Vector2Int from, Vector2Int to)
    {
        bool horizontalFirst = Random.value > 0.5f;
        if (horizontalFirst)
        {
            CarveHorizontal(from.x, to.x, from.y);
            CarveVertical(from.y, to.y, to.x);
        }
        else
        {
            CarveVertical(from.y, to.y, from.x);
            CarveHorizontal(from.x, to.x, to.y);
        }
    }

    private void CarveHorizontal(int x1, int x2, int y)
    {
        int start = Mathf.Min(x1, x2);
        int end = Mathf.Max(x1, x2);
        int minOffset = -(corridorWidth / 2);
        int maxOffset = minOffset + corridorWidth - 1;
        for (int x = start; x <= end; x++)
        {
            for (int offset = minOffset; offset <= maxOffset; offset++)
            {
                int corridorY = y + offset;
                if (IsInsideGrid(x, corridorY))
                {
                    grid[x, corridorY] = TileType.Floor;
                }
            }
        }
    }

    private void CarveVertical(int y1, int y2, int x)
    {
        int start = Mathf.Min(y1, y2);
        int end = Mathf.Max(y1, y2);
        int minOffset = -(corridorWidth / 2);
        int maxOffset = minOffset + corridorWidth - 1;
        for (int y = start; y <= end; y++)
        {
            for (int offset = minOffset; offset <= maxOffset; offset++)
            {
                int corridorX = x + offset;
                if (IsInsideGrid(corridorX, y))
                {
                    grid[corridorX, y] = TileType.Floor;
                }
            }
        }
    }

    private void PlaceStartAndGoal()
    {
        startPosition = rooms[0].Center;
        goalRoom = FindFarthestRoomByPath(startPosition);
        goalPosition = goalRoom.Center;
        treasureRoom = FindTreasureRoom();
    }

    private bool PlaceGoalBehindBoss()
    {
        return TryFindBossSpawnPosition(
            goalRoom,
            out bossSpawnPosition,
            out goalPosition,
            out bossFacingDirection
        );
    }

    private bool TryFindBossSpawnPosition(
        DungeonRoom room,
        out Vector2Int bossPosition,
        out Vector2Int position,
        out Vector3 facingDirection)
    {
        List<Vector2Int> openings = GetCorridorOpenings(room);
        Vector2Int bestBossPosition = room.Center;
        Vector2Int bestGoalPosition = room.Center;
        Vector3 bestFacingDirection = Vector3.zero;
        float bestOpeningDistance = float.NegativeInfinity;
        float bestCenterDistance = float.MaxValue;
        bool found = false;

        for (int x = room.x + 1; x < room.x + room.width - 1; x++)
        {
            for (int y = room.y + 1; y < room.y + room.height - 1; y++)
            {
                Vector2Int candidate = new Vector2Int(x, y);
                float centerDistance = Vector2Int.Distance(candidate, room.Center);
                if (grid[x, y] == TileType.Wall || !HasFloorClearance(candidate) || centerDistance > 1.5f)
                {
                    continue;
                }

                Vector3 candidateFacing = GetCorridorFacingDirection(room, candidate);
                if (!TryGetGoalBehindBoss(room, candidate, candidateFacing, out Vector2Int candidateGoal))
                {
                    continue;
                }

                float openingDistance = GetNearestOpeningDistance(candidate, openings);
                bool better = !found ||
                              openingDistance > bestOpeningDistance + 0.001f ||
                              (Mathf.Abs(openingDistance - bestOpeningDistance) <= 0.001f &&
                               centerDistance < bestCenterDistance);

                if (better)
                {
                    found = true;
                    bestBossPosition = candidate;
                    bestGoalPosition = candidateGoal;
                    bestFacingDirection = candidateFacing;
                    bestOpeningDistance = openingDistance;
                    bestCenterDistance = centerDistance;
                }
            }
        }

        bossPosition = bestBossPosition;
        position = bestGoalPosition;
        facingDirection = bestFacingDirection;
        return found;
    }

    private bool TryGetGoalBehindBoss(
        DungeonRoom room,
        Vector2Int bossPosition,
        Vector3 facingDirection,
        out Vector2Int position)
    {
        Vector2Int facing;
        if (Mathf.Abs(facingDirection.x) >= Mathf.Abs(facingDirection.z))
        {
            facing = new Vector2Int(facingDirection.x >= 0f ? 1 : -1, 0);
        }
        else
        {
            facing = new Vector2Int(0, facingDirection.z >= 0f ? 1 : -1);
        }

        Vector2Int candidate = bossPosition - facing;
        Vector2Int lastFloor = bossPosition;
        int separation = 0;

        while (IsInsideRoom(room, candidate) && grid[candidate.x, candidate.y] != TileType.Wall)
        {
            lastFloor = candidate;
            separation++;
            candidate -= facing;
        }

        if (lastFloor == bossPosition || separation < 2)
        {
            position = bossPosition;
            return false;
        }

        Vector2Int behind = lastFloor - facing;
        bool wallBehind = !IsInsideRoom(room, behind) || grid[behind.x, behind.y] == TileType.Wall;
        if (!wallBehind || !IsValidGoalPosition(room, bossPosition, lastFloor, facingDirection))
        {
            position = bossPosition;
            return false;
        }

        position = lastFloor;
        return true;
    }

    private bool IsValidGoalPosition(
        DungeonRoom room,
        Vector2Int bossPosition,
        Vector2Int position,
        Vector3 facingDirection)
    {
        Vector2 toGoal = new Vector2(
            position.x - bossPosition.x,
            position.y - bossPosition.y
        );
        Vector2 facing = new Vector2(facingDirection.x, facingDirection.z);

        return IsInsideGrid(position.x, position.y) &&
               grid[position.x, position.y] != TileType.Wall &&
               position != bossPosition &&
               IsInsideRoom(room, position) &&
               Vector2.Dot(toGoal, facing) < 0f;
    }

    private static bool IsInsideRoom(DungeonRoom room, Vector2Int position)
    {
        return position.x >= room.x && position.x < room.x + room.width &&
               position.y >= room.y && position.y < room.y + room.height;
    }

    private void MarkStartAndGoalTiles()
    {
        grid[startPosition.x, startPosition.y] = TileType.Start;
        grid[goalPosition.x, goalPosition.y] = TileType.Goal;
    }

    private DungeonRoom FindTreasureRoom()
    {
        List<DungeonRoom> candidates = new List<DungeonRoom>();
        foreach (DungeonRoom room in rooms)
        {
            if (room != rooms[0] && room != goalRoom)
            {
                candidates.Add(room);
            }
        }

        if (candidates.Count == 0)
        {
            Debug.LogWarning("Tidak ada room tambahan untuk Treasure Room; dungeon membutuhkan minimal tiga room.", this);
            return null;
        }

        return candidates[Random.Range(0, candidates.Count)];
    }

    private DungeonRoom FindFarthestRoom(Vector2Int position)
    {
        DungeonRoom farthest = rooms[0];
        float farthestDistance = 0f;

        foreach (DungeonRoom room in rooms)
        {
            float distance = Vector2Int.Distance(position, room.Center);
            if (distance > farthestDistance)
            {
                farthestDistance = distance;
                farthest = room;
            }
        }

        return farthest;
    }

    private DungeonRoom FindFarthestRoomByPath(Vector2Int start)
    {
        if (rooms.Count < 2)
        {
            return rooms[0];
        }

        TileType[,] roomOnlyGrid = BuildRoomOnlyGrid();
        TileType[,] originalGrid = grid;
        DungeonRoom originalGoal = goalRoom;
        Random.State originalRandomState = Random.state;

        DungeonRoom bestSelfConsistentRoom = null;
        int bestSelfConsistentDistance = -1;

        DungeonRoom bestFallbackRoom = null;
        int bestFallbackDistance = -1;
        int bestFallbackGap = int.MaxValue;

        foreach (DungeonRoom candidate in rooms)
        {
            if (candidate == rooms[0])
            {
                continue;
            }

            goalRoom = candidate;
            grid = (TileType[,])roomOnlyGrid.Clone();
            CreateCorridors();

            int[,] distances = CalculatePathDistances(start);
            int candidateDistance = distances[candidate.Center.x, candidate.Center.y];
            if (candidateDistance < 0)
            {
                continue;
            }

            int farthestDistance = candidateDistance;
            foreach (DungeonRoom room in rooms)
            {
                int distance = distances[room.Center.x, room.Center.y];
                if (distance > farthestDistance)
                {
                    farthestDistance = distance;
                }
            }

            // Prefer a goal that is itself the farthest room in the layout it produces.
            if (candidateDistance == farthestDistance &&
                candidateDistance > bestSelfConsistentDistance)
            {
                bestSelfConsistentDistance = candidateDistance;
                bestSelfConsistentRoom = candidate;
            }

            int gap = farthestDistance - candidateDistance;
            if (gap < bestFallbackGap ||
                (gap == bestFallbackGap && candidateDistance > bestFallbackDistance))
            {
                bestFallbackGap = gap;
                bestFallbackDistance = candidateDistance;
                bestFallbackRoom = candidate;
            }
        }

        grid = originalGrid;
        goalRoom = originalGoal;
        Random.state = originalRandomState;

        if (bestSelfConsistentRoom != null)
        {
            return bestSelfConsistentRoom;
        }

        if (bestFallbackRoom != null)
        {
            return bestFallbackRoom;
        }

        return FindFarthestRoom(start);
    }

    private TileType[,] BuildRoomOnlyGrid()
    {
        TileType[,] roomOnly = new TileType[mapWidth, mapHeight];

        for (int x = 0; x < mapWidth; x++)
        {
            for (int y = 0; y < mapHeight; y++)
            {
                roomOnly[x, y] = TileType.Wall;
            }
        }

        foreach (DungeonRoom room in rooms)
        {
            for (int x = room.x; x < room.x + room.width; x++)
            {
                for (int y = room.y; y < room.y + room.height; y++)
                {
                    if (IsInsideGrid(x, y))
                    {
                        roomOnly[x, y] = TileType.Floor;
                    }
                }
            }
        }

        return roomOnly;
    }

    private int[,] CalculatePathDistances(Vector2Int start)
    {
        int[,] distances = new int[mapWidth, mapHeight];

        for (int x = 0; x < mapWidth; x++)
        {
            for (int y = 0; y < mapHeight; y++)
            {
                distances[x, y] = -1;
            }
        }

        if (!IsInsideGrid(start.x, start.y) || grid[start.x, start.y] == TileType.Wall)
        {
            return distances;
        }

        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        queue.Enqueue(start);
        distances[start.x, start.y] = 0;

        Vector2Int[] directions =
        {
            Vector2Int.up,
            Vector2Int.down,
            Vector2Int.left,
            Vector2Int.right
        };

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            foreach (Vector2Int direction in directions)
            {
                Vector2Int next = current + direction;
                if (!IsInsideGrid(next.x, next.y) ||
                    distances[next.x, next.y] != -1 ||
                    grid[next.x, next.y] == TileType.Wall)
                {
                    continue;
                }

                distances[next.x, next.y] = distances[current.x, current.y] + 1;
                queue.Enqueue(next);
            }
        }

        return distances;
    }

    private void CreateLevelRoot()
    {
        GameObject root = new GameObject("GeneratedLevel");
        levelRoot = root.transform;
    }

    private void BuildDungeon()
    {
        CreateLevelRoot();

        for (int x = 0; x < mapWidth; x++)
        {
            for (int y = 0; y < mapHeight; y++)
            {
                Vector3 worldPosition = GridToWorld(x, y);

                if (grid[x, y] == TileType.Floor ||
                    grid[x, y] == TileType.Start ||
                    grid[x, y] == TileType.Goal)
                {
                    Instantiate(floorPrefab, worldPosition, Quaternion.identity, levelRoot);
                }

                if (grid[x, y] == TileType.Wall && IsWallVisible(x, y))
                {
                    Instantiate(
                        wallPrefab,
                        worldPosition + Vector3.up * 0.5f,
                        Quaternion.identity,
                        levelRoot
                    );
                }

                if (grid[x, y] == TileType.Goal)
                {
                    SpawnGoal(worldPosition);
                }
            }
        }
    }

    private void SpawnGoal(Vector3 tileCenter)
    {
        Quaternion rotation = bossFacingDirection.sqrMagnitude > 0.0001f
            ? Quaternion.LookRotation(bossFacingDirection.normalized, Vector3.up)
            : Quaternion.identity;

        GameObject goal = Instantiate(goalPrefab, tileCenter + Vector3.up * 0.15f, rotation, levelRoot);
        goal.name = "Goal";
        Collider goalCollider = goal.GetComponent<Collider>();
        if (goalCollider != null)
        {
            goalCollider.isTrigger = true;
        }

        Rigidbody goalBody = goal.AddComponent<Rigidbody>();
        goalBody.isKinematic = true;
        goalBody.useGravity = false;
        goal.AddComponent<GoalTrigger>();
        SnapGoalToWall(goal, tileCenter);
    }

    private void SnapGoalToWall(GameObject goal, Vector3 tileCenter)
    {
        Vector3 facing = new Vector3(bossFacingDirection.x, 0f, bossFacingDirection.z);
        if (facing.sqrMagnitude < 0.0001f || !TryGetVisualBounds(goal, out Bounds bounds))
        {
            return;
        }

        facing.Normalize();
        float halfExtent = Mathf.Abs(facing.x) * bounds.extents.x +
                           Mathf.Abs(facing.z) * bounds.extents.z;
        float rearEdge = Vector3.Dot(bounds.center, facing) - halfExtent;
        float wallFace = Vector3.Dot(tileCenter, facing) - 0.5f * tileSize;
        const float gap = 0.01f;
        goal.transform.position += facing * (wallFace + gap - rearEdge);
    }

    private Vector3 GridToWorld(int x, int y)
    {
        return new Vector3(x * tileSize, 0f, y * tileSize);
    }

    private bool IsWallVisible(int x, int y)
    {
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                int nx = x + dx;
                int ny = y + dy;
                if (!IsInsideGrid(nx, ny))
                {
                    continue;
                }

                if (grid[nx, ny] != TileType.Wall)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void SpawnGameplayObjects()
    {
        SpawnPlayer();
        SpawnEnemies();
        SpawnBoss();
        SpawnTreasure();
        SpawnItems();
    }

    private void SpawnPlayer()
    {
        if (playerPrefab == null)
        {
            return;
        }

        Vector3 position = GridToWorld(startPosition.x, startPosition.y);
        Instantiate(playerPrefab, position + Vector3.up, Quaternion.identity);
    }

    private void SpawnEnemies()
    {
        if (enemyPrefab == null || enemyCount <= 0)
        {
            return;
        }

        List<Vector2Int> candidates = GetSpawnCandidates(true);
        Vector3[] roamingPoints = GetRoamingPoints();
        int spawnCount = 0;
        while (spawnCount < enemyCount && candidates.Count > 0)
        {
            int index = Random.Range(0, candidates.Count);
            Vector2Int gridPosition = candidates[index];
            candidates.RemoveAt(index);

            Vector3 worldPosition = GridToWorld(gridPosition.x, gridPosition.y);
            GameObject enemy = Instantiate(
                enemyPrefab,
                worldPosition + Vector3.up,
                Quaternion.identity,
                levelRoot
            );
            enemy.name = "Enemy_" + spawnCount;

            SimpleEnemy roamingEnemy = enemy.GetComponent<SimpleEnemy>();
            if (roamingEnemy != null)
            {
                roamingEnemy.InitializeRoaming(roamingPoints);
            }

            // Keep newly spawned agents far enough apart to avoid starting in mutual collision.
            float minSeparationSqr = enemySpawnSeparation * enemySpawnSeparation;
            for (int candidateIndex = candidates.Count - 1; candidateIndex >= 0; candidateIndex--)
            {
                if ((candidates[candidateIndex] - gridPosition).sqrMagnitude < minSeparationSqr)
                {
                    candidates.RemoveAt(candidateIndex);
                }
            }

            spawnCount++;
        }

        if (spawnCount < enemyCount)
        {
            Debug.LogWarning("Jumlah tile aman tidak cukup untuk menempatkan semua enemy.", this);
        }
    }

    private void SpawnBoss()
    {
        if (goalRoom == null)
        {
            return;
        }

        GameObject prefab = bossPrefab != null ? bossPrefab : enemyPrefab;
        if (prefab == null)
        {
            Debug.LogWarning("Boss tidak dibuat: isi Boss Prefab atau Enemy Prefab di Inspector.", this);
            return;
        }

        Vector2Int bossPosition = bossSpawnPosition;
        Vector3 groundPosition = GridToWorld(bossPosition.x, bossPosition.y);
        Vector3 facing = bossFacingDirection;
        Quaternion rotation = facing.sqrMagnitude > 0.0001f
            ? Quaternion.LookRotation(facing.normalized, Vector3.up)
            : Quaternion.identity;

        GameObject boss = Instantiate(prefab, groundPosition, rotation, levelRoot);
        boss.name = "Boss";
        boss.transform.localScale *= bossScale;
        DisableBossMovement(boss);
        SnapToFloor(boss, groundPosition.y);
    }

    private static float GetNearestOpeningDistance(Vector2Int position, List<Vector2Int> openings)
    {
        float nearest = float.MaxValue;
        foreach (Vector2Int opening in openings)
        {
            nearest = Mathf.Min(nearest, Vector2Int.Distance(position, opening));
        }

        return openings.Count > 0 ? nearest : 0f;
    }

    private Vector3 GetCorridorFacingDirection(DungeonRoom room, Vector2Int from)
    {
        Vector2Int entranceTarget = GetPreferredEntranceTarget(room);
        Vector2 preferred = new Vector2(entranceTarget.x - from.x, entranceTarget.y - from.y);
        if (preferred.sqrMagnitude < 0.0001f)
        {
            preferred = Vector2.down;
        }

        preferred.Normalize();

        List<Vector2Int> openings = GetCorridorOpenings(room);
        Vector2 bestDirection = preferred;
        float bestScore = float.NegativeInfinity;

        foreach (Vector2Int opening in openings)
        {
            Vector2 direction = new Vector2(opening.x - from.x, opening.y - from.y);
            if (direction.sqrMagnitude < 0.0001f)
            {
                continue;
            }

            direction.Normalize();
            float score = Vector2.Dot(direction, preferred);
            if (score > bestScore)
            {
                bestScore = score;
                bestDirection = direction;
            }
        }

        return new Vector3(bestDirection.x, 0f, bestDirection.y);
    }

    private Vector2Int GetPreferredEntranceTarget(DungeonRoom room)
    {
        int index = rooms.IndexOf(room);
        if (index > 0)
        {
            return rooms[index - 1].Center;
        }

        if (rooms.Count > 1)
        {
            return rooms[1].Center;
        }

        return room.Center;
    }

    private List<Vector2Int> GetCorridorOpenings(DungeonRoom room)
    {
        List<Vector2Int> openings = new List<Vector2Int>();

        for (int y = room.y; y < room.y + room.height; y++)
        {
            AddCorridorOpening(room.x - 1, y, openings);
            AddCorridorOpening(room.x + room.width, y, openings);
        }

        for (int x = room.x; x < room.x + room.width; x++)
        {
            AddCorridorOpening(x, room.y - 1, openings);
            AddCorridorOpening(x, room.y + room.height, openings);
        }

        return openings;
    }

    private void AddCorridorOpening(int x, int y, List<Vector2Int> openings)
    {
        if (IsInsideGrid(x, y) && grid[x, y] != TileType.Wall)
        {
            openings.Add(new Vector2Int(x, y));
        }
    }

    private static void DisableBossMovement(GameObject boss)
    {
        SimpleEnemy enemy = boss.GetComponent<SimpleEnemy>();
        if (enemy != null)
        {
            enemy.enabled = false;
        }

        NavMeshAgent agent = boss.GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            agent.enabled = false;
        }
    }

    private static void SnapToFloor(GameObject target, float floorY)
    {
        if (!TryGetVisualBounds(target, out Bounds bounds))
        {
            return;
        }

        target.transform.position += Vector3.up * (floorY - bounds.min.y);
    }

    private static bool TryGetVisualBounds(GameObject root, out Bounds bounds)
    {
        bounds = new Bounds(root.transform.position, Vector3.zero);
        bool hasBounds = false;

        foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.sharedMesh == null)
            {
                continue;
            }

            EncapsulateLocalBounds(filter.transform, filter.sharedMesh.bounds, ref bounds, ref hasBounds);
        }

        foreach (SkinnedMeshRenderer skinned in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            Bounds localBounds = skinned.sharedMesh != null ? skinned.sharedMesh.bounds : skinned.localBounds;
            EncapsulateLocalBounds(skinned.transform, localBounds, ref bounds, ref hasBounds);
        }

        return hasBounds;
    }

    private static void EncapsulateLocalBounds(Transform transform, Bounds localBounds, ref Bounds bounds, ref bool hasBounds)
    {
        Vector3 center = localBounds.center;
        Vector3 extents = localBounds.extents;

        for (int x = -1; x <= 1; x += 2)
        {
            for (int y = -1; y <= 1; y += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 corner = center + Vector3.Scale(extents, new Vector3(x, y, z));
                    Vector3 worldPoint = transform.TransformPoint(corner);

                    if (!hasBounds)
                    {
                        bounds = new Bounds(worldPoint, Vector3.zero);
                        hasBounds = true;
                    }
                    else
                    {
                        bounds.Encapsulate(worldPoint);
                    }
                }
            }
        }
    }

    private void SpawnTreasure()
    {
        if (treasureRoom == null)
        {
            return;
        }

        GameObject prefab = treasurePrefab != null ? treasurePrefab : itemPrefab;
        if (prefab == null)
        {
            Debug.LogWarning("Treasure tidak dibuat: isi Treasure Prefab atau Item Prefab di Inspector.", this);
            return;
        }

        Vector2Int position = treasureRoom.Center;
        GameObject treasure = Instantiate(
            prefab,
            GridToWorld(position.x, position.y) + Vector3.up * 0.5f,
            Quaternion.identity,
            levelRoot
        );
        treasure.name = "Treasure";
    }

    private Vector3[] GetRoamingPoints()
    {
        List<Vector3> points = new List<Vector3>();
        for (int x = 1; x < mapWidth - 1; x++)
        {
            for (int y = 1; y < mapHeight - 1; y++)
            {
                if (grid[x, y] != TileType.Wall)
                {
                    points.Add(GridToWorld(x, y));
                }
            }
        }

        return points.ToArray();
    }

    private Vector3[] GetRoamingPoints(DungeonRoom room)
    {
        List<Vector3> points = new List<Vector3>();
        if (room == null)
        {
            return points.ToArray();
        }

        for (int x = room.x; x < room.x + room.width; x++)
        {
            for (int y = room.y; y < room.y + room.height; y++)
            {
                if (IsInsideGrid(x, y) && grid[x, y] != TileType.Wall)
                {
                    points.Add(GridToWorld(x, y));
                }
            }
        }

        return points.ToArray();
    }

    private void SpawnItems()
    {
        if (itemPrefab == null || itemCount <= 0)
        {
            return;
        }

        List<Vector2Int> candidates = GetSpawnCandidates(false);
        int spawnCount = Mathf.Min(itemCount, candidates.Count);
        for (int i = 0; i < spawnCount; i++)
        {
            int index = Random.Range(0, candidates.Count);
            Vector2Int gridPosition = candidates[index];
            candidates.RemoveAt(index);

            Vector3 worldPosition = GridToWorld(gridPosition.x, gridPosition.y);
            GameObject item = Instantiate(
                itemPrefab,
                worldPosition + Vector3.up * 0.5f,
                Quaternion.identity,
                levelRoot
            );
            item.name = "Item_" + i;
        }

        if (spawnCount < itemCount)
        {
            Debug.LogWarning("Jumlah tile floor kosong tidak cukup untuk menempatkan semua item.", this);
        }
    }

    private List<Vector2Int> GetSpawnCandidates(bool enforceEnemyConstraints)
    {
        List<Vector2Int> candidates = new List<Vector2Int>();

        for (int x = 1; x < mapWidth - 1; x++)
        {
            for (int y = 1; y < mapHeight - 1; y++)
            {
                if (grid[x, y] != TileType.Floor)
                {
                    continue;
                }

                Vector2Int position = new Vector2Int(x, y);
                if (IsInRoom(position, treasureRoom))
                {
                    continue;
                }

                if (enforceEnemyConstraints && !HasFloorClearance(position))
                {
                    continue;
                }

                if (enforceEnemyConstraints &&
                    (Vector2Int.Distance(position, startPosition) < 8f || IsInSafeRoom(position) ||
                     IsInRoom(position, goalRoom)))
                {
                    continue;
                }

                candidates.Add(position);
            }
        }

        return candidates;
    }

    private bool IsInRoom(Vector2Int position, DungeonRoom room)
    {
        return room != null &&
               position.x >= room.x && position.x < room.x + room.width &&
               position.y >= room.y && position.y < room.y + room.height;
    }

    private bool HasFloorClearance(Vector2Int position)
    {
        // Require a 3x3 floor neighborhood so a full-size character does not spawn against a wall.
        for (int x = position.x - 1; x <= position.x + 1; x++)
        {
            for (int y = position.y - 1; y <= position.y + 1; y++)
            {
                if (!IsInsideGrid(x, y) || grid[x, y] == TileType.Wall)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private bool IsInSafeRoom(Vector2Int position)
    {
        int protectedRoomCount = Mathf.Clamp(safeRoomCount, 0, rooms.Count);
        for (int i = 0; i < protectedRoomCount; i++)
        {
            DungeonRoom room = rooms[i];
            if (position.x >= room.x && position.x < room.x + room.width &&
                position.y >= room.y && position.y < room.y + room.height)
            {
                return true;
            }
        }

        return false;
    }

    private void ClearDungeon()
    {
        if (navMeshSurface != null)
        {
            navMeshSurface.RemoveData();
        }

        GameObject existing = GameObject.Find("GeneratedLevel");
        if (existing != null)
        {
            Destroy(existing);
        }

        GameObject oldPlayer = GameObject.FindWithTag("Player");
        if (oldPlayer != null)
        {
            Destroy(oldPlayer);
        }

        levelRoot = null;
    }

    private bool ValidateDungeon()
    {
        if (rooms == null || rooms.Count < 2)
        {
            Debug.LogWarning("Dungeon invalid: jumlah room terlalu sedikit.", this);
            return false;
        }

        if (!IsInsideGrid(startPosition.x, startPosition.y) ||
            !IsInsideGrid(goalPosition.x, goalPosition.y))
        {
            return false;
        }

        if (!HasPathToGoal())
        {
            Debug.LogWarning("Dungeon invalid: Goal tidak dapat dicapai dari Start.", this);
            return false;
        }

        return true;
    }

    private bool HasPathToGoal()
    {
        bool[,] visited = new bool[mapWidth, mapHeight];
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        queue.Enqueue(startPosition);
        visited[startPosition.x, startPosition.y] = true;

        Vector2Int[] directions =
        {
            Vector2Int.up,
            Vector2Int.down,
            Vector2Int.left,
            Vector2Int.right
        };

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            if (current == goalPosition)
            {
                return true;
            }

            foreach (Vector2Int direction in directions)
            {
                Vector2Int next = current + direction;
                if (!IsInsideGrid(next.x, next.y) || visited[next.x, next.y] ||
                    grid[next.x, next.y] == TileType.Wall)
                {
                    continue;
                }

                visited[next.x, next.y] = true;
                queue.Enqueue(next);
            }
        }

        return false;
    }

    private void OnDrawGizmos()
    {
        if (rooms == null)
        {
            return;
        }

        foreach (DungeonRoom room in rooms)
        {
            Gizmos.color = room == goalRoom ? Color.red :
                room == treasureRoom ? new Color(1f, 0.65f, 0f) : Color.yellow;
            Vector3 center = new Vector3(
                (room.x + room.width / 2f) * tileSize,
                0.2f,
                (room.y + room.height / 2f) * tileSize
            );
            Vector3 size = new Vector3(room.width * tileSize, 0.2f, room.height * tileSize);
            Gizmos.DrawWireCube(center, size);
        }
    }
}
