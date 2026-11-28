using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerStatsAndAura : MonoBehaviour
{
    [Header("Здоровье")]
    [SerializeField] private float baseMaxHealth = 150f;
    public float CurrentHealth { get; private set; }
    public float MaxHealth { get; private set; }

    [Header("Стамина")]
    [SerializeField] private float baseMaxStamina = 100f;
    [SerializeField] private float staminaRegenPerSecond = 18f;
    [SerializeField] private float staminaRegenDelay = 0.75f;
    public float CurrentStamina { get; private set; }
    public float MaxStamina { get; private set; }
    public float StaminaPercent => MaxStamina <= 0f ? 0f : Mathf.Clamp01(CurrentStamina / MaxStamina) * 100f;

    [Header("Бонусы/дебафы от шприцов")]
    [SerializeField] private float bonusDamageFlat = 0f;
    public float BonusDamageFlat => bonusDamageFlat;

    [Header("Аура Фармер (ручная активация)")]
    [SerializeField] private bool hasAuraFarmerAbility = false;
    [SerializeField] private float auraCooldownDuration = 10f;
    [SerializeField] private Key auraActivationKey = Key.G;

    private float auraCooldownTimer = 0f;
    private bool isAuraReadyToActivate = false;
    private bool isBulletInvulnerable = false;

    public bool HasAuraFarmerAbility => hasAuraFarmerAbility;
    public bool IsAuraReadyToActivate => isAuraReadyToActivate;
    public bool IsBulletInvulnerable => isBulletInvulnerable;
    public float AuraCooldownRemaining => auraCooldownTimer;

    [Header("Ссылки")]
    [SerializeField] private ArmorInventory armorInventory;

    private float regenLockTimer = 0f;

    private void Awake()
    {
        if (armorInventory == null)
            armorInventory = GetComponent<ArmorInventory>();

        MaxHealth = baseMaxHealth;
        CurrentHealth = MaxHealth;

        MaxStamina = baseMaxStamina;
        CurrentStamina = MaxStamina;
    }

    private void Start()
    {
        RunEvents.RaiseHealthChanged(CurrentHealth, MaxHealth);
        RunEvents.RaiseStaminaPercentChanged(StaminaPercent);
        RunEvents.RaiseAuraStateChanged(false, 0f);
    }

    private void Update()
    {
        if (regenLockTimer > 0f)
        {
            regenLockTimer -= Time.deltaTime;
        }
        else if (CurrentStamina < MaxStamina)
        {
            CurrentStamina = Mathf.Min(MaxStamina, CurrentStamina + staminaRegenPerSecond * Time.deltaTime);
            RunEvents.RaiseStaminaPercentChanged(StaminaPercent);
        }

        HandleAuraManualInput();
        UpdateAuraCooldown();
    }

    private void HandleAuraManualInput()
    {
        if (!hasAuraFarmerAbility || isBulletInvulnerable || auraCooldownTimer > 0f)
            return;

        if (GameFlowController.Instance != null && GameFlowController.Instance.CurrentMode != RunMode.Gameplay)
            return;

        var kb = Keyboard.current;
        if (kb != null && kb[auraActivationKey].wasPressedThisFrame && isAuraReadyToActivate)
        {
            isAuraReadyToActivate = false;
            isBulletInvulnerable = true;
            RunEvents.RaiseAuraStateChanged(true, 0f);
        }
    }

    private void UpdateAuraCooldown()
    {
        if (!hasAuraFarmerAbility) return;

        if (auraCooldownTimer > 0f)
        {
            isBulletInvulnerable = false;
            isAuraReadyToActivate = false;
            auraCooldownTimer = Mathf.Max(0f, auraCooldownTimer - Time.deltaTime);

            if (auraCooldownTimer <= 0f)
            {
                // КД закончилось, но щит сам не включается — ждёт нажатия кнопки игроком
                isAuraReadyToActivate = true;
                RunEvents.RaiseAuraStateChanged(false, 0f);
            }
            else
            {
                RunEvents.RaiseAuraStateChanged(false, auraCooldownTimer);
            }
        }
        else
        {
            RunEvents.RaiseAuraStateChanged(isBulletInvulnerable, 0f);
        }
    }

    /// <summary>
    /// Вызывается редким шприцом: открывает способность и даёт готовность к активации кнопкой.
    /// </summary>
    public void UnlockAuraFarmer()
    {
        hasAuraFarmerAbility = true;

        if (auraCooldownTimer <= 0f && !isBulletInvulnerable)
        {
            isAuraReadyToActivate = true;
            RunEvents.RaiseAuraStateChanged(false, 0f);
        }

        RunEvents.RaiseToastMessage($"Открыта Аура Фармер! Нажми [{auraActivationKey}] для активации");
    }

    /// <summary>
    /// Вызывается при движении или стрельбе: убирает щит и запускает КД 10 сек.
    /// </summary>
    public void NotifyMovementOrShotAction()
    {
        if (!hasAuraFarmerAbility) return;

        if (isBulletInvulnerable)
        {
            isBulletInvulnerable = false;
            isAuraReadyToActivate = false;
            auraCooldownTimer = auraCooldownDuration;
            RunEvents.RaiseAuraStateChanged(false, auraCooldownTimer);
        }
    }

    public bool TrySpendStamina(float amount)
    {
        if (amount <= 0f) return true;
        if (CurrentStamina < amount) return false;

        CurrentStamina -= amount;
        regenLockTimer = staminaRegenDelay;
        RunEvents.RaiseStaminaPercentChanged(StaminaPercent);
        return true;
    }

    public void ModifyStatsFromSyringe(float healthDelta, float staminaDelta, float damageDelta)
    {
        MaxHealth = Mathf.Max(1f, MaxHealth + healthDelta);
        CurrentHealth = Mathf.Clamp(CurrentHealth + healthDelta, 0f, MaxHealth);

        MaxStamina = Mathf.Max(1f, MaxStamina + staminaDelta);
        CurrentStamina = Mathf.Clamp(CurrentStamina + staminaDelta, 0f, MaxStamina);

        bonusDamageFlat += damageDelta;

        RunEvents.RaiseHealthChanged(CurrentHealth, MaxHealth);
        RunEvents.RaiseStaminaPercentChanged(StaminaPercent);
    }

    public void TakeDamage(float rawDamage, bool isBullet = false)
    {
        if (rawDamage <= 0f) return;
        if (isBullet && isBulletInvulnerable)
        {
            RunEvents.RaiseToastMessage("Пуля блокирована Аурой Фармер!");
            return;
        }

        float totalArmor = armorInventory != null ? armorInventory.TotalArmorPoints : 0f;

        if (armorInventory != null)
            armorInventory.ApplyIncomingDamageToDurability(rawDamage);

        float healthDamage = Mathf.Max(0f, rawDamage - totalArmor);
        CurrentHealth = Mathf.Max(0f, CurrentHealth - healthDamage);
        RunEvents.RaiseHealthChanged(CurrentHealth, MaxHealth);

        if (CurrentHealth <= 0f)
        {
            RunEvents.RaiseToastMessage("Игрок погиб");
        }
    }
}