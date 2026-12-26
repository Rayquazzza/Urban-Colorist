using System;

public sealed class BattlerHud : IDisposable
{
    private readonly IBattler _battler;
    private readonly HealthBar _healthBar;

    public BattlerHud(IBattler battler, HealthBar healthBar)
    {
        _battler = battler;
        _healthBar = healthBar;

        _battler.OnHealthChanged += UpdateHealth;
        UpdateHealth(_battler.CurrentHealth, _battler.MaxHealth); 
    }

    private void UpdateHealth(int current, int max)
    {
        _healthBar?.SetHealth(current, max);
    }

    public void Dispose()
    {
        if (_battler != null)
            _battler.OnHealthChanged -= UpdateHealth;
    }
}