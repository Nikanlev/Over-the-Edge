using UnityEngine;

[CreateAssetMenu(fileName = "ArmorConfig", menuName = "Game/Armor Config")]
public class ArmorConfig : ScriptableObject
{
    [Header("Основное")]
    public string armorName = "Металлолом";
    public RarityType rarity = RarityType.Common;
    public int dropWeight = 5;
    public Sprite icon;

    [Header("Защита и прочность")]
    public float armorPoints = 3f;         // сколько брони добавляет игроку
    public float maxDurability = 200f;     // стартовая прочность
    public float armorOfArmor = 0f;        // "броня брони" (как зачарование на прочность)

    [Header("Модификаторы и особые эффекты")]
    public float speedMultiplier = 1f;         // например 0.8f для -20% скорости
    public float sprintDrainMultiplier = 1f;   // например 1.5f для +50% траты стамины при беге
    public bool isNdlDebugArmor = false;       // отладочная броня
}