using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class GrenadeProjectile : MonoBehaviour
{
    [SerializeField] private float lifeTime = 6f;

    private float directDamage;
    private float splashDamage;
    private float splashRadius;
    private float selfDamage;
    private bool requireActivatedEnemy = true;
    private Collider roomBoundsCollider;
    private PlayerStatsAndAura playerStats;
    private GameObject explosionEffect;
    private bool exploded;

    public void Init(
        float directDamage,
        float splashDamage,
        float splashRadius,
        float selfDamage,
        PlayerStatsAndAura playerStats,
        GameObject explosionEffect,
        bool requireActivatedEnemy = true,
        Collider roomBoundsCollider = null)
    {
        this.directDamage = directDamage;
        this.splashDamage = splashDamage;
        this.splashRadius = splashRadius;
        this.selfDamage = selfDamage;
        this.playerStats = playerStats;
        this.explosionEffect = explosionEffect;
        this.requireActivatedEnemy = requireActivatedEnemy;
        this.roomBoundsCollider = roomBoundsCollider;
        Destroy(gameObject, lifeTime);
    }

    private void Update()
    {
        if (roomBoundsCollider != null)
        {
            Vector3 closest = roomBoundsCollider.ClosestPoint(transform.position);
            if ((closest - transform.position).sqrMagnitude > 0.0001f)
            {
                Destroy(gameObject);
            }
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (exploded) return;

        GameObject hitObj = collision.collider.gameObject;
        if (!HitscanOrMeleeWeapon.CanApplyDamageToObject(hitObj, requireActivatedEnemy))
        {
            Destroy(gameObject);
            return;
        }

        exploded = true;

        if (explosionEffect != null)
            Instantiate(explosionEffect, transform.position, Quaternion.identity);

        if (directDamage > 0f)
            HitscanOrMeleeWeapon.ApplyDamageToObject(hitObj, directDamage, requireActivatedEnemy);

        if (splashRadius > 0f && splashDamage > 0f)
        {
            var hitRoots = new HashSet<Transform>();
            Transform directRoot = HitscanOrMeleeWeapon.GetEnemyRoot(hitObj);
            if (directRoot != null) hitRoots.Add(directRoot);

            Collider[] hits = Physics.OverlapSphere(transform.position, splashRadius, ~0, QueryTriggerInteraction.Ignore);
            foreach (var col in hits)
            {
                Transform root = HitscanOrMeleeWeapon.GetEnemyRoot(col.gameObject);
                if (root == null || hitRoots.Contains(root)) continue;
                hitRoots.Add(root);
                HitscanOrMeleeWeapon.ApplyDamageToObject(col.gameObject, splashDamage, requireActivatedEnemy);
            }
        }

        if (selfDamage > 0f && playerStats != null)
        {
            float dist = Vector3.Distance(playerStats.transform.position, transform.position);
            if (dist <= splashRadius)
                playerStats.TakeDamage(selfDamage, isBullet: false);
        }

        Destroy(gameObject);
    }
}