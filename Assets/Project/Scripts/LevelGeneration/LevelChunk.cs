using System.Collections.Generic;
using UnityEngine;

public enum ChunkDirection
{
    North = 0, // +Z
    East = 1,  // +X
    South = 2, // -Z
    West = 3   // -X
}

public class LevelChunk : MonoBehaviour
{
    public bool IsCleared => cleared;
    public bool HasAnyEnemies => GetAliveEnemiesCount() > 0;

    [Header("Двери / заглушки проёмов с 4 сторон")]
    [SerializeField] private GameObject northDoor;
    [SerializeField] private GameObject eastDoor;
    [SerializeField] private GameObject southDoor;
    [SerializeField] private GameObject westDoor;

    [Header("Точки внутри куска (опционально)")]
    [SerializeField] private Transform playerSpawnPoint;
    [SerializeField] private Transform portalSpawnPoint;

    [Header("Проверка врагов внутри куска")]
    [SerializeField] private string enemyTag = "Enemy";
    [SerializeField] private bool lockDoorsWhenPlayerEnters = true;

    private readonly bool[] hasNeighbor = new bool[4];
    private readonly List<GameObject> trackedEnemies = new List<GameObject>();
    private bool combatStarted;
    private bool cleared;

    public Vector2Int GridCoord { get; private set; }
    public Transform PlayerSpawnPoint => playerSpawnPoint != null ? playerSpawnPoint : transform;
    public Transform PortalSpawnPoint => portalSpawnPoint != null ? portalSpawnPoint : transform;

    public void SetupGridCoord(Vector2Int coord)
    {
        GridCoord = coord;
    }

    public void SetNeighbor(ChunkDirection dir, bool connected)
    {
        int idx = (int)dir;
        hasNeighbor[idx] = connected;
        ApplyDoorState(dir, !connected);
    }

    public void SetAllDoorsLocked(bool locked)
    {
        SetSingleDoor(northDoor, locked || !hasNeighbor[(int)ChunkDirection.North]);
        SetSingleDoor(eastDoor, locked || !hasNeighbor[(int)ChunkDirection.East]);
        SetSingleDoor(southDoor, locked || !hasNeighbor[(int)ChunkDirection.South]);
        SetSingleDoor(westDoor, locked || !hasNeighbor[(int)ChunkDirection.West]);
    }

    private void ApplyDoorState(ChunkDirection dir, bool closed)
    {
        GameObject door = GetDoor(dir);
        SetSingleDoor(door, closed);
    }

    private void SetSingleDoor(GameObject door, bool active)
    {
        if (door != null)
            door.SetActive(active);
    }

    private GameObject GetDoor(ChunkDirection dir)
    {
        return dir switch
        {
            ChunkDirection.North => northDoor,
            ChunkDirection.East => eastDoor,
            ChunkDirection.South => southDoor,
            ChunkDirection.West => westDoor,
            _ => null
        };
    }

    private void Awake()
    {
        CollectChildEnemies();
    }

    private void Start()
    {
        CollectChildEnemies();
        // Если врагов в куске изначально нет — сразу считаем зачищенным
        if (GetAliveEnemiesCount() == 0)
        {
            cleared = true;
            SetAllDoorsLocked(false);
        }
    }

    private void Update()
    {
        if (!combatStarted || cleared) return;

        if (GetAliveEnemiesCount() == 0)
        {
            cleared = true;
            SetAllDoorsLocked(false);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!lockDoorsWhenPlayerEnters || cleared) return;

        if (other.CompareTag("Player") || other.GetComponentInParent<FpsController>() != null)
        {
            ActivateEnemies();

            if (GetAliveEnemiesCount() > 0)
            {
                combatStarted = true;
                SetAllDoorsLocked(true);
            }
        }
    }

    public void ActivateEnemies()
    {
        CollectChildEnemies();

        for (int i = 0; i < trackedEnemies.Count; i++)
        {
            GameObject enemyObj = trackedEnemies[i];
            if (enemyObj == null) continue;

            var basicEnemy = enemyObj.GetComponent<BasicEnemy>();
            if (basicEnemy != null)
                basicEnemy.ActivateCombat();
        }
    }

    private void CollectChildEnemies()
    {
        trackedEnemies.Clear();

        // Ищем всех потомков куска: либо с тегом Enemy, либо с DummyEnemy / именем содержащим Enemy
        Transform[] allChildren = GetComponentsInChildren<Transform>(true);
        foreach (var child in allChildren)
        {
            if (child == transform) continue;

            bool isEnemyByTag = !string.IsNullOrEmpty(enemyTag) && HasTagSafe(child.gameObject, enemyTag);
            bool isDummyEnemy = child.GetComponent<DummyEnemy>() != null;
            bool isEnemyByName = child.name.ToLower().Contains("enemy");

            if ((isEnemyByTag || isDummyEnemy || isEnemyByName) && !trackedEnemies.Contains(child.gameObject))
            {
                trackedEnemies.Add(child.gameObject);
            }
        }
    }

    private int GetAliveEnemiesCount()
    {
        int alive = 0;
        for (int i = trackedEnemies.Count - 1; i >= 0; i--)
        {
            GameObject enemy = trackedEnemies[i];
            if (enemy == null)
            {
                trackedEnemies.RemoveAt(i);
                continue;
            }

            if (enemy.activeInHierarchy)
                alive++;
        }
        return alive;
    }

    private static bool HasTagSafe(GameObject obj, string tag)
    {
        try
        {
            return obj.CompareTag(tag);
        }
        catch
        {
            return false;
        }
    }
}