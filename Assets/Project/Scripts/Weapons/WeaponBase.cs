using System;
using UnityEngine;

public abstract class WeaponBase : MonoBehaviour
{
    [SerializeField] protected WeaponConfig config;
    [SerializeField] protected Transform fireOrigin;

    public WeaponConfig Config => config;
    public int CurrentInMagazine { get; protected set; }
    public bool IsReloading { get; protected set; }
    public bool IsBroken { get; protected set; }
    public float CurrentHeat { get; protected set; }
    public bool IsOverheatWarningActive => config != null && config.usesHeatSystem && CurrentHeat >= config.warningHeatThreshold;

    public event Action<WeaponBase> OnWeaponBroken;
    public event Action<WeaponBase> OnStateChanged;

    protected float fireCooldownTimer;
    protected float reloadTimer;
    protected float coolDelayTimer;
    protected float autoReloadTimer;

    protected AmmoPool ammoPool;
    protected PlayerStatsAndAura playerStats;

    public float FireCooldownRemaining => Mathf.Max(0f, fireCooldownTimer);
    public event Action<WeaponBase, string> OnFireCooldownTextChanged;

    private float cooldownLabelEmitTimer;
    private bool hadActiveFireCooldown;

    [Header("Отдача при атаке")]
    [SerializeField] protected float recoilBackAmount = 0.08f;
    [SerializeField] protected float recoilUpAngle = 3.5f;
    [SerializeField] protected float recoilReturnSpeed = 12f;

    public float CurrentRecoilBack { get; protected set; }
    public float CurrentRecoilPitch { get; protected set; }
    public virtual void Initialize(AmmoPool pool, PlayerStatsAndAura stats)
    {
        ammoPool = pool;
        playerStats = stats;

        if (config != null)
        {
            CurrentInMagazine = (config.infiniteMagazine || config.usesHealthAsAmmo) ? 999 : config.magazineSize;

            if (ammoPool != null && config.ammoGivenOnPickup > 0 && !ammoPool.IsInfiniteClass(config.weaponClass))
                ammoPool.AddAmmo(config.weaponClass, config.ammoGivenOnPickup);

            if (playerStats != null && config.healPercentOnPickup > 0f)
                HealPlayerByPercent(config.healPercentOnPickup);
        }

        NotifyState();
    }

    private void HealPlayerByPercent(float fraction)
    {
        var type = playerStats.GetType();
        var maxHpProp = type.GetProperty("MaxHealth");
        var curHpProp = type.GetProperty("CurrentHealth");
        if (maxHpProp != null && curHpProp != null)
        {
            float maxHp = (float)maxHpProp.GetValue(playerStats);
            float curHp = (float)curHpProp.GetValue(playerStats);
            float healAmount = maxHp * fraction;
            if (healAmount > 0f && curHp < maxHp)
                playerStats.ModifyStatsFromSyringe(Mathf.Min(healAmount, maxHp - curHp), 0f, 0f);
        }
    }

    private bool TrySpendHealthCost(float amount)
    {
        if (amount <= 0f) return true;
        if (playerStats == null) return false;

        var type = playerStats.GetType();
        var curHpProp = type.GetProperty("CurrentHealth");
        if (curHpProp == null) return false;

        float curHp = (float)curHpProp.GetValue(playerStats);
        if (curHp <= amount) return false;

        playerStats.ModifyStatsFromSyringe(-amount, 0f, 0f);
        return true;
    }

    protected virtual void Update()
    {
        if (config == null || IsBroken) return;

        if (fireCooldownTimer > 0f)
            fireCooldownTimer -= Time.deltaTime;

        if (fireCooldownTimer > 0f)
        {
            fireCooldownTimer = Mathf.Max(0f, fireCooldownTimer - Time.deltaTime);
            hadActiveFireCooldown = true;
            UpdateFireCooldownLabel();
        }
        else if (hadActiveFireCooldown)
        {
            hadActiveFireCooldown = false;
            cooldownLabelEmitTimer = 0f;
            EmitCooldownLabel(string.Empty);
        }

        UpdateHeatSystem();
        UpdateReloadSystem();
        CurrentRecoilBack = Mathf.MoveTowards(CurrentRecoilBack, 0f, recoilReturnSpeed * recoilBackAmount * Time.deltaTime);
        CurrentRecoilPitch = Mathf.MoveTowards(CurrentRecoilPitch, 0f, recoilReturnSpeed * recoilUpAngle * Time.deltaTime);
    }

    protected void UpdateHeatSystem()
    {
        if (!config.usesHeatSystem) return;

        if (coolDelayTimer > 0f)
        {
            coolDelayTimer -= Time.deltaTime;
        }
        else if (CurrentHeat > 0f)
        {
            CurrentHeat = Mathf.Max(0f, CurrentHeat - config.heatCoolPerSecond * Time.deltaTime);
            NotifyState();
        }
    }

    protected void UpdateReloadSystem()
    {
        if (config.infiniteMagazine || config.usesHealthAsAmmo) return;

        if (config.autoReloadTick)
        {
            if (CurrentInMagazine < config.magazineSize && ammoPool != null && ammoPool.GetAmmo(config.weaponClass) > 0)
            {
                autoReloadTimer += Time.deltaTime;
                if (autoReloadTimer >= config.autoReloadInterval)
                {
                    autoReloadTimer = 0f;
                    int taken = ammoPool.ConsumeAmmo(config.weaponClass, 1);
                    if (taken > 0)
                    {
                        CurrentInMagazine = Mathf.Min(config.magazineSize, CurrentInMagazine + taken);
                        NotifyState();
                    }
                }
            }
            else
            {
                autoReloadTimer = 0f;
            }
            return;
        }

        if (IsReloading)
        {
            reloadTimer -= Time.deltaTime;
            if (reloadTimer <= 0f)
            {
                IsReloading = false;
                int needed = config.magazineSize - CurrentInMagazine;
                int taken = ammoPool != null ? ammoPool.ConsumeAmmo(config.weaponClass, needed) : needed;
                CurrentInMagazine += taken;
                NotifyState();
            }
        }
    }

    private void UpdateFireCooldownLabel()
    {
        if (config == null || !config.showFireCooldownLabel)
            return;

        if (fireCooldownTimer <= 0f)
        {
            EmitCooldownLabel(string.Empty);
            return;
        }

        cooldownLabelEmitTimer -= Time.deltaTime;
        if (cooldownLabelEmitTimer <= 0f)
        {
            float step = Mathf.Max(0.02f, config.cooldownLabelUpdateStep);
            cooldownLabelEmitTimer = step;
            string fmt = string.IsNullOrEmpty(config.fireCooldownFormat) ? "КД: {0:0.0}с" : config.fireCooldownFormat;
            EmitCooldownLabel(string.Format(fmt, fireCooldownTimer));
        }
    }

    private void EmitCooldownLabel(string text)
    {
        OnFireCooldownTextChanged?.Invoke(this, text);
    }
    public void TryStartReload()
    {
        if (config == null || IsBroken || config.infiniteMagazine || config.usesHealthAsAmmo || config.autoReloadTick || IsReloading)
            return;

        if (CurrentInMagazine >= config.magazineSize) return;
        if (ammoPool == null || ammoPool.GetAmmo(config.weaponClass) <= 0) return;

        IsReloading = true;
        reloadTimer = config.reloadDuration;
        NotifyState();
    }

    public bool TryFire()
    {
        if (config == null || IsBroken || IsReloading || fireCooldownTimer > 0f || !CanAttack())
            return false;

        if (config.usesHealthAsAmmo)
        {
            if (!TrySpendHealthCost(config.healthCostPerShot))
                return false;
        }
        else if (!config.infiniteMagazine)
        {
            if (CurrentInMagazine <= 0)
            {
                TryStartReload();
                return false;
            }
            CurrentInMagazine--;
        }

        fireCooldownTimer = config.fireInterval;

        if (playerStats != null)
            playerStats.NotifyMovementOrShotAction();

        if (config.usesHeatSystem)
        {
            CurrentHeat += config.heatPerShot;
            coolDelayTimer = config.heatCoolDelay;

            if (CurrentHeat >= config.maxHeat)
            {
                CurrentHeat = config.maxHeat;
                NotifyState();

                if (config.breakOnMaxHeat)
                {
                    BreakWeapon();
                    return true;
                }
            }
        }

        ExecuteAttack();
        CurrentRecoilBack += recoilBackAmount;
        CurrentRecoilPitch += recoilUpAngle;
        NotifyState();
        return true;
    }

    protected virtual void BreakWeapon()
    {
        IsBroken = true;
        RunEvents.RaiseToastMessage($"Оружие «{config.weaponName}» перегрелось и сломалось!");
        OnWeaponBroken?.Invoke(this);
        NotifyState();
    }

    protected float GetTotalDamage()
    {
        float bonus = playerStats != null ? playerStats.BonusDamageFlat : 0f;
        return Mathf.Max(0f, config.damage + bonus);
    }

    protected abstract void ExecuteAttack();

    protected void NotifyState()
    {
        OnStateChanged?.Invoke(this);
    }

    protected virtual bool CanAttack()
    {
        return true;
    }
}