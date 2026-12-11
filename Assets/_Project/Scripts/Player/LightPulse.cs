using UnityEngine;

public class LightPulse : MonoBehaviour
{
    [Header("Pulso de Luz")]
    [Min(1)] public int damage = 15;
    [Min(0.1f)] public float lifetime = 3f;

    private bool consumed;

    private void OnEnable()
    {
        consumed = false;
        lifetime = Mathf.Max(0.1f, lifetime);
        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (consumed || other.isTrigger || IsPlayer(other))
        {
            return;
        }

        consumed = true;

        IStunnable stunnable = other.GetComponentInParent<IStunnable>();
        if (stunnable != null)
        {
            stunnable.TryStun();
        }

        Health health = other.GetComponentInParent<Health>();
        if (health != null)
        {
            GuardAI guard = health.GetComponent<GuardAI>();
            if (guard != null)
            {
                guard.TakePlayerHit();
            }
            else
            {
                SentinelAI sentinel = health.GetComponent<SentinelAI>();
                if (sentinel != null)
                {
                    sentinel.TakePlayerHit();
                }
                else
                {
                    health.TakeDamage(damage);
                }
            }
        }

        Destroy(gameObject);
    }

    private static bool IsPlayer(Collider other)
    {
        if (other.GetComponentInParent<TrainingDummy>() != null)
        {
            return false;
        }

        return other.CompareTag("Player") || other.transform.root.CompareTag("Player");
    }
}
