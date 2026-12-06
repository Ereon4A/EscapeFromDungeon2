using EscapeFromDungeon.Run;
using UnityEngine;
using System.Collections.Generic;
using Unity.AI.Navigation;
using VContainer;
using VContainer.Unity;

public class CaveGenerator : MonoBehaviour
{
    public int width = 50;
    public int height = 50;
    public int wallHeight = 4; // Wall height
    public GameObject floorPrefab; // Floor prefab (can be the same Cube)
    public GameObject wallPrefab; // Drag the wall prefab here in the Inspector
    public GameObject roofPrefab; // Ceiling prefab
    public GameObject player;
    public GameObject exitPrefab;
    public GameObject chestPrefab; // Chest prefab
    public int numberOfChests = 4;

    [Range(0, 100)]
    public int randomFillPercent = 45; // Initial wall fill percentage

    [Header("Decorations")]
    public GameObject[] decorPrefabs; // Different decor prefabs (barrels, rocks, etc.)
    [Range(0, 100)]
    public int decorChance = 5; // Chance of decor on a free tile (5% is usually enough)


    private int[,] map;
    private NavMeshSurface navMeshSurface;
    private List<Vector2Int> occupiedPoints = new List<Vector2Int>();

    private RunState _runState;
    private IObjectResolver _resolver; // Spawns prefabs that need injection (exit, chests)
    private System.Random _random; // Seeded per floor; never use UnityEngine.Random in generation

    [Inject]
    public void Construct(RunState runState, IObjectResolver resolver)
    {
        _runState = runState;
        _resolver = resolver;
    }

    void Start()
    {
        Debug.Log("Welcome to floor " + _runState.CurrentFloor + "!");
        navMeshSurface = GetComponent<NavMeshSurface>();
        GenerateMap();
    }

    void GenerateMap()
    {
        // Same floor seed -> same cave, so Continue (and later every client) rebuilds the same level
        _random = new System.Random(_runState.FloorSeed);
        map = new int[width, height];
        RandomFillMap();

        // Run several smoothing iterations to form caves
        for (int i = 0; i < 5; i++)
        {
            SmoothMap();
        }

        ProcessRooms();
        DrawMap();
        if (navMeshSurface != null)
            navMeshSurface.BuildNavMesh();
        PlaceExitAndPlayer();
        PlaceChests();
        PlaceDecor();
    }

    void RandomFillMap()
    {
        // Uses pseudo-random numbers.
        // A seed is usually used here for reproducible results
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                // Map borders are always walls so the player cannot fall out
                if (x == 0 || x == width - 1 || y == 0 || y == height - 1)
                {
                    map[x, y] = 1;
                }
                else
                {
                    map[x, y] = (_random.Next(0, 100) < randomFillPercent) ? 1 : 0;
                }
            }
        }
    }

    int GetSurroundingWallCount(int gridX, int gridY)
    {
        int wallCount = 0;
        for (int neighbourX = gridX - 1; neighbourX <= gridX + 1; neighbourX++)
        {
            for (int neighbourY = gridY - 1; neighbourY <= gridY + 1; neighbourY++)
            {
                // Stay inside the array bounds
                if (neighbourX >= 0 && neighbourX < width && neighbourY >= 0 && neighbourY < height)
                {
                    if (neighbourX != gridX || neighbourY != gridY) // Skip the tile itself
                    {
                        wallCount += map[neighbourX, neighbourY];
                    }
                }
                else
                {
                    wallCount++; // Outside the map counts as solid wall
                }
            }
        }
        return wallCount;
    }

    void SmoothMap()
    {
        // Temporary array for this iteration's result
        int[,] newMap = new int[width, height];

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                int neighbourWallTiles = GetSurroundingWallCount(x, y);

                // Cellular automaton rules
                if (neighbourWallTiles > 4)
                    newMap[x, y] = 1; // Many walls around - become a wall
                else if (neighbourWallTiles < 4)
                    newMap[x, y] = 0; // Open space around - become empty
                else
                    newMap[x, y] = map[x, y]; // Stay unchanged
            }
        }
        map = newMap; // Replace the main array
    }

    void ProcessRooms()
    {
        List<List<Vector2Int>> roomRegions = GetRegions(0); // Find all empty regions (0)

        int survivingRoomSizeThreshold = 0;
        List<Vector2Int> largestRoom = new List<Vector2Int>();

        // 1. Find the largest room
        foreach (List<Vector2Int> roomRegion in roomRegions)
        {
            if (roomRegion.Count > survivingRoomSizeThreshold)
            {
                survivingRoomSizeThreshold = roomRegion.Count;
                largestRoom = roomRegion;
            }
        }

        // 2. Turn all other (smaller) rooms into walls
        foreach (List<Vector2Int> roomRegion in roomRegions)
        {
            if (roomRegion != largestRoom)
            {
                foreach (Vector2Int tile in roomRegion)
                {
                    map[tile.x, tile.y] = 1;
                }
            }
        }
    }

    // Finds all separate regions
    List<List<Vector2Int>> GetRegions(int tileType)
    {
        List<List<Vector2Int>> regions = new List<List<Vector2Int>>();
        int[,] mapFlags = new int[width, height];

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (mapFlags[x, y] == 0 && map[x, y] == tileType)
                {
                    List<Vector2Int> newRegion = GetRegionTiles(x, y);
                    regions.Add(newRegion);

                    foreach (Vector2Int tile in newRegion)
                    {
                        mapFlags[tile.x, tile.y] = 1; // Mark as visited
                    }
                }
            }
        }
        return regions;
    }

    // Flood fill for a single region
    List<Vector2Int> GetRegionTiles(int startX, int startY)
    {
        List<Vector2Int> tiles = new List<Vector2Int>();
        int[,] mapFlags = new int[width, height];
        int tileType = map[startX, startY];

        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        queue.Enqueue(new Vector2Int(startX, startY));
        mapFlags[startX, startY] = 1;

        while (queue.Count > 0)
        {
            Vector2Int tile = queue.Dequeue();
            tiles.Add(tile);

            for (int x = tile.x - 1; x <= tile.x + 1; x++)
            {
                for (int y = tile.y - 1; y <= tile.y + 1; y++)
                {
                    // Check only horizontal/vertical neighbours (no diagonal passages)
                    if (x >= 0 && x < width && y >= 0 && y < height && (y == tile.y || x == tile.x))
                    {
                        if (mapFlags[x, y] == 0 && map[x, y] == tileType)
                        {
                            mapFlags[x, y] = 1;
                            queue.Enqueue(new Vector2Int(x, y));
                        }
                    }
                }
            }
        }
        return tiles;
    }

    void DrawMap()
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                // Base position on X and Z
                Vector3 position = new Vector3(-width / 2 + x, 0, -height / 2 + y);

                if (map[x, y] == 1) // Wall
                {
                    // Raise the wall so its bottom is at 0
                    position.y = wallHeight / 2f;
                    GameObject wall = Instantiate(wallPrefab, position, Quaternion.identity, this.transform);
                    // Stretch the wall vertically (Y axis)
                    wall.transform.localScale = new Vector3(1, wallHeight, 1);
                }
                else // Empty (0) - place floor AND ceiling
                {
                    // 1. Place the floor
                    position.y = -0.5f; // Lower the floor slightly
                    Instantiate(floorPrefab, position, Quaternion.identity, this.transform);

                    // 2. Place the ceiling
                    if (roofPrefab != null)
                    {
                        position.y = wallHeight; // Raise to the top of the walls
                        // If the ceiling is too low or high, try: position.y = wallHeight - 0.5f;
                        Instantiate(roofPrefab, position, Quaternion.identity, this.transform);
                    }
                }
            }
        }
    }

    void PlaceExitAndPlayer()
    {
        if (player == null || exitPrefab == null) return;

        // 1. Collect all free tiles
        List<Vector2Int> floorTiles = new List<Vector2Int>();
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (map[x, y] == 0) floorTiles.Add(new Vector2Int(x, y));
            }
        }

        if (floorTiles.Count == 0) return;

        // 2. "Graph diameter" algorithm (double BFS)
        Vector2Int randomStart = floorTiles[_random.Next(0, floorTiles.Count)];

        // First wave: find one end of the maze (exit)
        Vector2Int exitTile = FindFurthestTile(randomStart);

        // Second wave from the exit: find the farthest opposite end (player)
        Vector2Int playerTile = FindFurthestTile(exitTile);

        // 3. Place the exit (Y = 0f so it does not fall through)
        Vector3 exitPos = new Vector3(-width / 2 + exitTile.x, 0f, -height / 2 + exitTile.y);
        _resolver.Instantiate(exitPrefab, exitPos, Quaternion.identity);

        // 4. Teleport the player
        Vector3 playerPos = new Vector3(-width / 2 + playerTile.x, 1f, -height / 2 + playerTile.y);

        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        player.transform.position = playerPos;

        if (cc != null) cc.enabled = true;

        occupiedPoints.Clear();
        occupiedPoints.Add(exitTile);
        occupiedPoints.Add(playerTile);
    }

    Vector2Int FindFurthestTile(Vector2Int startTile)
    {
        int[,] distances = new int[width, height];
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                distances[x, y] = -1; // -1 means unexplored

        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        queue.Enqueue(startTile);
        distances[startTile.x, startTile.y] = 0;

        Vector2Int furthest = startTile;
        int maxDist = 0;

        int[] dx = { -1, 1, 0, 0 };
        int[] dy = { 0, 0, -1, 1 };

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();

            for (int i = 0; i < 4; i++)
            {
                int nx = current.x + dx[i];
                int ny = current.y + dy[i];

                if (nx >= 0 && nx < width && ny >= 0 && ny < height && map[nx, ny] == 0 && distances[nx, ny] == -1)
                {
                    distances[nx, ny] = distances[current.x, current.y] + 1;
                    queue.Enqueue(new Vector2Int(nx, ny));

                    if (distances[nx, ny] > maxDist)
                    {
                        maxDist = distances[nx, ny];
                        furthest = new Vector2Int(nx, ny);
                    }
                }
            }
        }
        return furthest;
    }

    void PlaceChests()
    {
        if (chestPrefab == null || occupiedPoints.Count == 0) return;

        int[] dx = { -1, 1, 0, 0 };
        int[] dy = { 0, 0, -1, 1 };

        for (int i = 0; i < numberOfChests; i++)
        {
            // Distance map
            int[,] distances = new int[width, height];
            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                    distances[x, y] = -1;

            Queue<Vector2Int> queue = new Queue<Vector2Int>();

            // Multi-source BFS: start from all occupied points (player, exit, chests placed so far)
            foreach (Vector2Int point in occupiedPoints)
            {
                queue.Enqueue(point);
                distances[point.x, point.y] = 0;
            }

            Vector2Int bestChestLocation = occupiedPoints[0];
            int maxDist = 0;

            // Expand waves from all points at once
            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();

                for (int d = 0; d < 4; d++)
                {
                    int nx = current.x + dx[d];
                    int ny = current.y + dy[d];

                    if (nx >= 0 && nx < width && ny >= 0 && ny < height && map[nx, ny] == 0 && distances[nx, ny] == -1)
                    {
                        distances[nx, ny] = distances[current.x, current.y] + 1;
                        queue.Enqueue(new Vector2Int(nx, ny));

                        if (distances[nx, ny] > maxDist)
                        {
                            maxDist = distances[nx, ny];
                            bestChestLocation = new Vector2Int(nx, ny);
                        }
                    }
                }
            }

            // World position (Y = 0.5f above the floor)
            Vector3 chestPos = new Vector3(-width / 2 + bestChestLocation.x, 0.5f, -height / 2 + bestChestLocation.y);

            int cx = bestChestLocation.x;
            int cy = bestChestLocation.y;

            // 1. Sum adjacent walls: the vector must point INTO the wall (corner)
            Vector3 cumulativeWallInfluence = Vector3.zero;
            int wallCount = 0;

            if (cy < height - 1 && map[cx, cy + 1] == 1) // Wall above (Z+)
            {
                cumulativeWallInfluence += Vector3.forward; // Towards the wall (Z+)
                wallCount++;
            }
            if (cy > 0 && map[cx, cy - 1] == 1) // Wall below (Z-)
            {
                cumulativeWallInfluence += Vector3.back; // Towards the wall (Z-)
                wallCount++;
            }
            if (cx > 0 && map[cx - 1, cy] == 1) // Wall on the left (X-)
            {
                cumulativeWallInfluence += Vector3.left; // Towards the wall (X-)
                wallCount++;
            }
            if (cx < width - 1 && map[cx + 1, cy] == 1) // Wall on the right (X+)
            {
                cumulativeWallInfluence += Vector3.right; // Towards the wall (X+)
                wallCount++;
            }

            // Face forward by default
            Quaternion chestRot = Quaternion.identity;

            if (wallCount > 0)
            {
                // Point the chest's forward (+Z) axis INTO the wall (corner).
                // The model is authored backwards, so its lock (on -Z) faces into the room.
                chestRot = Quaternion.LookRotation(cumulativeWallInfluence.normalized);
                chestPos = chestPos - (cumulativeWallInfluence.normalized * 0.4f);
            }

            // Spawn the chest with the computed rotation
            _resolver.Instantiate(chestPrefab, chestPos, chestRot);

            // Mark this chest as occupied so the next chests keep away from it
            occupiedPoints.Add(bestChestLocation);
        }
    }

    void PlaceDecor()
    {
        if (decorPrefabs == null || decorPrefabs.Length == 0) return;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Vector2Int currentTile = new Vector2Int(x, y);

                if (map[x, y] == 0 && !occupiedPoints.Contains(currentTile))
                {
                    if (_random.Next(0, 100) < decorChance)
                    {
                        GameObject randomDecor = decorPrefabs[_random.Next(0, decorPrefabs.Length)];

                        // Place directly on the floor (Y = 0f)
                        Vector3 spawnPos = new Vector3(-width / 2 + x, 0f, -height / 2 + y);

                        // Spawn with the prefab's original rotation so it stands upright
                        GameObject spawnedDecor = Instantiate(randomDecor, spawnPos, randomDecor.transform.rotation, this.transform);

                        // Random rotation around the world Y axis only
                        spawnedDecor.transform.Rotate(0, RandomRange(0f, 360f), 0, Space.World);

                        // Random size (30% to 60% of the original) for variety
                        float randomScale = RandomRange(0.3f, 0.6f);
                        spawnedDecor.transform.localScale = spawnedDecor.transform.localScale * randomScale;

                        occupiedPoints.Add(currentTile);
                    }
                }
            }
        }
    }

    // Float in [min, max) from the seeded generator
    float RandomRange(float min, float max)
    {
        return min + (float)_random.NextDouble() * (max - min);
    }
}
