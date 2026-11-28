using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class HitscanOrMeleeWeapon : WeaponBase
{
    [Header("Визуал выстрела (опционально)")]
    [SerializeField] private BulletTracer tracerPrefab;

    [Header("Точка атаки (если не задана — возьмётся камера)")]
    [SerializeField] private Transform attackOriginOverride;

    [Header("Ограничение урона по активным врагам")]
    [SerializeField] private bool requireActivatedEnemy = true;

    private float throwCooldownTimer;
    private bool isThrownInWorld;

    public bool CanThrowNow => config != null && config.canThrowWeapon && !isThrownInWorld && throwCooldownTimer <= 0f;

    public void StartThrowCooldownAfterPickup()
    {
        isThrownInWorld = false;
        throwCooldownTimer = config != null ? config.throwCooldown : 2f;
        SetVisualVisible(true);
        NotifyState();
    }

    protected override void Update()
    {
        base.Update();

        if (throwCooldownTimer > 0f)
        {
            throwCooldownTimer = Mathf.Max(0f, throwCooldownTimer - Time.deltaTime);
            NotifyState();
        }

        if (!isThrownInWorld && config != null && config.canThrowWeapon && gameObject.activeInHierarchy)
        {
            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.wasPressedThisFrame)
            {
                TryThrowWeapon();
            }
        }
    }

    private Transform ResolveAttackOrigin()
    {
        if (attackOriginOverride != null) return attackOriginOverride;
        if (fireOrigin != null) return fireOrigin;
        if (Camera.main != null) return Camera.main.transform;

        var cam = FindAnyObjectByType<Camera>();
        return cam != null ? cam.transform : transform;
    }

    public bool TryThrowWeapon()
    {
        if (!CanThrowNow || config.thrownPickupPrefab == null)
            return false;

        Transform origin = ResolveAttackOrigin();
        if (origin == null) return false;

        isThrownInWorld = true;
        Vector3 spawnPos = origin.position + origin.forward * 0.8f;

        GameObject pickupObj = Instantiate(config.thrownPickupPrefab, spawnPos, Quaternion.LookRotation(origin.forward));
        var rb = pickupObj.GetComponent<Rigidbody>();
        if (rb != null)
            rb.linearVelocity = origin.forward * config.throwSpeed;

        var pickup = pickupObj.GetComponent<ThrownCrowbarPickup>();
        if (pickup != null)
        {
            float bonus = playerStats != null ? playerStats.BonusDamageFlat : 0f;
            pickup.Init(this, config.throwDamage + bonus, config.splashDamage, config.splashRadius);
        }

        SetVisualVisible(false);
        gameObject.SetActive(false);
        NotifyState();
        return true;
    }

    protected override void ExecuteAttack()
    {
        if (isThrownInWorld)
            return;

        Transform origin = ResolveAttackOrigin();
        if (origin == null) return;

        float maxDist = config.weaponClass == WeaponClassType.Melee
            ? Mathf.Max(0.5f, config.meleeRange)
            : (config.infiniteRange ? 500f : 100f);

        Vector3 startPos = fireOrigin != null ? fireOrigin.position : (origin.position + origin.forward * 0.5f);
        Vector3 endPos = origin.position + origin.forward * maxDist;

        if (Physics.Raycast(origin.position, origin.forward, out RaycastHit hit, maxDist, ~0, QueryTriggerInteraction.Ignore))
        {
            endPos = hit.point;
            GameObject primaryObj = hit.collider.gameObject;

            ApplyDamageToObject(primaryObj, GetTotalDamage(), requireActivatedEnemy);
            ApplyKnockback(primaryObj, origin.forward, requireActivatedEnemy);

            if (config.splashRadius > 0f && config.splashDamage > 0f)
            {
                var hitRoots = new HashSet<Transform>();
                Transform primaryRoot = GetEnemyRoot(primaryObj);
                if (primaryRoot != null) hitRoots.Add(primaryRoot);

                Collider[] nearby = Physics.OverlapSphere(hit.point, config.splashRadius, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < nearby.Length; i++)
                {
                    Transform root = GetEnemyRoot(nearby[i].gameObject);
                    if (root == null || hitRoots.Contains(root)) continue;

                    hitRoots.Add(root);
                    ApplyDamageToObject(nearby[i].gameObject, config.splashDamage, requireActivatedEnemy);
                    ApplyKnockback(nearby[i].gameObject, origin.forward, requireActivatedEnemy);
                }
            }
        }

        if (tracerPrefab != null && config.weaponClass != WeaponClassType.Melee)
        {
            BulletTracer tracer = Instantiate(tracerPrefab, startPos, Quaternion.identity);
            tracer.Initialize(endPos);
        }
    }

    private void ApplyKnockback(GameObject obj, Vector3 direction, bool checkActivated)
    {
        if (config == null || config.knockbackForce <= 0f || obj == null) return;
        if (!CanApplyDamageToObject(obj, checkActivated)) return;

        Transform root = GetEnemyRoot(obj);
        if (root == null) return;

        Transform[] allTransforms = root.GetComponentsInChildren<Transform>(true);
        Vector3[] savedScales = new Vector3[allTransforms.Length];
        for (int i = 0; i < allTransforms.Length; i++)
            savedScales[i] = allTransforms[i].localScale;

        Vector3 pushDir = new Vector3(direction.x, 0.1f, direction.z).normalized;
        float pushAmount = config.knockbackForce * 0.25f;

        var cc = root.GetComponent<CharacterController>();
        if (cc != null && cc.enabled)
        {
            cc.Move(pushDir * pushAmount);
        }
        else
        {
            var rb = root.GetComponent<Rigidbody>();
            if (rb != null && !rb.isKinematic)
            {
                rb.AddForce(pushDir * config.knockbackForce, ForceMode.Impulse);
            }
            else
            {
                root.position += pushDir * pushAmount;
            }
        }

        for (int i = 0; i < allTransforms.Length; i++)
        {
            if (allTransforms[i] != null)
                allTransforms[i].localScale = savedScales[i];
        }
    }

    public static bool CanApplyDamageToObject(GameObject obj, bool requireActivated = true)
    {
        if (obj == null) return false;

        var basic = obj.GetComponentInParent<BasicEnemy>();
        if (basic != null)
            return !requireActivated || basic.IsActivated;

        return true;
    }

    public static Transform GetEnemyRoot(GameObject obj)
    {
        if (obj == null) return null;
        var basic = obj.GetComponentInParent<BasicEnemy>();
        if (basic != null) return basic.transform;
        var dummy = obj.GetComponentInParent<DummyEnemy>();
        if (dummy != null) return dummy.transform;
        return null;
    }

    public static void ApplyDamageToObject(GameObject obj, float amount, bool requireActivated = true)
    {
        if (obj == null || amount <= 0f) return;
        if (!CanApplyDamageToObject(obj, requireActivated)) return;

        var basic = obj.GetComponentInParent<BasicEnemy>();
        if (basic != null)
        {
            basic.TakeDamage(amount);
            return;
        }

        var dummy = obj.GetComponentInParent<DummyEnemy>();
        if (dummy != null)
        {
            dummy.TakeDamage(amount);
        }
    }

    protected override bool CanAttack()
    {
        return !isThrownInWorld;
    }

    private void SetVisualVisible(bool visible)
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
                renderers[i].enabled = visible;
        }
    }

    private void OnEnable()
    {
        SetVisualVisible(!isThrownInWorld);
    }
}