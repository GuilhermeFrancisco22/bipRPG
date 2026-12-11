using UnityEngine;

public class PlayerFallDeath : MonoBehaviour
{
    [Header("Queda")]
    public float deathHeight = -1f;

    [Header("Referências")]
    public Health health;

    private void Awake()
    {
        if (health == null)
        {
            health = GetComponent<Health>();
        }

        if (health == null)
        {
            health = GetComponentInChildren<Health>(true);
        }

        if (health == null)
        {
            Debug.LogError("PlayerFallDeath precisa do componente Health do Bip.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        if (health != null && health.Current > 0 && transform.position.y <= deathHeight)
        {
            health.Kill();
        }
    }
}
