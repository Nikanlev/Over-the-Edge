using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class InventoryUI : MonoBehaviour
{
    [Header("Корень окна инвентаря")]
    [SerializeField] private GameObject inventoryRoot;
    [SerializeField] private Key toggleKey = Key.Tab;

    [Header("Ссылки на системы игрока")]
    [SerializeField] private PlayerStatsAndAura playerStats;
    [SerializeField] private ArmorInventory armorInventory;
    [SerializeField] private SyringeApplicator syringeApplicator;
    [SerializeField] private AmmoPool ammoPool;
    [SerializeField] private WeaponLoadout weaponLoadout;

    [Header("Текстовые блоки (TextMeshPro)")]
    [SerializeField] private TMP_Text statsSummaryText;
    [SerializeField] private TMP_Text armorListText;
    [SerializeField] private TMP_Text syringesListText;
    [SerializeField] private TMP_Text ammoSummaryText;
    [SerializeField] private TMP_Text swapHintText;

    [Header("Слоты оружия (3 основных слота + контейнер резерва)")]
    [SerializeField] private Button[] activeSlotButtons = new Button[3];
    [SerializeField] private TMP_Text[] activeSlotLabels = new TMP_Text[3];
    [SerializeField] private Transform reserveContainer;
    [SerializeField] private Button reserveButtonPrefab;

    private readonly List<Button> spawnedReserveButtons = new List<Button>();
    private bool isOpen;
    private int selectedActiveSlot = -1;
    private WeaponBase selectedReserveWeapon;

    private void Awake()
    {
        if (playerStats == null) playerStats = FindAnyObjectByType<PlayerStatsAndAura>();
        if (armorInventory == null) armorInventory = FindAnyObjectByType<ArmorInventory>();
        if (syringeApplicator == null) syringeApplicator = FindAnyObjectByType<SyringeApplicator>();
        if (ammoPool == null) ammoPool = FindAnyObjectByType<AmmoPool>();
        if (weaponLoadout == null) weaponLoadout = FindAnyObjectByType<WeaponLoadout>();

        for (int i = 0; i < activeSlotButtons.Length; i++)
        {
            int slotIndex = i;
            if (activeSlotButtons[i] != null)
                activeSlotButtons[i].onClick.AddListener(() => OnActiveSlotClicked(slotIndex));
        }

        ForceCloseInventory();
    }

    private void Start()
    {
        // Гарантируем, что при старте игры инвентарь закрыт, режим Gameplay и курсор залочен
        isOpen = true;
        ForceCloseInventory();
    }

    private void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        if (kb[toggleKey].wasPressedThisFrame)
        {
            bool currentlyOpen = inventoryRoot != null ? inventoryRoot.activeSelf : isOpen;
            if (currentlyOpen)
                ForceCloseInventory();
            else
                ForceOpenInventory();
        }

        if (isOpen)
            RefreshStatsAndLists();
    }

    private void OnEnable()
    {
        if (armorInventory != null)
            armorInventory.OnArmorInventoryChanged += RefreshAll;
        if (syringeApplicator != null)
            syringeApplicator.OnSyringesChanged += RefreshAll;
        if (weaponLoadout != null)
            weaponLoadout.OnLoadoutChanged += RefreshWeaponSlotsAndReserve;
    }

    private void OnDisable()
    {
        if (armorInventory != null)
            armorInventory.OnArmorInventoryChanged -= RefreshAll;
        if (syringeApplicator != null)
            syringeApplicator.OnSyringesChanged -= RefreshAll;
        if (weaponLoadout != null)
            weaponLoadout.OnLoadoutChanged -= RefreshWeaponSlotsAndReserve;
    }

    private void LateUpdate()
    {
        isOpen = inventoryRoot != null && inventoryRoot.activeSelf;

        if (isOpen)
            ApplyCursorUnlocked();
        else
            ApplyCursorLocked();
    }

    public void ForceOpenInventory()
    {
        isOpen = true;
        selectedActiveSlot = -1;
        selectedReserveWeapon = null;

        if (inventoryRoot != null)
            inventoryRoot.SetActive(true);

        if (GameFlowController.Instance != null)
            GameFlowController.Instance.SetMode(RunMode.InventoryOpen);

        ApplyCursorUnlocked();
        RefreshAll();
    }

    public void ForceCloseInventory()
    {
        isOpen = false;
        selectedActiveSlot = -1;
        selectedReserveWeapon = null;

        if (inventoryRoot != null)
            inventoryRoot.SetActive(false);

        if (GameFlowController.Instance != null)
            GameFlowController.Instance.SetMode(RunMode.Gameplay);

        ApplyCursorLocked();
    }

    public void ApplyCursorLocked()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void ApplyCursorUnlocked()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void RefreshAll()
    {
        RefreshStatsAndLists();
        RefreshWeaponSlotsAndReserve();
    }

    private void RefreshStatsAndLists()
    {
        if (statsSummaryText != null && playerStats != null)
        {
            string auraStatus = !playerStats.HasAuraFarmerAbility
                ? "Не открыта"
                : playerStats.IsBulletInvulnerable
                    ? "Щит активен"
                    : playerStats.AuraCooldownRemaining > 0f
                        ? $"КД {playerStats.AuraCooldownRemaining:0.0}с"
                        : "Готова [G]";

            float syringeDmg = syringeApplicator != null ? syringeApplicator.TotalDamageBonusFromSyringes : 0f;
            string achievement = syringeApplicator != null && syringeApplicator.HasHighAchievement ? "Да" : "Нет";

            statsSummaryText.text =
                $"<b>Характеристики</b>\n" +
                $"HP: {Mathf.CeilToInt(playerStats.CurrentHealth)} / {Mathf.CeilToInt(playerStats.MaxHealth)}\n" +
                $"Стамина: {Mathf.RoundToInt(playerStats.CurrentStamina)} / {Mathf.RoundToInt(playerStats.MaxStamina)} ({Mathf.RoundToInt(playerStats.StaminaPercent)}%)\n" +
                $"Броня: {(armorInventory != null ? armorInventory.TotalArmorPoints : 0f):0.#}\n" +
                $"Бонус урона (шприцы): {syringeDmg:+0.#;-0.#;0}\n" +
                $"Аура Фармер: {auraStatus}\n" +
                $"Достижение «Наркоман»: {achievement}";
        }

        if (armorListText != null)
        {
            if (armorInventory == null || armorInventory.EquippedArmors.Count == 0)
            {
                armorListText.text = "<b>Надетая броня (0 / 3)</b>\nНет надетой брони";
            }
            else
            {
                var armors = armorInventory.EquippedArmors;
                string text = $"<b>Надетая броня ({armors.Count} / {ArmorInventory.MaxEquippedSlots})</b>\n";
                for (int i = 0; i < armors.Count; i++)
                {
                    var a = armors[i];
                    text += $"{i + 1}. {a.armorName} [{a.rarity}] — +{a.armorPoints:0.#} бр., прочность {Mathf.CeilToInt(a.currentDurability)}/{Mathf.CeilToInt(a.maxDurability)} (броня бр.: {a.armorOfArmor:0.#})\n";
                }
                armorListText.text = text.TrimEnd();
            }
        }

        if (syringesListText != null)
        {
            if (syringeApplicator == null || syringeApplicator.AppliedSyringes.Count == 0)
            {
                syringesListText.text = "<b>Применённые шприцы</b>\nПока не применялись";
            }
            else
            {
                var list = syringeApplicator.AppliedSyringes;
                string text = $"<b>Применённые шприцы ({list.Count})</b>\n";
                for (int i = 0; i < list.Count; i++)
                {
                    var s = list[i];
                    text += $"• {s.syringeName} (HP {s.healthDelta:+0;-0;0}, Стам {s.staminaDelta:+0;-0;0}, Урон {s.damageDelta:+0;-0;0})\n";
                }
                syringesListText.text = text.TrimEnd();
            }
        }

        if (ammoSummaryText != null && ammoPool != null)
        {
            string text = "<b>Запас патронов</b>\n";
            foreach (WeaponClassType cls in System.Enum.GetValues(typeof(WeaponClassType)))
            {
                string countStr = ammoPool.IsInfiniteClass(cls) ? "∞" : ammoPool.GetAmmo(cls).ToString();
                text += $"{cls}: {countStr}\n";
            }
            ammoSummaryText.text = text.TrimEnd();
        }
    }

    private void RefreshWeaponSlotsAndReserve()
    {
        if (weaponLoadout == null) return;

        for (int i = 0; i < activeSlotLabels.Length; i++)
        {
            if (activeSlotLabels[i] == null) continue;

            WeaponBase w = weaponLoadout.GetSlotWeapon(i);
            string marker = i == selectedActiveSlot ? " <color=#FFD54F>[ВЫБРАН]</color>" : string.Empty;
            string currentEquip = i == weaponLoadout.ActiveSlotIndex ? " (в руке)" : string.Empty;

            if (w != null && w.Config != null)
                activeSlotLabels[i].text = $"Слот {i + 1}: {w.Config.weaponName}{currentEquip}{marker}";
            else
                activeSlotLabels[i].text = $"Слот {i + 1}: [Пусто]{marker}";
        }

        ClearReserveButtons();

        if (reserveContainer == null || reserveButtonPrefab == null) return;

        IReadOnlyList<WeaponBase> reserve = weaponLoadout.ReserveWeapons;
        for (int i = 0; i < reserve.Count; i++)
        {
            WeaponBase resWeapon = reserve[i];
            if (resWeapon == null || resWeapon.Config == null) continue;

            Button btn = Instantiate(reserveButtonPrefab, reserveContainer);
            spawnedReserveButtons.Add(btn);

            var label = btn.GetComponentInChildren<TMP_Text>();
            bool isSelected = resWeapon == selectedReserveWeapon;
            if (label != null)
                label.text = $"{resWeapon.Config.weaponName}{(isSelected ? " *" : string.Empty)}";

            btn.onClick.AddListener(() => OnReserveWeaponClicked(resWeapon));
        }

        UpdateSwapHint();
    }

    private void ClearReserveButtons()
    {
        for (int i = 0; i < spawnedReserveButtons.Count; i++)
        {
            if (spawnedReserveButtons[i] != null)
                Destroy(spawnedReserveButtons[i].gameObject);
        }
        spawnedReserveButtons.Clear();
    }

    private void OnActiveSlotClicked(int slotIndex)
    {
        if (weaponLoadout == null) return;

        if (selectedReserveWeapon != null)
        {
            weaponLoadout.SwapReserveWithSlot(selectedReserveWeapon, slotIndex);
            selectedReserveWeapon = null;
            selectedActiveSlot = -1;
            RefreshWeaponSlotsAndReserve();
            return;
        }

        if (selectedActiveSlot == -1)
        {
            selectedActiveSlot = slotIndex;
            RefreshWeaponSlotsAndReserve();
            return;
        }

        if (selectedActiveSlot == slotIndex)
        {
            weaponLoadout.SelectSlot(slotIndex);
            selectedActiveSlot = -1;
            RefreshWeaponSlotsAndReserve();
            return;
        }

        weaponLoadout.SwapSlots(selectedActiveSlot, slotIndex);
        selectedActiveSlot = -1;
        RefreshWeaponSlotsAndReserve();
    }

    private void OnReserveWeaponClicked(WeaponBase resWeapon)
    {
        selectedActiveSlot = -1;
        selectedReserveWeapon = selectedReserveWeapon == resWeapon ? null : resWeapon;
        RefreshWeaponSlotsAndReserve();
    }

    private void UpdateSwapHint()
    {
        if (swapHintText == null) return;

        if (selectedReserveWeapon != null && selectedReserveWeapon.Config != null)
            swapHintText.text = $"Выбрано из резерва: {selectedReserveWeapon.Config.weaponName} — нажми на Слот 1, 2 или 3 для замены";
        else if (selectedActiveSlot != -1)
            swapHintText.text = $"Выбран Слот {selectedActiveSlot + 1} — нажми другой слот для перестановки или повторно, чтобы взять в руку";
        else
            swapHintText.text = "Нажми слот оружия или предмет из резерва, чтобы поменять местами";
    }
}