using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class EquippedArmorInstance
{
    public string armorName;
    public RarityType rarity;
    public float armorPoints;
    public float maxDurability;
    public float currentDurability;
    public float armorOfArmor;
    public float speedMultiplier = 1f;
    public float sprintDrainMultiplier = 1f;
    public bool isNdlDebugArmor;
}

public class ArmorInventory : MonoBehaviour
{
    public const int MaxEquippedSlots = 3;

    [SerializeField] private List<EquippedArmorInstance> equippedArmors = new List<EquippedArmorInstance>();

    public IReadOnlyList<EquippedArmorInstance> EquippedArmors => equippedArmors;
    public event Action OnArmorInventoryChanged;

    public float TotalArmorPoints
    {
        get
        {
            float sum = 0f;
            for (int i = 0; i < equippedArmors.Count; i++)
                sum += equippedArmors[i].armorPoints;
            return sum;
        }
    }

    public float MovementSpeedMultiplier
    {
        get
        {
            float mult = 1f;
            for (int i = 0; i < equippedArmors.Count; i++)
                mult *= equippedArmors[i].speedMultiplier;
            return mult;
        }
    }

    public float SprintDrainMultiplier
    {
        get
        {
            float mult = 1f;
            for (int i = 0; i < equippedArmors.Count; i++)
                mult *= equippedArmors[i].sprintDrainMultiplier;
            return mult;
        }
    }

    public bool HasNdlDebugArmor
    {
        get
        {
            for (int i = 0; i < equippedArmors.Count; i++)
                if (equippedArmors[i].isNdlDebugArmor) return true;
            return false;
        }
    }

    private void Start()
    {
        NotifyStats();
    }

    public bool EquipFromConfig(ArmorConfig config)
    {
        if (config == null) return false;

        var instance = new EquippedArmorInstance
        {
            armorName = config.armorName,
            rarity = config.rarity,
            armorPoints = config.armorPoints,
            maxDurability = config.maxDurability,
            currentDurability = config.maxDurability,
            armorOfArmor = config.armorOfArmor,
            speedMultiplier = config.speedMultiplier,
            sprintDrainMultiplier = config.sprintDrainMultiplier,
            isNdlDebugArmor = config.isNdlDebugArmor
        };

        return TryEquipArmor(instance);
    }

    public bool TryEquipArmor(EquippedArmorInstance newArmor)
    {
        if (newArmor == null || equippedArmors.Count >= MaxEquippedSlots)
            return false;

        newArmor.currentDurability = newArmor.maxDurability;
        equippedArmors.Add(newArmor);
        NotifyStats();
        return true;
    }

    public void UnequipAt(int index)
    {
        if (index < 0 || index >= equippedArmors.Count) return;
        equippedArmors.RemoveAt(index);
        NotifyStats();
    }

    /// <summary>
    /// Равномерно расходует прочность всех надетых бронек при получении входящего урона.
    /// </summary>
    public void ApplyIncomingDamageToDurability(float incomingDamage)
    {
        if (equippedArmors.Count == 0 || incomingDamage <= 0f) return;

        float share = incomingDamage / equippedArmors.Count;
        bool anyChanged = false;

        for (int i = equippedArmors.Count - 1; i >= 0; i--)
        {
            var item = equippedArmors[i];
            float durabilityLoss = Mathf.Max(1f, share - (item.armorOfArmor * 3f));
            item.currentDurability -= durabilityLoss;
            anyChanged = true;

            if (item.currentDurability <= 0f)
            {
                RunEvents.RaiseToastMessage($"Броня «{item.armorName}» сломалась!");
                equippedArmors.RemoveAt(i);
            }
        }

        if (anyChanged)
            NotifyStats();
    }

    public void NotifyStats()
    {
        RunEvents.RaiseArmorTotalChanged(TotalArmorPoints);
        OnArmorInventoryChanged?.Invoke();
    }
}