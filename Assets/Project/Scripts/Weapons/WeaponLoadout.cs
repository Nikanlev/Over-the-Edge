using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponLoadout : MonoBehaviour
{
    public const int QuickSlotCount = 3;

    [Header("Ссылки")]
    [SerializeField] private Transform weaponHolder;
    [SerializeField] private AmmoPool ammoPool;
    [SerializeField] private PlayerStatsAndAura playerStats;

    [Header("Стартовое оружие (префабы с WeaponBase)")]
    [SerializeField] private List<WeaponBase> startingWeaponPrefabs = new List<WeaponBase>();

    private readonly WeaponBase[] quickSlots = new WeaponBase[QuickSlotCount];
    private readonly List<WeaponBase> reserveWeapons = new List<WeaponBase>();
    private int activeSlotIndex = 0;

    public WeaponBase ActiveWeapon => quickSlots[activeSlotIndex];
    public int ActiveSlotIndex => activeSlotIndex;
    public IReadOnlyList<WeaponBase> QuickSlots => quickSlots;
    public IReadOnlyList<WeaponBase> ReserveWeapons => reserveWeapons;

    public event Action OnLoadoutChanged;

    private void Awake()
    {
        if (ammoPool == null) ammoPool = GetComponent<AmmoPool>();
        if (playerStats == null) playerStats = GetComponent<PlayerStatsAndAura>();
    }

    private void Start()
    {
        foreach (var prefab in startingWeaponPrefabs)
        {
            if (prefab != null)
                AddWeapon(prefab);
        }

        SelectQuickSlot(0);
    }

    private void Update()
    {
        if (GameFlowController.Instance != null && GameFlowController.Instance.CurrentMode != RunMode.Gameplay)
            return;

        HandleSlotSwitchInput();
        HandleCombatInput();
    }

    private void HandleSlotSwitchInput()
    {
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;

        if (keyboard != null)
        {
            if (keyboard.digit1Key.wasPressedThisFrame) SelectQuickSlot(0);
            else if (keyboard.digit2Key.wasPressedThisFrame) SelectQuickSlot(1);
            else if (keyboard.digit3Key.wasPressedThisFrame) SelectQuickSlot(2);
            else if (keyboard.rKey.wasPressedThisFrame && ActiveWeapon != null)
                ActiveWeapon.TryStartReload();
        }

        if (mouse != null)
        {
            float scrollY = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scrollY) > 0.01f)
            {
                int dir = scrollY > 0f ? -1 : 1;
                int next = (activeSlotIndex + dir + QuickSlotCount) % QuickSlotCount;
                SelectQuickSlot(next);
            }
        }
    }

    private void HandleCombatInput()
    {
        var mouse = Mouse.current;
        if (mouse == null || ActiveWeapon == null) return;

        if (mouse.leftButton.isPressed)
            ActiveWeapon.TryFire();
    }

    public WeaponBase GetSlotWeapon(int index)
    {
        if (index < 0 || index >= QuickSlotCount) return null;
        return quickSlots[index];
    }

    public void SelectSlot(int slotIndex)
    {
        SelectQuickSlot(slotIndex);
    }

    public void SelectQuickSlot(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= QuickSlotCount) return;

        activeSlotIndex = slotIndex;

        for (int i = 0; i < QuickSlotCount; i++)
        {
            if (quickSlots[i] != null)
                quickSlots[i].gameObject.SetActive(i == activeSlotIndex);
        }

        foreach (var w in reserveWeapons)
        {
            if (w != null)
                w.gameObject.SetActive(false);
        }

        OnLoadoutChanged?.Invoke();
    }

    public void AddWeapon(WeaponBase prefab)
    {
        if (prefab == null || weaponHolder == null) return;

        WeaponBase instance = Instantiate(prefab, weaponHolder);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.Initialize(ammoPool, playerStats);
        instance.OnWeaponBroken += HandleWeaponBroken;

        int emptyQuickSlot = -1;
        for (int i = 0; i < QuickSlotCount; i++)
        {
            if (quickSlots[i] == null)
            {
                emptyQuickSlot = i;
                break;
            }
        }

        if (emptyQuickSlot != -1)
        {
            quickSlots[emptyQuickSlot] = instance;
            instance.gameObject.SetActive(emptyQuickSlot == activeSlotIndex);
        }
        else
        {
            reserveWeapons.Add(instance);
            instance.gameObject.SetActive(false);
        }

        OnLoadoutChanged?.Invoke();
    }

    public void SwapSlots(int slotA, int slotB)
    {
        if (slotA == slotB) return;
        if (slotA < 0 || slotA >= QuickSlotCount || slotB < 0 || slotB >= QuickSlotCount) return;

        WeaponBase temp = quickSlots[slotA];
        quickSlots[slotA] = quickSlots[slotB];
        quickSlots[slotB] = temp;

        if (activeSlotIndex == slotA) activeSlotIndex = slotB;
        else if (activeSlotIndex == slotB) activeSlotIndex = slotA;

        SelectQuickSlot(activeSlotIndex);
    }

    public void SwapReserveWithSlot(WeaponBase reserveWeapon, int slotIndex)
    {
        if (reserveWeapon == null) return;
        if (slotIndex < 0 || slotIndex >= QuickSlotCount) return;

        int reserveIndex = reserveWeapons.IndexOf(reserveWeapon);
        if (reserveIndex < 0) return;

        SwapReserveToQuickSlot(reserveIndex, slotIndex);
    }

    public void SwapReserveToQuickSlot(int reserveIndex, int quickSlotIndex)
    {
        if (reserveIndex < 0 || reserveIndex >= reserveWeapons.Count) return;
        if (quickSlotIndex < 0 || quickSlotIndex >= QuickSlotCount) return;

        WeaponBase reserveWeapon = reserveWeapons[reserveIndex];
        WeaponBase currentQuick = quickSlots[quickSlotIndex];

        quickSlots[quickSlotIndex] = reserveWeapon;
        reserveWeapons.RemoveAt(reserveIndex);

        if (currentQuick != null)
        {
            currentQuick.gameObject.SetActive(false);
            reserveWeapons.Add(currentQuick);
        }

        SelectQuickSlot(activeSlotIndex);
    }

    private void HandleWeaponBroken(WeaponBase brokenWeapon)
    {
        brokenWeapon.OnWeaponBroken -= HandleWeaponBroken;

        for (int i = 0; i < QuickSlotCount; i++)
        {
            if (quickSlots[i] == brokenWeapon)
            {
                quickSlots[i] = null;
                break;
            }
        }

        reserveWeapons.Remove(brokenWeapon);
        Destroy(brokenWeapon.gameObject);
        SelectQuickSlot(activeSlotIndex);
    }

    private void LateUpdate()
    {
        if (ActiveWeapon == null) return;

        // Если на оружии есть дочерний объект "Model" или "Pivot" — двигаем его, чтобы не перезаписывать корень оружия
        Transform target = ActiveWeapon.transform.Find("Model");
        if (target == null) target = ActiveWeapon.transform.Find("Pivot");
        if (target == null) target = ActiveWeapon.transform;

        Vector3 recoilPos = new Vector3(0f, 0f, -ActiveWeapon.CurrentRecoilBack);
        Vector3 recoilRot = new Vector3(-ActiveWeapon.CurrentRecoilPitch, 0f, 0f);

        target.localPosition = recoilPos;
        target.localRotation = Quaternion.Euler(recoilRot);
    }
}