using UnityEngine;
using UnityEngine.InputSystem;

public class GameFlowController : MonoBehaviour
{
    public static GameFlowController Instance { get; private set; }

    [Header("Ссылки")]
    [SerializeField] private FpsController playerController;

    public RunMode CurrentMode { get; private set; } = RunMode.Gameplay;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Time.timeScale = 1f;
    }

    private void Start()
    {
        SetMode(RunMode.Gameplay);
        ResetPlayerLookForward();
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.tabKey.wasPressedThisFrame)
        {
            if (CurrentMode == RunMode.Gameplay)
                SetMode(RunMode.InventoryOpen);
            else if (CurrentMode == RunMode.InventoryOpen)
                SetMode(RunMode.Gameplay);
        }
    }

    public void SetMode(RunMode newMode)
    {
        CurrentMode = newMode;

        bool unlockCursor = newMode == RunMode.InventoryOpen ||
                            newMode == RunMode.RewardSelection ||
                            newMode == RunMode.RouletteSpinning;

        Cursor.lockState = unlockCursor ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = unlockCursor;

        // По ТЗ инвентарь не ставит игру на паузу
        Time.timeScale = 1f;

        RunEvents.RaiseModeChanged(newMode);
    }

    public void ResetPlayerLookForward()
    {
        if (playerController != null)
            playerController.ResetLookStraight();
    }
}