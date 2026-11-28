using System;
using System.Collections.Generic;
using UnityEngine;

public class SyringeApplicator : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private PlayerStatsAndAura playerStats;
    [SerializeField] private RainbowScreenEffect rainbowEffect;

    private readonly List<SyringeConfig> appliedSyringes = new List<SyringeConfig>();

    public IReadOnlyList<SyringeConfig> AppliedSyringes => appliedSyringes;
    public float TotalHealthBonusFromSyringes { get; private set; }
    public float TotalStaminaBonusFromSyringes { get; private set; }
    public float TotalDamageBonusFromSyringes { get; private set; }
    public bool HasHighAchievement { get; private set; }

    public event Action OnSyringesChanged;

    private void Awake()
    {
        if (playerStats == null)
            playerStats = GetComponent<PlayerStatsAndAura>();

        if (rainbowEffect == null)
            rainbowEffect = FindFirstObjectByType<RainbowScreenEffect>();
    }

    public void ApplySyringe(SyringeConfig config)
    {
        if (config == null) return;

        appliedSyringes.Add(config);

        TotalHealthBonusFromSyringes += config.healthDelta;
        TotalStaminaBonusFromSyringes += config.staminaDelta;
        TotalDamageBonusFromSyringes += config.damageDelta;

        if (playerStats != null)
            playerStats.ModifyStatsFromSyringe(config.healthDelta, config.staminaDelta, config.damageDelta);

        if (config.specialEffect == SyringeSpecialEffect.RainbowAndHighAchievement)
        {
            if (rainbowEffect != null)
                rainbowEffect.ActivateRainbow();

            if (!HasHighAchievement)
            {
                HasHighAchievement = true;
                string title = string.IsNullOrWhiteSpace(config.achievementTitle) ? "Наркоман" : config.achievementTitle;
                RunEvents.RaiseToastMessage($"Получено достижение: {title}!");
            }
        }
        else if (config.specialEffect == SyringeSpecialEffect.AuraFarmerAbility)
        {
            if (playerStats != null)
                playerStats.UnlockAuraFarmer();
        }

        OnSyringesChanged?.Invoke();
    }
}