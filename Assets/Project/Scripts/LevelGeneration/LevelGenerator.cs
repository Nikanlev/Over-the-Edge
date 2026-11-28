using System;
using System.Collections.Generic;
using UnityEngine;

public class LevelGenerator : MonoBehaviour
{
    public const int TotalChunksPerLevel = 10;

    [Header("Размер клетки сетки и поворот")]
    [SerializeField] private float cellSize = 20f;
    [SerializeField] private bool randomRotateChunks90 = true;

    [Header("Загрузка префабов из папок Resources (4 этапа + финал)")]
    [SerializeField] private bool loadFromResourcesFolders = false;
    [SerializeField] private string startFolder = "LevelChunks/Start";
    [SerializeField] private string easyFolder = "LevelChunks/Easy";
    [SerializeField] private string mediumFolder = "LevelChunks/Medium";
    [SerializeField] private string hardFolder = "LevelChunks/Hard";
    [SerializeField] private string exitFolder = "LevelChunks/Exit";

    [Header("Префабы кусочков по этапам (если не из Resources)")]
    [SerializeField] private List<LevelChunk> startChunks = new List<LevelChunk>();
    [SerializeField] private List<LevelChunk> easyChunks = new List<LevelChunk>();
    [SerializeField] private List<LevelChunk> mediumChunks = new List<LevelChunk>();
    [SerializeField] private List<LevelChunk> hardChunks = new List<LevelChunk>();
    [SerializeField] private List<LevelChunk> exitChunks = new List<LevelChunk>();

    [Header("Портал и игрок")]
    [SerializeField] private ExitPortal exitPortalPrefab;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private bool autoGenerateOnStart = true;
    [SerializeField] private bool regenerateImmediatelyOnPortal = true;

    private readonly Dictionary<Vector2Int, LevelChunk> spawnedByCoord = new Dictionary<Vector2Int, LevelChunk>();
    private readonly List<LevelChunk> orderedChunks = new List<LevelChunk>();
    private GameObject currentLevelRoot;
    private ExitPortal spawnedPortal;
    private int currentLevelNumber = 0;

    public int CurrentLevelNumber => currentLevelNumber;
    public event Action<int> OnLevelGenerated;
    public event Action OnPortalReadyForRoulette;

    private static readonly Vector2Int[] DirOffsets =
    {
        new Vector2Int(0, 1),  // North (+Z)
        new Vector2Int(1, 0),  // East (+X)
        new Vector2Int(0, -1), // South (-Z)
        new Vector2Int(-1, 0)  // West (-X)
    };

    private void Awake()
    {
        if (playerTransform == null)
        {
            var fps = FindAnyObjectByType<FpsController>();
            if (fps != null) playerTransform = fps.transform;
        }

        if (loadFromResourcesFolders)
            LoadChunksFromResources();
    }

    private void Start()
    {
        if (autoGenerateOnStart)
            GenerateNextLevel();
    }

    private void LoadChunksFromResources()
    {
        LoadFolderIntoList(startFolder, startChunks);
        LoadFolderIntoList(easyFolder, easyChunks);
        LoadFolderIntoList(mediumFolder, mediumChunks);
        LoadFolderIntoList(hardFolder, hardChunks);
        LoadFolderIntoList(exitFolder, exitChunks);
    }

    private static void LoadFolderIntoList(string folder, List<LevelChunk> targetList)
    {
        if (string.IsNullOrWhiteSpace(folder)) return;
        GameObject[] loaded = Resources.LoadAll<GameObject>(folder);
        if (loaded == null || loaded.Length == 0) return;

        targetList.Clear();
        foreach (var go in loaded)
        {
            if (go == null) continue;
            var chunk = go.GetComponent<LevelChunk>();
            if (chunk != null)
                targetList.Add(chunk);
        }
    }

    public void ClearCurrentLevel()
    {
        if (currentLevelRoot != null)
        {
            Destroy(currentLevelRoot);
            currentLevelRoot = null;
        }

        spawnedByCoord.Clear();
        orderedChunks.Clear();
        spawnedPortal = null;
    }

    public void GenerateNextLevel()
    {
        ClearCurrentLevel();
        currentLevelNumber++;

        currentLevelRoot = new GameObject($"Level_{currentLevelNumber}");
        currentLevelRoot.transform.SetParent(transform, false);

        List<Vector2Int> pathCoords = BuildNonOverlappingPath(TotalChunksPerLevel);

        for (int i = 0; i < pathCoords.Count; i++)
        {
            Vector2Int coord = pathCoords[i];
            LevelChunk prefab = PickPrefabForStep(i);
            if (prefab == null)
            {
                Debug.LogWarning($"[LevelGenerator] Нет префаба для шага {i + 1} (уровень {currentLevelNumber}).");
                continue;
            }

            Vector3 worldPos = new Vector3(coord.x * cellSize, 0f, coord.y * cellSize);
            Quaternion rot = randomRotateChunks90
                ? Quaternion.Euler(0f, UnityEngine.Random.Range(0, 4) * 90f, 0f)
                : Quaternion.identity;

            LevelChunk instance = Instantiate(prefab, worldPos, rot, currentLevelRoot.transform);
            instance.name = $"Chunk_{i + 1:00}_{coord.x}_{coord.y}";
            instance.SetupGridCoord(coord);

            spawnedByCoord[coord] = instance;
            orderedChunks.Add(instance);
        }

        ConnectNeighbors();
        PlacePlayerAtStart();
        SpawnPortalAtEnd();

        OnLevelGenerated?.Invoke(currentLevelNumber);
    }

    private List<Vector2Int> BuildNonOverlappingPath(int count)
    {
        List<Vector2Int> path = new List<Vector2Int>(count);
        HashSet<Vector2Int> occupied = new HashSet<Vector2Int>();

        Vector2Int current = Vector2Int.zero;
        path.Add(current);
        occupied.Add(current);

        int safety = 0;
        while (path.Count < count && safety < 500)
        {
            safety++;
            List<Vector2Int> freeNeighbors = new List<Vector2Int>();
            foreach (var offset in DirOffsets)
            {
                Vector2Int candidate = current + offset;
                if (!occupied.Contains(candidate))
                    freeNeighbors.Add(candidate);
            }

            if (freeNeighbors.Count > 0)
            {
                Vector2Int next = freeNeighbors[UnityEngine.Random.Range(0, freeNeighbors.Count)];
                path.Add(next);
                occupied.Add(next);
                current = next;
            }
            else
            {
                // Откатываемся назад, если упёрлись в тупик
                if (path.Count > 1)
                {
                    path.RemoveAt(path.Count - 1);
                    current = path[path.Count - 1];
                }
                else
                {
                    break;
                }
            }
        }

        return path;
    }

    private LevelChunk PickPrefabForStep(int index0Based)
    {
        // 1-й кусок (index 0): стартовый
        if (index0Based == 0)
            return PickRandom(startChunks) ?? PickAnyFallback();

        // 2-4 куски (index 1..3): простая сложность
        if (index0Based <= 3)
            return PickRandom(easyChunks) ?? PickAnyFallback();

        // 5-7 куски (index 4..6): средняя сложность
        if (index0Based <= 6)
            return PickRandom(mediumChunks) ?? PickAnyFallback();

        // 8-9 куски (index 7..8): сложная сложность
        if (index0Based <= 8)
            return PickRandom(hardChunks) ?? PickAnyFallback();

        // 10-й кусок (index 9): окончательный
        return PickRandom(exitChunks) ?? PickRandom(hardChunks) ?? PickAnyFallback();
    }

    private static LevelChunk PickRandom(List<LevelChunk> list)
    {
        if (list == null || list.Count == 0) return null;
        List<LevelChunk> valid = new List<LevelChunk>();
        foreach (var item in list)
            if (item != null) valid.Add(item);
        if (valid.Count == 0) return null;
        return valid[UnityEngine.Random.Range(0, valid.Count)];
    }

    private LevelChunk PickAnyFallback()
    {
        return PickRandom(startChunks) ?? PickRandom(easyChunks) ?? PickRandom(mediumChunks) ?? PickRandom(hardChunks) ?? PickRandom(exitChunks);
    }

    private void ConnectNeighbors()
    {
        // Сначала закрываем все 4 локальные стороны у каждого куска
        for (int i = 0; i < orderedChunks.Count; i++)
        {
            LevelChunk chunk = orderedChunks[i];
            chunk.SetNeighbor(ChunkDirection.North, false);
            chunk.SetNeighbor(ChunkDirection.East, false);
            chunk.SetNeighbor(ChunkDirection.South, false);
            chunk.SetNeighbor(ChunkDirection.West, false);
        }

        // Открываем проходы только между последовательными кусками пути (i -> i + 1)
        // с учётом текущего поворота каждого чанка по Y
        for (int i = 0; i < orderedChunks.Count - 1; i++)
        {
            LevelChunk current = orderedChunks[i];
            LevelChunk next = orderedChunks[i + 1];
            Vector2Int delta = next.GridCoord - current.GridCoord;

            Vector3 worldDirToNext = new Vector3(delta.x, 0f, delta.y).normalized;
            Vector3 worldDirToCurrent = -worldDirToNext;

            ChunkDirection localDirOnCurrent = WorldDirToLocalChunkDirection(current.transform, worldDirToNext);
            ChunkDirection localDirOnNext = WorldDirToLocalChunkDirection(next.transform, worldDirToCurrent);

            current.SetNeighbor(localDirOnCurrent, true);
            next.SetNeighbor(localDirOnNext, true);
        }
    }

    private static ChunkDirection WorldDirToLocalChunkDirection(Transform chunkTransform, Vector3 worldDir)
    {
        Vector3 localDir = chunkTransform.InverseTransformDirection(worldDir);
        localDir.y = 0f;

        if (localDir.sqrMagnitude < 0.0001f)
            return ChunkDirection.North;

        // Определяем ближайшую из 4 локальных осей: North (+Z), East (+X), South (-Z), West (-X)
        if (Mathf.Abs(localDir.z) >= Mathf.Abs(localDir.x))
            return localDir.z >= 0f ? ChunkDirection.North : ChunkDirection.South;
        else
            return localDir.x >= 0f ? ChunkDirection.East : ChunkDirection.West;
    }

    private void SpawnPortalAtEnd()
    {
        if (exitPortalPrefab == null || orderedChunks.Count == 0) return;

        LevelChunk lastChunk = orderedChunks[orderedChunks.Count - 1];
        Transform portalSpot = lastChunk.PortalSpawnPoint;

        // Спавним в currentLevelRoot (Scale = 1,1,1), чтобы масштаб куска (20,1,20) не растягивал портал
        Transform parent = currentLevelRoot != null ? currentLevelRoot.transform : null;
        spawnedPortal = Instantiate(exitPortalPrefab, portalSpot.position, portalSpot.rotation, parent);
        spawnedPortal.Initialize(this);
    }

    private void PlacePlayerAtStart()
    {
        if (playerTransform == null || orderedChunks.Count == 0) return;

        Transform spawn = orderedChunks[0].PlayerSpawnPoint;
        var cc = playerTransform.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        playerTransform.SetPositionAndRotation(spawn.position, spawn.rotation);

        if (cc != null) cc.enabled = true;
    }

    public void HandleExitPortalTriggered()
    {
        OnPortalReadyForRoulette?.Invoke();

        if (regenerateImmediatelyOnPortal)
        {
            GenerateNextLevel();
        }
    }
}