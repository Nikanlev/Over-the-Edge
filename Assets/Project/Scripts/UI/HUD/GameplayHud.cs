using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameplayHud : MonoBehaviour
{
    [Header("Ссылки на игрока")]
    [SerializeField] private PlayerStatsAndAura playerStats;
    [SerializeField] private ArmorInventory armorInventory;
    [SerializeField] private AmmoPool ammoPool;
    [SerializeField] private WeaponLoadout weaponLoadout;

    [Header("Тексты HUD (TextMeshPro)")]
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private TMP_Text staminaPercentText;
    [SerializeField] private TMP_Text armorText;
    [SerializeField] private TMP_Text weaponAndAmmoText;
    [SerializeField] private TMP_Text heatThermometerText;
    [SerializeField] private TMP_Text fireCooldownText;
    [SerializeField] private TMP_Text auraFarmerStatusText;
    [SerializeField] private TMP_Text toastText;

    [Header("Значок щита Ауры Фармер")]
    [SerializeField] private GameObject auraShieldBadgeObject;

    [Header("Шкала стамины")]
    [SerializeField] private RectTransform staminaBarFillRect;
    [SerializeField] private float staminaBarFullWidth = 240f;
    [SerializeField] private Image staminaFillImage;
    [SerializeField] private Color normalStaminaColor = new Color(0.2f, 0.85f, 0.45f);
    [SerializeField] private Color lowStaminaColor = new Color(0.95f, 0.35f, 0.2f);

    [Header("Эффект перегрева (50°+)")]
    [SerializeField] private Color normalHeatColor = Color.white;
    [SerializeField] private Color warningHeatColor = new Color(1f, 0.15f, 0.15f);
    [SerializeField] private float blinkSpeed = 8f;

    private float toastTimer;
    private float currentStaminaPercent = 100f;
    private bool hasEverUnlockedAura;

    private void OnEnable()
    {
        RunEvents.OnHealthChanged += HandleHealthChanged;
        RunEvents.OnStaminaPercentChanged += HandleStaminaChanged;
        RunEvents.OnArmorTotalChanged += HandleArmorChanged;
        RunEvents.OnAuraStateChanged += HandleAuraStateChanged;
        RunEvents.OnToastMessage += HandleToast;
    }

    private void OnDisable()
    {
        RunEvents.OnHealthChanged -= HandleHealthChanged;
        RunEvents.OnStaminaPercentChanged -= HandleStaminaChanged;
        RunEvents.OnArmorTotalChanged -= HandleArmorChanged;
        RunEvents.OnAuraStateChanged -= HandleAuraStateChanged;
        RunEvents.OnToastMessage -= HandleToast;
    }

    private void Start()
    {
        if (playerStats != null)
        {
            HandleHealthChanged(playerStats.CurrentHealth, playerStats.MaxHealth);
            HandleStaminaChanged(playerStats.StaminaPercent);
        }

        if (armorInventory != null)
            HandleArmorChanged(armorInventory.TotalArmorPoints);

        if (auraFarmerStatusText != null)
            auraFarmerStatusText.text = string.Empty;

        if (auraShieldBadgeObject != null)
            auraShieldBadgeObject.SetActive(false);

        if (toastText != null)
            toastText.text = string.Empty;

        if (fireCooldownText != null)
            fireCooldownText.text = string.Empty;
    }

    private void Update()
    {
        UpdateWeaponAndHeatUi();
        UpdateStaminaBlinkIfNeeded();

        if (toastTimer > 0f)
        {
            toastTimer -= Time.deltaTime;
            if (toastTimer <= 0f && toastText != null)
                toastText.text = string.Empty;
        }
    }

    private void HandleHealthChanged(float current, float max)
    {
        if (healthText != null)
            healthText.text = $"HP: {Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
    }

    private void HandleStaminaChanged(float percent)
    {
        currentStaminaPercent = Mathf.Clamp(percent, 0f, 100f);

        if (staminaPercentText != null)
            staminaPercentText.text = $"{Mathf.RoundToInt(currentStaminaPercent)}%";

        float normalized = currentStaminaPercent / 100f;
        Color targetColor = normalized < 0.25f ? lowStaminaColor : normalStaminaColor;

        if (staminaBarFillRect != null)
        {
            Vector2 size = staminaBarFillRect.sizeDelta;
            size.x = staminaBarFullWidth * normalized;
            staminaBarFillRect.sizeDelta = size;

            var img = staminaBarFillRect.GetComponent<Image>();
            if (img != null)
                img.color = targetColor;
        }

        if (staminaFillImage != null)
        {
            staminaFillImage.fillAmount = normalized;
            staminaFillImage.color = targetColor;
        }
    }

    private void UpdateStaminaBlinkIfNeeded()
    {
        if (currentStaminaPercent > 0.01f) return;

        float pulse = Mathf.PingPong(Time.time * blinkSpeed, 1f);
        Color blinkCol = Color.Lerp(lowStaminaColor, Color.white, pulse * 0.4f);

        if (staminaBarFillRect != null)
        {
            var img = staminaBarFillRect.GetComponent<Image>();
            if (img != null) img.color = blinkCol;
        }

        if (staminaFillImage != null)
            staminaFillImage.color = blinkCol;
    }

    private void HandleArmorChanged(float totalArmor)
    {
        if (armorText != null)
            armorText.text = $"Броня: {totalArmor:0.#}";
    }

    private void HandleAuraStateChanged(bool isInvulnerable, float cooldown)
    {
        if (playerStats != null && playerStats.HasAuraFarmerAbility)
            hasEverUnlockedAura = true;
        else if (isInvulnerable || cooldown > 0f)
            hasEverUnlockedAura = true;

        if (!hasEverUnlockedAura) return;

        if (auraShieldBadgeObject != null)
            auraShieldBadgeObject.SetActive(isInvulnerable);

        if (auraFarmerStatusText != null)
        {
            if (isInvulnerable)
            {
                auraFarmerStatusText.text = "Аура Фармер: ЩИТ АКТИВЕН";
                auraFarmerStatusText.color = new Color(0.35f, 0.9f, 1f);
            }
            else if (cooldown > 0f)
            {
                auraFarmerStatusText.text = $"Аура Фармер: КД {cooldown:0.0}с";
                auraFarmerStatusText.color = new Color(1f, 0.55f, 0.35f);
            }
            else
            {
                auraFarmerStatusText.text = "Аура Фармер: ГОТОВА [Нажми G]";
                auraFarmerStatusText.color = new Color(0.45f, 1f, 0.6f);
            }
        }
    }

    private void HandleToast(string message)
    {
        if (toastText == null) return;
        toastText.text = message;
        toastTimer = 3f;
    }

    private void UpdateWeaponAndHeatUi()
    {
        WeaponBase active = weaponLoadout != null ? weaponLoadout.ActiveWeapon : null;

        if (active == null || active.Config == null)
        {
            if (weaponAndAmmoText != null)
                weaponAndAmmoText.text = "Оружие: нет";
            if (heatThermometerText != null)
                heatThermometerText.text = string.Empty;
            if (fireCooldownText != null)
                fireCooldownText.text = string.Empty;
            return;
        }

        var cfg = active.Config;
        int reserveAmmo = ammoPool != null ? ammoPool.GetAmmo(cfg.weaponClass) : 0;
        string ammoLabel = ammoPool != null && ammoPool.IsInfiniteClass(cfg.weaponClass)
            ? "∞"
            : reserveAmmo.ToString();

        string magLabel = cfg.infiniteMagazine ? "∞" : active.CurrentInMagazine.ToString();
        string reloadSuffix = active.IsReloading ? " [Перезарядка...]" : string.Empty;

        if (weaponAndAmmoText != null)
            weaponAndAmmoText.text = $"[{weaponLoadout.ActiveSlotIndex + 1}] {cfg.weaponName}: {magLabel} / {ammoLabel}{reloadSuffix}";

        if (fireCooldownText != null)
        {
            if (cfg.showFireCooldownLabel && active.FireCooldownRemaining > 0.01f)
            {
                string fmt = string.IsNullOrEmpty(cfg.fireCooldownFormat) ? "КД: {0:0.0}с" : cfg.fireCooldownFormat;
                fireCooldownText.text = string.Format(fmt, active.FireCooldownRemaining);
            }
            else
            {
                fireCooldownText.text = string.Empty;
            }
        }

        if (heatThermometerText != null)
        {
            if (cfg.usesHeatSystem)
            {
                bool isHot = active.IsOverheatWarningActive;
                string warning = isHot
                    ? "\n! Стрельба без остановки приводит к перегреву !"
                    : string.Empty;

                heatThermometerText.text = $"Температура: {active.CurrentHeat:0.0}° / {cfg.maxHeat:0}°{warning}";

                if (isHot)
                {
                    float blink = Mathf.PingPong(Time.time * blinkSpeed, 1f);
                    heatThermometerText.color = Color.Lerp(warningHeatColor, Color.yellow, blink * 0.5f);
                }
                else
                {
                    heatThermometerText.color = normalHeatColor;
                }
            }
            else
            {
                heatThermometerText.text = string.Empty;
                heatThermometerText.color = normalHeatColor;
            }
        }
    }
}