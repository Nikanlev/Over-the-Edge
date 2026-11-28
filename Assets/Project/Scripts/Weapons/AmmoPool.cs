using System;
using System.Collections.Generic;
using UnityEngine;

public class AmmoPool : MonoBehaviour
{
    [Serializable]
    public struct ClassAmmoEntry
    {
        public WeaponClassType weaponClass;
        public int amount;
    }

    [SerializeField] private List<ClassAmmoEntry> startingAmmo = new List<ClassAmmoEntry>();

    private readonly Dictionary<WeaponClassType, int> ammoByClass = new Dictionary<WeaponClassType, int>();

    public event Action<WeaponClassType, int> OnAmmoChanged;

    private void Awake()
    {
        foreach (WeaponClassType type in Enum.GetValues(typeof(WeaponClassType)))
            ammoByClass[type] = 0;

        foreach (var entry in startingAmmo)
            ammoByClass[entry.weaponClass] = Mathf.Max(0, entry.amount);
    }

    private void Start()
    {
        foreach (var kvp in ammoByClass)
            OnAmmoChanged?.Invoke(kvp.Key, kvp.Value);
    }

    public bool IsInfiniteClass(WeaponClassType weaponClass)
    {
        return weaponClass == WeaponClassType.Melee;
    }

    public int GetAmmo(WeaponClassType weaponClass)
    {
        if (IsInfiniteClass(weaponClass)) return int.MaxValue;
        return ammoByClass.TryGetValue(weaponClass, out int val) ? val : 0;
    }

    public void AddAmmo(WeaponClassType weaponClass, int amount)
    {
        if (IsInfiniteClass(weaponClass) || amount <= 0) return;

        int current = GetAmmo(weaponClass);
        int updated = current + amount;
        ammoByClass[weaponClass] = updated;
        OnAmmoChanged?.Invoke(weaponClass, updated);
    }

    public int ConsumeAmmo(WeaponClassType weaponClass, int requestedAmount)
    {
        if (IsInfiniteClass(weaponClass) || requestedAmount <= 0)
            return requestedAmount;

        int current = GetAmmo(weaponClass);
        int taken = Mathf.Min(current, requestedAmount);
        if (taken > 0)
        {
            int remaining = current - taken;
            ammoByClass[weaponClass] = remaining;
            OnAmmoChanged?.Invoke(weaponClass, remaining);
        }
        return taken;
    }
}