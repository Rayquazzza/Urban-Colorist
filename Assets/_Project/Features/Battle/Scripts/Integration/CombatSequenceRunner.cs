using Features.Battle;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;

public sealed class CombatSequenceRunner : IDisposable
{
    private readonly BattleManager _battleManager;
    private readonly PlayableDirector _director;
    private readonly TimelineSignalBridge _signalBridge;
    private readonly GameObject _playerObject;
    private readonly GameObject _enemyObject;
    private readonly GraffitiVFXPresenter _graffitiPresenter;

    private readonly Queue<CombatActionRequest> _queue = new();
    private Schematic _activeTree;

    public bool IsBusy => _activeTree != null || _queue.Count > 0;

    public CombatSequenceRunner(
        BattleManager battleManager,
        PlayableDirector director,
        TimelineSignalBridge signalBridge,
        GameObject playerObject,
        GameObject enemyObject,
        GraffitiVFXPresenter graffitiPresenter = null)
    {
        _battleManager = battleManager;
        _director = director;
        _signalBridge = signalBridge;
        _playerObject = playerObject;
        _enemyObject = enemyObject;
        _graffitiPresenter = graffitiPresenter;

        _battleManager.OnActionRequested += Enqueue;
    }

    public void Enqueue(CombatActionRequest request)
    {
        if (request == null) return;

        _queue.Enqueue(request);

        if (_activeTree == null)
            TryStartNext();
    }

    public void Tick()
    {
        if (_activeTree == null) return;

        Node.State state = _activeTree.Update();
        if (state == Node.State.Success || state == Node.State.Failure)
        {
            CleanupActiveTree();
            TryStartNext();
        }
    }

    private void TryStartNext()
    {
        while (_queue.Count > 0)
        {
            CombatActionRequest next = _queue.Dequeue();
            if (!CanExecute(next))
                continue;

            // Fallback instantané si aucun Schematic n'est encore assigné
            if (next.Schematic == null)
            {
                next.BattleManager.ApplyDamage(next.Target, next.Damage);
                continue;
            }

            StartSchematic(next);
            return;
        }
    }

    private void StartSchematic(CombatActionRequest request)
    {
        _activeTree = request.Schematic.Clone();

        BlackBoard bb = _activeTree.blackBoard;

        bb.SetValue(CombatBlackboardKeys.BattleManager, request.BattleManager);
        bb.SetValue(CombatBlackboardKeys.Caster, request.Caster);
        bb.SetValue(CombatBlackboardKeys.Target, request.Target);
        bb.SetValue(CombatBlackboardKeys.CasterObject, request.IsPlayerAction ? _playerObject : _enemyObject);
        bb.SetValue(CombatBlackboardKeys.TargetObject, request.IsPlayerAction ? _enemyObject : _playerObject);
        bb.SetValue(CombatBlackboardKeys.Damage, request.Damage);
        bb.SetValue(CombatBlackboardKeys.IsPlayerAction, request.IsPlayerAction);
        bb.SetValue(CombatBlackboardKeys.PlayedCards, request.PlayedCards);

        if (_graffitiPresenter != null)
            bb.SetValue(CombatBlackboardKeys.GraffitiPresenter, _graffitiPresenter);

        if (_director != null)
            bb.SetValue(CombatBlackboardKeys.Director, _director);

        _signalBridge?.Setup(bb);
    }

    private void CleanupActiveTree()
    {
        _signalBridge?.Setup(null);

        if (_director != null && _director.state == PlayState.Playing)
            _director.Stop();

        if (_activeTree != null)
        {
            foreach (Node node in _activeTree.nodes)
            {
                if (node != null)
                    UnityEngine.Object.Destroy(node);
            }

            UnityEngine.Object.Destroy(_activeTree);
            _activeTree = null;
        }
    }

    private static bool CanExecute(CombatActionRequest request)
    {
        return request.BattleManager.State == BattleState.Fighting
            && !request.Caster.IsDead
            && !request.Target.IsDead;
    }

    public void Dispose()
    {
        if (_battleManager != null)
            _battleManager.OnActionRequested -= Enqueue;

        _queue.Clear();
        CleanupActiveTree();
    }
}