using UnityEngine;
using UnityEngine.InputSystem;

public class TestCheatTrigger : MonoBehaviour
{
    [Header("Ссылки на игрока")]
    [SerializeField] private ArmorInventory armorInventory;
    [SerializeField] private SyringeApplicator syringeApplicator;
    [SerializeField] private PlayerStatsAndAura playerStats;

    [Header("Ассеты для теста")]
    [SerializeField] private ArmorConfig testScrapMetal;
    [SerializeField] private ArmorConfig testBarrel;
    [SerializeField] private SyringeConfig testRainbowSyringe;
    [SerializeField] private SyringeConfig testAuraFarmerSyringe;
    [SerializeField] private SyringeConfig testDamageOrStatSyringe;

    private void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        // F1 — надеть "Металлолом"
        if (kb.f1Key.wasPressedThisFrame && armorInventory != null && testScrapMetal != null)
        {
            bool ok = armorInventory.EquipFromConfig(testScrapMetal);
            RunEvents.RaiseToastMessage(ok ? "Надет: Металлолом" : "Слоты брони полны (макс 3)!");
        }

        // F2 — надеть "Бочку" (-20% скорости, +50% траты стамины при беге)
        if (kb.f2Key.wasPressedThisFrame && armorInventory != null && testBarrel != null)
        {
            bool ok = armorInventory.EquipFromConfig(testBarrel);
            RunEvents.RaiseToastMessage(ok ? "Надет: Бочка" : "Слоты брони полны (макс 3)!");
        }

        // F3 — применить шприц "Шприц веселая)))" (радуга + достижение)
        if (kb.f3Key.wasPressedThisFrame && syringeApplicator != null && testRainbowSyringe != null)
            syringeApplicator.ApplySyringe(testRainbowSyringe);

        // F4 — применить шприц "Аура Фармер"
        if (kb.f4Key.wasPressedThisFrame && syringeApplicator != null && testAuraFarmerSyringe != null)
            syringeApplicator.ApplySyringe(testAuraFarmerSyringe);

        // F5 — применить обычный/ржавый шприц
        if (kb.f5Key.wasPressedThisFrame && syringeApplicator != null && testDamageOrStatSyringe != null)
            syringeApplicator.ApplySyringe(testDamageOrStatSyringe);

        // F6 — имитировать попадание пули (урон 25)
        if (kb.f6Key.wasPressedThisFrame && playerStats != null)
            playerStats.TakeDamage(25f, isBullet: true);

        // F7 — имитировать непулевой урон / взрыв (урон 35)
        if (kb.f7Key.wasPressedThisFrame && playerStats != null)
            playerStats.TakeDamage(35f, isBullet: false);
    }
}