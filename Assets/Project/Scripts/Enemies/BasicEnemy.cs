using UnityEngine;

public class BasicEnemy : MonoBehaviour
{
    [Header("Здоровье")]
    [SerializeField] private float maxHealth = 50f;

    [Header("Преследование и атака")]
    [SerializeField] private float moveSpeed = 4.5f;
    [SerializeField] private float stoppingDistance = 1.6f;
    [SerializeField] private float attackRange = 2.0f;
    [SerializeField] private float attackDamage = 12f;
    [SerializeField] private float attackCooldown = 1.2f;
    [SerializeField] private bool isBulletAttack = false;

    [Header("Отталкивание")]
    [SerializeField] private float knockbackDamping = 10f;

    private float currentHealth;
    private float attackTimer;
    private bool isActivated;
    private Transform playerTransform;
    private PlayerStatsAndAura playerStats;
    private Vector3 knockbackVelocity;
    private Vector3 initialLocalScale;

    public bool IsActivated => isActivated;

    private void Awake()
    {
        currentHealth = maxHealth;
        initialLocalScale = transform.localScale;
    }

    private void Start()
    {
        var fps = FindAnyObjectByType<FpsController>();
        if (fps != null)
        {
            playerTransform = fps.transform;
            playerStats = fps.GetComponent<PlayerStatsAndAura>();
        }

        if (playerStats == null)
            playerStats = FindAnyObjectByType<PlayerStatsAndAura>();
    }

    public void ActivateCombat()
    {
        isActivated = true;
    }

    public void DeactivateCombat()
    {
        isActivated = false;
    }

    public void AddKnockback(Vector3 impulse)
    {
        knockbackVelocity += new Vector3(impulse.x, 0f, impulse.z);
    }

    public void TakeDamage(float amount)
    {
        if (amount <= 0f) return;

        currentHealth -= amount;
        if (currentHealth <= 0f)
        {
            currentHealth = 0f;
            Destroy(gameObject);
        }
    }

    private void Update()
    {
        if (knockbackVelocity.sqrMagnitude > 0.0001f)
        {
            transform.position += knockbackVelocity * Time.deltaTime;
            knockbackVelocity = Vector3.Lerp(knockbackVelocity, Vector3.zero, knockbackDamping * Time.deltaTime);
        }

        if (!isActivated || playerTransform == null) return;

        if (attackTimer > 0f)
            attackTimer -= Time.deltaTime;

        Vector3 toPlayer = playerTransform.position - transform.position;
        Vector3 flatDir = new Vector3(toPlayer.x, 0f, toPlayer.z);
        float distance = flatDir.magnitude;

        if (flatDir.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(flatDir.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 10f * Time.deltaTime);
        }

        if (distance > stoppingDistance)
        {
            Vector3 moveStep = flatDir.normalized * (moveSpeed * Time.deltaTime);
            transform.position += moveStep;
        }

        if (distance <= attackRange && attackTimer <= 0f)
        {
            attackTimer = attackCooldown;
            PerformAttack();
        }
    }

    private void LateUpdate()
    {
        transform.localScale = initialLocalScale;

        Vector3 euler = transform.eulerAngles;
        transform.eulerAngles = new Vector3(0f, euler.y, 0f);
    }

    private void PerformAttack()
    {
        if (playerStats != null)
        {
            playerStats.TakeDamage(attackDamage, isBullet: isBulletAttack);
        }
    }

}