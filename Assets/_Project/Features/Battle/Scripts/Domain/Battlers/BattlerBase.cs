using System;
using UnityEngine;

public abstract class BattlerBase : IBattler
{
    public int CurrentHealth { get; private set; }
    public int MaxHealth { get; private set; }
    public bool IsDead => CurrentHealth <= 0;

    public event Action<int, int> OnHealthChanged;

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

        return IsDead;
    }
}
