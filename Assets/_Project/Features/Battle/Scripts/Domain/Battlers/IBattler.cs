using System;

public interface IBattler
{
    int CurrentHealth { get; }
    int MaxHealth { get; }
    bool IsDead { get; }

    event Action<int, int> OnHealthChanged;
    event Action<int> OnDamaged;
    event Action OnDied;

    bool TakeDamage(int damage); 
}