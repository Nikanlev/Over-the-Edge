using System;
using UnityEngine;

public enum RunMode
{
    Gameplay,
    InventoryOpen,
    RewardSelection,
    RouletteSpinning
}

public enum WeaponClassType
{
    Pistol,
    MachineGun,
    ArcGrenadeLauncher,
    DirectGrenadeLauncher,
    Melee
}

public enum RarityType
{
    Common,
    Rare,
    Epic,
    Mythic,
    Trash
}

public static class RunEvents
{
    public static event Action<RunMode> OnModeChanged;
    public static event Action<float, float> OnHealthChanged;       // currentHp, maxHp
    public static event Action<float> OnStaminaPercentChanged;     // 0..100
    public static event Action<float> OnArmorTotalChanged;         // totalArmor
    public static event Action<bool, float> OnAuraStateChanged;    // isInvulnerable, remainingCooldown
    public static event Action<string> OnToastMessage;             // уведомления / достижения

    public static void RaiseModeChanged(RunMode mode) => OnModeChanged?.Invoke(mode);
    public static void RaiseHealthChanged(float current, float max) => OnHealthChanged?.Invoke(current, max);
    public static void RaiseStaminaPercentChanged(float percent) => OnStaminaPercentChanged?.Invoke(percent);
    public static void RaiseArmorTotalChanged(float totalArmor) => OnArmorTotalChanged?.Invoke(totalArmor);
    public static void RaiseAuraStateChanged(bool isInvulnerable, float cooldown) => OnAuraStateChanged?.Invoke(isInvulnerable, cooldown);
    public static void RaiseToastMessage(string message) => OnToastMessage?.Invoke(message);
}