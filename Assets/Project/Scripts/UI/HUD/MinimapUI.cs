using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MinimapUI : MonoBehaviour
{
    [Header("Корень окна карты и контейнер ячеек")]
    [SerializeField] private GameObject mapRoot;
    [SerializeField] private RectTransform gridContainer;
    [SerializeField] private Image cellPrefab;
    [SerializeField] private GameObject clearedCrossPrefab; // опционально
    [SerializeField] private Key holdKey = Key.M;

    [Header("Размер сетки и цвета маркеров")]
    [SerializeField] private float cellSize = 36f;
    [SerializeField] private float cellSpacing = 4f;
    [SerializeField] private Color normalChunkColor = new Color(0.25f, 0.27f, 0.33f, 0.92f);
    [SerializeField] private Color startChunkColor = new Color(0.20f, 0.78f, 0.42f, 0.95f);
    [SerializeField] private Color endChunkColor = new Color(0.92f, 0.32f, 0.32f, 0.95f);
    [SerializeField] private Color clearedCrossColor = new Color(0.95f, 0.95f, 0.95f, 0.95f);
    [SerializeField] private Color playerMarkerColor = new Color(1.0f, 0.85f, 0.2f, 1.0f);

    [Header("Ссылки на генератор и игрока")]
    [SerializeField] private LevelGenerator levelGenerator;
    [SerializeField] private Transform playerTransform;

    private readonly List<CellEntry> spawnedCells = new List<CellEntry>();
    private RectTransform playerMarker;
    private float worldCellSize = 20f;
    private bool isShowing;

    private struct CellEntry
    {
        public LevelChunk Chunk;
        public RectTransform Rect;
        public GameObject CrossObj;
    }

    private void Awake()
    {
        if (levelGenerator == null)
            levelGenerator = FindAnyObjectByType<LevelGenerator>();

        if (playerTransform == null)
        {
            var fps = FindAnyObjectByType<FpsController>();
            if (fps != null) playerTransform = fps.transform;
        }

        CreatePlayerMarker();
        SetVisible(false);
    }

    private void OnEnable()
    {
        if (levelGenerator != null)
            levelGenerator.OnLevelGenerated += HandleLevelGenerated;
    }

    private void OnDisable()
    {
        if (levelGenerator != null)
            levelGenerator.OnLevelGenerated -= HandleLevelGenerated;
    }

    private void Update()
    {
        bool pressedNewInput = Keyboard.current != null && Keyboard.current[holdKey].isPressed;
        bool pressedLegacyFallback = false;

        try
        {
            if (holdKey == Key.M) pressedLegacyFallback = Input.GetKey(KeyCode.M);
            else if (holdKey == Key.Z) pressedLegacyFallback = Input.GetKey(KeyCode.Z);
        }
        catch
        {
            // Игнорируем, если используется только новый Input System
        }

        bool shouldShow = pressedNewInput || pressedLegacyFallback;

        if (shouldShow != isShowing)
        {
            SetVisible(shouldShow);
            if (shouldShow)
                RebuildGrid();
        }

        if (isShowing)
        {
            RefreshClearedMarks();
            UpdatePlayerMarkerPosition();
        }
    }

    private void HandleLevelGenerated(int _)
    {
        if (isShowing)
            RebuildGrid();
    }

    private void SetVisible(bool visible)
    {
        isShowing = visible;
        if (mapRoot != null)
            mapRoot.SetActive(visible);
    }

    private void CreatePlayerMarker()
    {
        if (gridContainer == null || playerMarker != null) return;

        GameObject markerObj = new GameObject("PlayerMarker");
        markerObj.transform.SetParent(gridContainer, false);

        playerMarker = markerObj.AddComponent<RectTransform>();
        playerMarker.sizeDelta = new Vector2(cellSize * 0.45f, cellSize * 0.45f);

        Image img = markerObj.AddComponent<Image>();
        img.color = playerMarkerColor;
        img.raycastTarget = false;
    }

    private GameObject CreateCrossForCell(Transform parent)
    {
        if (clearedCrossPrefab != null)
        {
            GameObject customCross = Instantiate(clearedCrossPrefab, parent);
            customCross.SetActive(false);
            return customCross;
        }

        GameObject crossRoot = new GameObject("ClearedCross");
        crossRoot.transform.SetParent(parent, false);

        RectTransform rootRt = crossRoot.AddComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        float barLength = cellSize * 0.72f;
        float barThickness = Mathf.Max(2f, cellSize * 0.1f);

        CreateCrossBar(rootRt, "BarA", 45f, barLength, barThickness);
        CreateCrossBar(rootRt, "BarB", -45f, barLength, barThickness);

        crossRoot.SetActive(false);
        return crossRoot;
    }

    private void CreateCrossBar(Transform parent, string barName, float angleZ, float length, float thickness)
    {
        GameObject bar = new GameObject(barName);
        bar.transform.SetParent(parent, false);

        RectTransform rt = bar.AddComponent<RectTransform>();
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(length, thickness);
        rt.localRotation = Quaternion.Euler(0f, 0f, angleZ);

        Image img = bar.AddComponent<Image>();
        img.color = clearedCrossColor;
        img.raycastTarget = false;
    }

    public void RebuildGrid()
    {
        ClearCells();

        if (levelGenerator == null || gridContainer == null || cellPrefab == null) return;

        var chunksField = typeof(LevelGenerator).GetField(
            "orderedChunks",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var cellSizeField = typeof(LevelGenerator).GetField(
            "cellSize",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        if (cellSizeField != null)
            worldCellSize = (float)cellSizeField.GetValue(levelGenerator);

        var orderedChunks = chunksField?.GetValue(levelGenerator) as List<LevelChunk>;
        if (orderedChunks == null || orderedChunks.Count == 0) return;

        int minX = int.MaxValue, maxX = int.MinValue;
        int minY = int.MaxValue, maxY = int.MinValue;

        for (int i = 0; i < orderedChunks.Count; i++)
        {
            Vector2Int c = orderedChunks[i].GridCoord;
            if (c.x < minX) minX = c.x;
            if (c.x > maxX) maxX = c.x;
            if (c.y < minY) minY = c.y;
            if (c.y > maxY) maxY = c.y;
        }

        float step = cellSize + cellSpacing;
        float centerX = (minX + maxX) * 0.5f;
        float centerY = (minY + maxY) * 0.5f;

        for (int i = 0; i < orderedChunks.Count; i++)
        {
            LevelChunk chunk = orderedChunks[i];
            Image cell = Instantiate(cellPrefab, gridContainer);
            cell.raycastTarget = false;

            if (i == 0)
                cell.color = startChunkColor;
            else if (i == orderedChunks.Count - 1)
                cell.color = endChunkColor;
            else
                cell.color = normalChunkColor;

            RectTransform rt = cell.rectTransform;
            rt.sizeDelta = new Vector2(cellSize, cellSize);
            rt.anchoredPosition = new Vector2(
                (chunk.GridCoord.x - centerX) * step,
                (chunk.GridCoord.y - centerY) * step);

            GameObject cross = CreateCrossForCell(rt);
            cross.SetActive(chunk.IsCleared);

            spawnedCells.Add(new CellEntry
            {
                Chunk = chunk,
                Rect = rt,
                CrossObj = cross
            });
        }

        if (playerMarker != null)
            playerMarker.SetAsLastSibling();

        UpdatePlayerMarkerPosition();
    }

    private void RefreshClearedMarks()
    {
        for (int i = 0; i < spawnedCells.Count; i++)
        {
            CellEntry entry = spawnedCells[i];
            if (entry.CrossObj != null && entry.Chunk != null)
            {
                bool showCross = entry.Chunk.IsCleared;
                if (entry.CrossObj.activeSelf != showCross)
                    entry.CrossObj.SetActive(showCross);
            }
        }
    }

    private void UpdatePlayerMarkerPosition()
    {
        if (playerMarker == null || playerTransform == null || levelGenerator == null) return;

        var chunksField = typeof(LevelGenerator).GetField(
            "orderedChunks",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var orderedChunks = chunksField?.GetValue(levelGenerator) as List<LevelChunk>;
        if (orderedChunks == null || orderedChunks.Count == 0) return;

        int minX = int.MaxValue, maxX = int.MinValue;
        int minY = int.MaxValue, maxY = int.MinValue;

        for (int i = 0; i < orderedChunks.Count; i++)
        {
            Vector2Int c = orderedChunks[i].GridCoord;
            if (c.x < minX) minX = c.x;
            if (c.x > maxX) maxX = c.x;
            if (c.y < minY) minY = c.y;
            if (c.y > maxY) maxY = c.y;
        }

        float step = cellSize + cellSpacing;
        float centerX = (minX + maxX) * 0.5f;
        float centerY = (minY + maxY) * 0.5f;

        float gridX = playerTransform.position.x / worldCellSize;
        float gridY = playerTransform.position.z / worldCellSize;

        playerMarker.anchoredPosition = new Vector2(
            (gridX - centerX) * step,
            (gridY - centerY) * step);
    }

    private void ClearCells()
    {
        for (int i = 0; i < spawnedCells.Count; i++)
        {
            if (spawnedCells[i].Rect != null)
                Destroy(spawnedCells[i].Rect.gameObject);
        }
        spawnedCells.Clear();
    }
}