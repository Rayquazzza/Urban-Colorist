using System;

public sealed class EnemyTimerHud : IDisposable
{
    private readonly BattleManager _battleManager;
    private readonly TimerBar _timerBar;

    public EnemyTimerHud(BattleManager battleManager, TimerBar timerBar)
    {
        _battleManager = battleManager;
        _timerBar = timerBar;

        _battleManager.OnEnemyTimerChanged += UpdateTimer;
        UpdateTimer(_battleManager.EnemyTimeRemaining, _battleManager.AttackInterval);
    }

    private void UpdateTimer(float remaining, float total)
    {
        _timerBar?.SetTime(remaining, total);
    }

    public void Dispose()
    {
        if (_battleManager != null)
            _battleManager.OnEnemyTimerChanged -= UpdateTimer;
    }
}