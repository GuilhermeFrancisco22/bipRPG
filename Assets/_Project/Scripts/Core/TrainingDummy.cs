using UnityEngine;

public class TrainingDummy : MonoBehaviour
{
    private Health health;

    private void Awake()
    {
        health = GetComponent<Health>();
        if (health == null)
        {
            Debug.LogError("TrainingDummy precisa de um componente Health.", this);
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
        gameObject.SetActive(false);
    }
}
