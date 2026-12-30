using System;
using UnityEngine;

public abstract class BattlerBase : IBattler
{
    public int CurrentHealth { get; private set; }
    public int MaxHealth { get; private set; }
    public bool IsDead => CurrentHealth <= 0;

    public event Action<int, int> OnHealthChanged;
    public event Action<int> OnDamaged;
    public event Action OnDied;

    protected BattlerBase(int maxHealth)
    {
        MaxHealth = maxHealth;
        CurrentHealth = maxHealth;
    }

    public virtual bool TakeDamage(int damage)
    {
        if (IsDead || damage <= 0) return IsDead;

        CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
        OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
        OnDamaged?.Invoke(damage);

        if (IsDead)
            OnDied?.Invoke();

        return IsDead;
    }

    public virtual void Heal(int amount)
    {
        if (IsDead || amount <= 0) return;

        int newHealth = Mathf.Min(MaxHealth, CurrentHealth + amount);
        if (newHealth == CurrentHealth) return;

        CurrentHealth = newHealth;
        OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
    }
}
