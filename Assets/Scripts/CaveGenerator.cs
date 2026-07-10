using UnityEngine;
using System.Collections.Generic;
using Unity.AI.Navigation;

public class CaveGenerator : MonoBehaviour
{
    public static int currentFloor = 100;
    public int width = 50;
    public int height = 50;
    public int wallHeight = 4; // Висота стін
    public GameObject floorPrefab; // Префаб для підлоги (може бути такий самий Cube)
    public GameObject wallPrefab; // Сюди в Інспекторі перетягни префаб стіни
    public GameObject roofPrefab; // Префаб для стелі
    public GameObject player;
    public GameObject exitPrefab;
    public GameObject chestPrefab; // Сюди закинемо префаб скриньки
    public int numberOfChests = 4;

    [Range(0, 100)]
    public int randomFillPercent = 45; // Відсоток початкового заповнення стінами

    [Header("Декорації")]
    public GameObject[] decorPrefabs; // Масив для різних префабів (бочки, каміння тощо)
    [Range(0, 100)]
    public int decorChance = 5; // Шанс появи декору на одній вільній клітинці (5% зазвичай достатньо)


    private int[,] map;
    private NavMeshSurface navMeshSurface;
    private List<Vector2Int> occupiedPoints = new List<Vector2Int>();

    void Start()
    {
        Debug.Log("Ласкаво просимо на " + currentFloor + " поверх!");
        navMeshSurface = GetComponent<NavMeshSurface>();
        GenerateMap();
    }

    void GenerateMap()
    {
        map = new int[width, height];
        RandomFillMap();

        // Робимо кілька ітерацій згладжування для формування печер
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
        // Використовуємо псевдовипадкові числа. 
        // Для кращих результатів тут часто використовують Seed (зерно генерації)
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                // Завжди робимо краї карти стінами, щоб гравець не випав за межі
                if (x == 0 || x == width - 1 || y == 0 || y == height - 1)
                {
                    map[x, y] = 1;
                }
                else
                {
                    map[x, y] = (Random.Range(0, 100) < randomFillPercent) ? 1 : 0;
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
                // Перевірка, щоб не вийти за межі масиву
                if (neighbourX >= 0 && neighbourX < width && neighbourY >= 0 && neighbourY < height)
                {
                    if (neighbourX != gridX || neighbourY != gridY) // Не рахуємо саму себе
                    {
                        wallCount += map[neighbourX, neighbourY];
                    }
                }
                else
                {
                    wallCount++; // За межами карти вважаємо, що там суцільна стіна
                }
            }
        }
        return wallCount;
    }

    void SmoothMap()
    {
        // Створюємо тимчасовий масив для результатів цієї ітерації
        int[,] newMap = new int[width, height];

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                int neighbourWallTiles = GetSurroundingWallCount(x, y);

                // Правила клітинного автомата
                if (neighbourWallTiles > 4)
                    newMap[x, y] = 1; // Якщо навколо багато стін - стаємо стіною
                else if (neighbourWallTiles < 4)
                    newMap[x, y] = 0; // Якщо навколо просторо - стаємо порожнечею
                else
                    newMap[x, y] = map[x, y]; // Залишаємось без змін
            }
        }
        map = newMap; // Оновлюємо основний масив
    }

    void ProcessRooms()
    {
        List<List<Vector2Int>> roomRegions = GetRegions(0); // Шукаємо всі регіони порожнеч (0)

        int survivingRoomSizeThreshold = 0;
        List<Vector2Int> largestRoom = new List<Vector2Int>();

        // 1. Знаходимо найбільшу кімнату
        foreach (List<Vector2Int> roomRegion in roomRegions)
        {
            if (roomRegion.Count > survivingRoomSizeThreshold)
            {
                survivingRoomSizeThreshold = roomRegion.Count;
                largestRoom = roomRegion;
            }
        }

        // 2. Всі інші (менші) кімнати перетворюємо на стіни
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

    // Метод пошуку всіх відокремлених зон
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
                        mapFlags[tile.x, tile.y] = 1; // Відмічаємо, що ми тут вже були
                    }
                }
            }
        }
        return regions;
    }

    // Алгоритм заливки (Flood Fill) для однієї зони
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
                    // Перевіряємо сусідів тільки по горизонталі і вертикалі (щоб не було проходів по діагоналі)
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
                // Базова позиція по X та Z
                Vector3 position = new Vector3(-width / 2 + x, 0, -height / 2 + y);

                if (map[x, y] == 1) // Якщо це стіна
                {
                    // Піднімаємо стіну, щоб її низ був на рівні 0
                    position.y = wallHeight / 2f;
                    GameObject wall = Instantiate(wallPrefab, position, Quaternion.identity, this.transform);
                    // Розтягуємо стіну по висоті (вісь Y)
                    wall.transform.localScale = new Vector3(1, wallHeight, 1);
                }
                else // Якщо це порожнеча (0) - ставимо підлогу ТА стелю
                {
                    // 1. Ставимо підлогу
                    position.y = -0.5f; // Опускаємо підлогу трохи нижче
                    Instantiate(floorPrefab, position, Quaternion.identity, this.transform);

                    // 2. Ставимо стелю
                    if (roofPrefab != null)
                    {
                        position.y = wallHeight; // Піднімаємо на самий верх стін
                        // Якщо стеля буде занизькою або зависокою, спробуй: position.y = wallHeight - 0.5f;
                        Instantiate(roofPrefab, position, Quaternion.identity, this.transform);
                    }
                }
            }
        }
    }

    void PlaceExitAndPlayer()
    {
        if (player == null || exitPrefab == null) return;

        // 1. Збираємо всі вільні клітинки
        List<Vector2Int> floorTiles = new List<Vector2Int>();
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (map[x, y] == 0) floorTiles.Add(new Vector2Int(x, y));
            }
        }

        if (floorTiles.Count == 0) return;

        // 2. Алгоритм "Діаметр графа" (Подвійний BFS)
        Vector2Int randomStart = floorTiles[Random.Range(0, floorTiles.Count)];

        // Пускаємо першу хвилю: знаходимо перший край лабіринту (Вихід)
        Vector2Int exitTile = FindFurthestTile(randomStart);

        // Пускаємо другу хвилю від Виходу: знаходимо АБСОЛЮТНО протилежний край (Гравець)
        Vector2Int playerTile = FindFurthestTile(exitTile);

        // 3. Ставимо Вихід (Y = 0f, щоб не провалювався)
        Vector3 exitPos = new Vector3(-width / 2 + exitTile.x, 0f, -height / 2 + exitTile.y);
        Instantiate(exitPrefab, exitPos, Quaternion.identity);

        // 4. Телепортуємо Гравця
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
                distances[x, y] = -1; // -1 означає незвідану територію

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
            // Масив для збереження відстаней
            int[,] distances = new int[width, height];
            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                    distances[x, y] = -1;

            Queue<Vector2Int> queue = new Queue<Vector2Int>();

            // МУЛЬТИСТАРТ: Додаємо всі зайняті точки (Гравець, Вихід і вже створені скриньки)
            foreach (Vector2Int point in occupiedPoints)
            {
                queue.Enqueue(point);
                distances[point.x, point.y] = 0;
            }

            Vector2Int bestChestLocation = occupiedPoints[0];
            int maxDist = 0;

            // Запускаємо хвилі одночасно з усіх точок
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

            // Рахуємо реальні координати (Y = 0.5f для підлоги)
            Vector3 chestPos = new Vector3(-width / 2 + bestChestLocation.x, 0.5f, -height / 2 + bestChestLocation.y);

            int cx = bestChestLocation.x;
            int cy = bestChestLocation.y;

            // 1. Рахуємо вплив стін: ВЕКТОР МАЄ ВКАЗУВАТИ У СТІНУ (в кут)
            Vector3 cumulativeWallInfluence = Vector3.zero;
            int wallCount = 0;

            if (cy < height - 1 && map[cx, cy + 1] == 1) // Стіна ЗВЕРХУ (Z+)
            {
                cumulativeWallInfluence += Vector3.forward; // Напрямок У СТІНУ (Z+)
                wallCount++;
            }
            if (cy > 0 && map[cx, cy - 1] == 1) // Стіна ЗНИЗУ (Z-)
            {
                cumulativeWallInfluence += Vector3.back; // Напрямок У СТІНУ (Z-)
                wallCount++;
            }
            if (cx > 0 && map[cx - 1, cy] == 1) // Стіна ЗЛІВА (X-)
            {
                cumulativeWallInfluence += Vector3.left; // Напрямок У СТІНУ (X-)
                wallCount++;
            }
            if (cx < width - 1 && map[cx + 1, cy] == 1) // Стіна СПРАВА (X+)
            {
                cumulativeWallInfluence += Vector3.right; // Напрямок У СТІНУ (X+)
                wallCount++;
            }

            // За замовчуванням дивимося вперед
            Quaternion chestRot = Quaternion.identity;

            if (wallCount > 0)
            {
                // Ми змусимо вісь Forward (+Z) скриньки дивитися В СТІНУ (в кут).
                // Оскільки модель "задом наперед", її замок (на -Z осі) дивитиметься в кімнату, до тебе.
                chestRot = Quaternion.LookRotation(cumulativeWallInfluence.normalized);
                chestPos = chestPos - (cumulativeWallInfluence.normalized * 0.4f);
            }

            // Ставимо скриньку з правильним поворотом
            Instantiate(chestPrefab, chestPos, chestRot);

            // Додаємо цю скриньку до списку зайнятих точок, щоб наступні скриньки її оминали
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
                    if (Random.Range(0, 100) < decorChance)
                    {
                        GameObject randomDecor = decorPrefabs[Random.Range(0, decorPrefabs.Length)];

                        // Ставимо рівно на підлогу (Y = 0f)
                        Vector3 spawnPos = new Vector3(-width / 2 + x, 0f, -height / 2 + y);

                        // Спавнимо з ОРИГІНАЛЬНИМ поворотом префабу, щоб вони стояли рівно
                        GameObject spawnedDecor = Instantiate(randomDecor, spawnPos, randomDecor.transform.rotation, this.transform);

                        // Додаємо випадковий поворот ТІЛЬКИ по вертикальній осі (Y), відносно світу
                        spawnedDecor.transform.Rotate(0, Random.Range(0f, 360f), 0, Space.World);

                        // Робимо гриби випадкового розміру (від 30% до 60% від оригіналу) для реалістичності
                        float randomScale = Random.Range(0.3f, 0.6f);
                        spawnedDecor.transform.localScale = spawnedDecor.transform.localScale * randomScale;

                        occupiedPoints.Add(currentTile);
                    }
                }
            }
        }
    }
}
