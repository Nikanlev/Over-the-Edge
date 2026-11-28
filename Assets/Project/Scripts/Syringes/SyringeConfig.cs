using UnityEngine;

public enum SyringeSpecialEffect
{
    None,
    RainbowAndHighAchievement, // "Шприц веселая)))"
    AuraFarmerAbility           // "Аура Фармер"
}

[CreateAssetMenu(fileName = "SyringeConfig", menuName = "Game/Syringe Config")]
public class SyringeConfig : ScriptableObject
{
    [Header("Основное")]
    public string syringeName = "Шприц скорости";
    public RarityType rarity = RarityType.Common;
    public int dropWeight = 5;
    public Sprite icon;

    [Header("Изменения характеристик (до конца игры)")]
    public float healthDelta = 0f;
    public float staminaDelta = 0f;
    public float damageDelta = 0f;

    [Header("Особые эффекты")]
    public SyringeSpecialEffect specialEffect = SyringeSpecialEffect.None;
    public string achievementTitle = "Наркоман";
}