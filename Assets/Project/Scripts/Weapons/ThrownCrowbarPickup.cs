using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Collider))]
public class ThrownCrowbarPickup : MonoBehaviour
{
    [SerializeField] private float pickupRadius = 2.5f;
    [SerializeField] private Key pickupKey = Key.E;

    private HitscanOrMeleeWeapon sourceWeapon;
    private float throwDamage;
    private float splashDamage;
    private float splashRadius;
    private bool hasHitEnemy;
    private Transform playerTransform;

    public void Init(HitscanOrMeleeWeapon weapon, float throwDamage, float splashDamage, float splashRadius)
    {
        this.sourceWeapon = weapon;
        this.throwDamage = throwDamage;
        this.splashDamage = splashDamage;
        this.splashRadius = splashRadius;

        var fps = FindAnyObjectByType<FpsController>();
        if (fps != null) playerTransform = fps.transform;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (hasHitEnemy) return;

        Transform enemyRoot = HitscanOrMeleeWeapon.GetEnemyRoot(collision.collider.gameObject);
        if (enemyRoot != null)
        {
            hasHitEnemy = true;
            HitscanOrMeleeWeapon.ApplyDamageToObject(collision.collider.gameObject, throwDamage);

            if (splashRadius > 0f && splashDamage > 0f)
            {
                var hitRoots = new HashSet<Transform> { enemyRoot };
                Collider[] nearby = Physics.OverlapSphere(transform.position, splashRadius, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < nearby.Length; i++)
                {
                    Transform root = HitscanOrMeleeWeapon.GetEnemyRoot(nearby[i].gameObject);
                    if (root == null || hitRoots.Contains(root)) continue;
                    hitRoots.Add(root);
                    HitscanOrMeleeWeapon.ApplyDamageToObject(nearby[i].gameObject, splashDamage);
                }
            }
        }
    }

    private void Update()
    {
        if (playerTransform == null)
        {
            var fps = FindAnyObjectByType<FpsController>();
            if (fps != null) playerTransform = fps.transform;
            if (playerTransform == null) return;
        }

        float dist = Vector3.Distance(transform.position, playerTransform.position);
        if (dist <= pickupRadius)
        {
            var kb = Keyboard.current;
            if (kb != null && kb[pickupKey].wasPressedThisFrame)
            {
                Collect();
            }
        }
    }

    private void Collect()
    {
        if (sourceWeapon != null)
        {
            sourceWeapon.gameObject.SetActive(true);
            sourceWeapon.StartThrowCooldownAfterPickup();
        }

        Destroy(gameObject);
    }
}