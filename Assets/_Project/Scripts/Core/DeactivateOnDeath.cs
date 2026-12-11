using UnityEngine;

public class DeactivateOnDeath : MonoBehaviour
{
    private Health health;

    private void Awake()
    {
        health = GetComponent<Health>();
        if (health == null)
        {
            Debug.LogError("DeactivateOnDeath precisa de um componente Health.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        if (health != null)
        {
            health.OnDeath.AddListener(Deactivate);
        }
    }

    private void OnDisable()
    {
        if (health != null)
        {
            health.OnDeath.RemoveListener(Deactivate);
        }
    }

    private void Deactivate()
    {
        SentinelHealDrop healDrop = GetComponent<SentinelHealDrop>();
        if (healDrop != null)
        {
            healDrop.DropNow();
        }

        gameObject.SetActive(false);
    }
}
