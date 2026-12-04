using UnityEngine;
using UnityEngine.Events;

public class Health : MonoBehaviour
{
    [Header("Vida")]
    [Min(1)] public int maxHealth = 100;
    public bool invulnerable;

    [Header("Eventos")]
    public UnityEvent<int, int> OnChanged = new UnityEvent<int, int>();
    public UnityEvent OnDeath = new UnityEvent();

    public int Current { get; private set; }

    private void Awake()
    {
        maxHealth = Mathf.Max(1, maxHealth);
        Current = maxHealth;
        OnChanged?.Invoke(Current, maxHealth);
    }

    public void TakeDamage(int amount)
    {
        if (invulnerable || Current <= 0 || amount <= 0)
        {
            return;
        }

        Current = amount >= Current ? 0 : Current - amount;
        OnChanged?.Invoke(Current, maxHealth);

        if (Current == 0)
        {
            OnDeath?.Invoke();
        }
    }

    public void Heal(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        int missingHealth = maxHealth - Current;
        if (missingHealth <= 0)
        {
            return;
        }

        Current += Mathf.Min(amount, missingHealth);
        OnChanged?.Invoke(Current, maxHealth);
    }
}
