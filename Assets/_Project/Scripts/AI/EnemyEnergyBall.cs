using UnityEngine;

public class EnemyEnergyBall : MonoBehaviour
{
    [Header("Projétil")]
    public GameObject owner;
    [Min(1)] public int damage = 12;
    [Min(0.1f)] public float lifetime = 3f;

    private bool consumed;

    private void Start()
    {
        Destroy(gameObject, Mathf.Max(0.1f, lifetime));
    }

    private void OnTriggerEnter(Collider other)
    {
        if (consumed || other.isTrigger || IsOwner(other) || IsEnemy(other))
        {
            return;
        }

        consumed = true;
        if (IsPlayer(other))
        {
            Health health = other.GetComponentInParent<Health>();
            if (health != null)
            {
                health.TakeDamage(damage);
            }
            else
            {
                Debug.LogError("A bola de energia atingiu o Bip, mas não encontrou Health.", other);
            }
        }

        Destroy(gameObject);
    }

    private bool IsOwner(Collider other)
    {
        if (owner == null)
        {
            return false;
        }

        return other.transform == owner.transform ||
               other.transform.IsChildOf(owner.transform) ||
               owner.transform.IsChildOf(other.transform);
    }

    private static bool IsEnemy(Collider other)
    {
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        if (enemyLayer >= 0 && other.gameObject.layer == enemyLayer)
        {
            return true;
        }

        Transform current = other.transform;
        while (current != null)
        {
            if ((enemyLayer >= 0 && current.gameObject.layer == enemyLayer) ||
                current.CompareTag("Enemy") ||
                current.GetComponent<EnemyEnergyShooter>() != null ||
                current.GetComponent<SentinelAI>() != null ||
                current.GetComponent<GuardAI>() != null)
            {
                return true;
            }

            current = current.parent;
        }

        return false;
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
