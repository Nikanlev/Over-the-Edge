using UnityEngine;

public class BulletTracer : MonoBehaviour
{
    [SerializeField] private float speed = 120f;
    [SerializeField] private float maxLifeTime = 0.35f;

    private Vector3 targetPoint;
    private bool hasTarget;

    public void Initialize(Vector3 endPoint)
    {
        targetPoint = endPoint;
        hasTarget = true;
        transform.LookAt(targetPoint);
        Destroy(gameObject, maxLifeTime);
    }

    private void Update()
    {
        if (!hasTarget)
        {
            transform.position += transform.forward * (speed * Time.deltaTime);
            return;
        }

        transform.position = Vector3.MoveTowards(transform.position, targetPoint, speed * Time.deltaTime);
        if (Vector3.Distance(transform.position, targetPoint) <= 0.05f)
            Destroy(gameObject);
    }
}