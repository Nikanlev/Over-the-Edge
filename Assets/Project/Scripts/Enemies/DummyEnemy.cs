using UnityEngine;

public class DummyEnemy : MonoBehaviour
{
    [SerializeField] private float maxHp = 100f;
    [SerializeField] private bool destroyOnZeroHp = false;

    private float currentHp;

    private void Awake()
    {
        currentHp = maxHp;
    }

    public void TakeDamage(float amount)
    {
        if (amount <= 0f) return;

        currentHp -= amount;
        if (currentHp <= 0f)
        {
            currentHp = destroyOnZeroHp ? 0f : maxHp;
            if (destroyOnZeroHp)
                Destroy(gameObject);
        }
    }
}