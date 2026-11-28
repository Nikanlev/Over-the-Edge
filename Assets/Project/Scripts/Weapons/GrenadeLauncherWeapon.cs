using System.Collections.Generic;
using UnityEngine;

public class GrenadeLauncherWeapon : WeaponBase
{
    [SerializeField] private bool requireActivatedEnemy = true;
    [SerializeField] private Collider activeRoomCollider;

    protected override void ExecuteAttack()
    {
        Transform origin = fireOrigin != null ? fireOrigin : Camera.main?.transform;
        if (origin == null) return;

        Vector3 spawnPos = origin.position + origin.forward * 0.8f;

        if (config.projectilePrefab != null)
        {
            GameObject proj = Instantiate(config.projectilePrefab, spawnPos, Quaternion.LookRotation(origin.forward));
            var rb = proj.GetComponent<Rigidbody>();
            if (rb != null)
            {
                if (config.isArcGrenade)
                {
                    rb.useGravity = true;
                    Vector3 dir = (origin.forward + Vector3.up * 0.25f).normalized;
                    rb.linearVelocity = dir * config.projectileSpeed;
                }
                else
                {
                    rb.useGravity = false;
                    rb.linearVelocity = origin.forward * config.projectileSpeed;
                }
            }

            var grenadeProj = proj.GetComponent<GrenadeProjectile>();
            if (grenadeProj != null)
            {
                grenadeProj.Init(
                    directDamage: GetTotalDamage(),
                    splashDamage: config.splashDamage,
                    splashRadius: config.splashRadius,
                    selfDamage: config.selfDamageOnSplash,
                    playerStats: playerStats,
                    explosionEffect: config.explosionEffectPrefab,
                    requireActivatedEnemy: requireActivatedEnemy,
                    roomBoundsCollider: activeRoomCollider
                );
            }
            return;
        }

        float maxDist = config.infiniteRange ? 500f : 120f;
        Vector3 hitPoint = origin.position + origin.forward * maxDist;
        GameObject directObj = null;

        if (Physics.Raycast(origin.position, origin.forward, out RaycastHit hit, maxDist, ~0, QueryTriggerInteraction.Ignore))
        {
            hitPoint = hit.point;
            directObj = hit.collider.gameObject;
        }

        ExplodeAt(hitPoint, directObj);
    }

    public void ExplodeAt(Vector3 point, GameObject directObj)
    {
        if (directObj != null && !HitscanOrMeleeWeapon.CanApplyDamageToObject(directObj, requireActivatedEnemy))
            return;

        if (config.explosionEffectPrefab != null)
            Instantiate(config.explosionEffectPrefab, point, Quaternion.identity);

        if (directObj != null)
            HitscanOrMeleeWeapon.ApplyDamageToObject(directObj, GetTotalDamage(), requireActivatedEnemy);

        if (config.splashRadius > 0f && config.splashDamage > 0f)
        {
            var hitRoots = new HashSet<Transform>();
            Transform directRoot = HitscanOrMeleeWeapon.GetEnemyRoot(directObj);
            if (directRoot != null) hitRoots.Add(directRoot);

            Collider[] hits = Physics.OverlapSphere(point, config.splashRadius, ~0, QueryTriggerInteraction.Ignore);
            foreach (var col in hits)
            {
                Transform root = HitscanOrMeleeWeapon.GetEnemyRoot(col.gameObject);
                if (root == null || hitRoots.Contains(root)) continue;
                hitRoots.Add(root);
                HitscanOrMeleeWeapon.ApplyDamageToObject(col.gameObject, config.splashDamage, requireActivatedEnemy);
            }
        }

        if (selfDamage > 0f && playerStats != null)
        {
            float dist = Vector3.Distance(playerStats.transform.position, point);
            if (dist <= config.splashRadius)
                playerStats.TakeDamage(selfDamage, isBullet: false);
        }
    }

    private float selfDamage => config != null ? config.selfDamageOnSplash : 0f;
}