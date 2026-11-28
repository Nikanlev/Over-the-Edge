using System;
using UnityEngine;

public class ExitPortal : MonoBehaviour
{
    [SerializeField] private bool oneShot = true;

    private bool triggered;
    private LevelGenerator generator;

    public event Action OnPortalEntered;

    public void Initialize(LevelGenerator ownerGenerator)
    {
        generator = ownerGenerator;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (oneShot && triggered) return;

        if (other.CompareTag("Player") || other.GetComponentInParent<FpsController>() != null)
        {
            triggered = true;
            OnPortalEntered?.Invoke();

            if (generator != null)
                generator.HandleExitPortalTriggered();
        }
    }
}