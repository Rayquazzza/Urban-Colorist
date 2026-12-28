using System;
using UnityEngine;

public sealed class BattlerAnimationPresenter : IDisposable
{
    private static readonly int HitStateHash = Animator.StringToHash("Hit");
    private static readonly int DieTriggerHash = Animator.StringToHash("Die");

    private readonly IBattler _battler;
    private readonly Animator _animator;

    public BattlerAnimationPresenter(IBattler battler, Animator animator)
    {
        _battler = battler;
        _animator = animator;

        _battler.OnDamaged += HandleDamaged;
        _battler.OnDied += HandleDied;
    }

    private void HandleDamaged(int amount)
    {
        if (amount <= 0 || _battler.IsDead || _animator == null) return;

        // CrossFade/Play redémarre proprement l'anim si plusieurs hits s'enchaînent vite
        // (contrairement à SetTrigger qui peut rester "armé" ou être ignoré).
        _animator.CrossFadeInFixedTime(HitStateHash, 0.05f, 0, 0f);
    }

    private void HandleDied()
    {
        if (_animator == null) return;
        _animator.SetTrigger(DieTriggerHash);
    }

    public void Dispose()
    {
        _battler.OnDamaged -= HandleDamaged;
        _battler.OnDied -= HandleDied;
    }
}