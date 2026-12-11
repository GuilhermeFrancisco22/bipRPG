using UnityEngine;

public class SentinelHealOrb : MonoBehaviour
{
    [Min(1)] public int healAmount = 25;

    private bool consumed;

    private void Update()
    {
        transform.Rotate(Vector3.up, 90f * Time.deltaTime, Space.World);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (consumed || other.isTrigger || other.GetComponentInParent<TrainingDummy>() != null)
        {
            return;
        }

        Transform player = FindPlayerRoot(other.transform);
        if (player == null)
        {
            return;
        }

        Health health = player.GetComponent<Health>();
        if (health == null)
        {
            health = player.GetComponentInChildren<Health>(true);
        }

        if (health == null)
        {
            Debug.LogError("A esfera de cura encontrou o Bip, mas não encontrou Health.", other);
            return;
        }

        if (health.Current >= health.maxHealth)
        {
            return;
        }

        consumed = true;
        health.Heal(Mathf.Max(1, healAmount));
        Destroy(gameObject);
    }

    private static Transform FindPlayerRoot(Transform candidate)
    {
        while (candidate != null)
        {
            if (candidate.CompareTag("Player"))
            {
                return candidate;
            }

            candidate = candidate.parent;
        }

        return null;
    }
}
