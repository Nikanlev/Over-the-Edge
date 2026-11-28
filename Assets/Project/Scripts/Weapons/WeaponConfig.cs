using UnityEngine;

[CreateAssetMenu(fileName = "WeaponConfig", menuName = "Game/Weapon Config")]
public class WeaponConfig : ScriptableObject
{
    [Header("Основное")]
    public string weaponName = "Пушка";
    public WeaponClassType weaponClass = WeaponClassType.Pistol;
    public RarityType rarity = RarityType.Common;
    public int dropWeight = 5;
    public Sprite icon;

    [Header("Урон и стрельба")]
    public float damage = 5f;
    public float splashDamage = 0f;
    public float splashRadius = 0f;
    public float selfDamageOnSplash = 0f;
    public bool infiniteRange = true;
    public float meleeRange = 2.2f;
    public float fireInterval = 0.4f;

    [Header("Ближний бой / Отталкивание / Кровь")]
    public float knockbackForce = 0f;
    public bool usesHealthAsAmmo = false;
    public float healthCostPerShot = 1f;
    public float healPercentOnPickup = 0f;

    [Header("Бросок оружия (для Лома)")]
    public bool canThrowWeapon = false;
    public float throwDamage = 10f;
    public float throwCooldown = 2f;
    public float throwSpeed = 24f;
    public GameObject thrownPickupPrefab;

    [Header("Обойма и перезарядка")]
    public bool infiniteMagazine = false;
    public int magazineSize = 30;
    public int ammoGivenOnPickup = 120;
    public float reloadDuration = 2.5f;
    public bool autoReloadTick = false;
    public float autoReloadInterval = 3f;

    [Header("Снаряды и взрывы")]
    public bool isArcGrenade = false;
    public bool isDirectProjectile = false;
    public float projectileSpeed = 28f;
    public GameObject projectilePrefab;
    public GameObject explosionEffectPrefab;

    [Header("Перегрев (для пулемёта)")]
    public bool usesHeatSystem = false;
    public float maxHeat = 70f;
    public float heatPerShot = 0.5f;
    public float warningHeatThreshold = 50f;
    public float heatCoolDelay = 5f;
    public float heatCoolPerSecond = 10f;
    public bool breakOnMaxHeat = true;

    [Header("Надпись КД между выстрелами")]
    public bool showFireCooldownLabel = false;
    public float cooldownLabelUpdateStep = 0.1f;
    public string fireCooldownFormat = "КД: {0:0.0}с";
}