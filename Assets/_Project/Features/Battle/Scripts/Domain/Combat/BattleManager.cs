using System;
using System.Collections.Generic;
using UnityEngine;

public enum BattleState
{
    Fighting,
    Victory,
    Defeat
}

public sealed class BattleManager
{
    public IBattler Player { get; }
    public IBattler Ai { get; }
    public BattleState State { get; private set; } = BattleState.Fighting;

    public float AttackInterval =>
        _enemyPatternDatabase != null && _enemyPatternDatabase.attackInterval > 0f
            ? _enemyPatternDatabase.attackInterval
            : 20f;

    public float EnemyTimeRemaining => _enemyTimer;

    private readonly DeckManager _deck;
    private readonly PokerHandDatabase _handDatabase;
    private readonly EnemyPatternDatabase _enemyPatternDatabase;
    private readonly PokerHandEvaluator _handEvaluator = new();
    private readonly int _minHandSize;

    private float _enemyTimer;
    private int _currentPatternIndex;
    private readonly float _timeReductionPerHand;

    public event Action<BattleState> OnStateChanged;
    public event Action<float, float> OnEnemyTimerChanged; // (remaining, max)
    public event Action<CombatActionRequest> OnActionRequested;

    public BattleManager(
    IBattler player,
    IBattler ai,
    DeckManager deck,
    PokerHandDatabase handDatabase,
    EnemyPatternDatabase enemyPatternDatabase,
    int minHandSize = 8,
    float timeReductionPerHand = 5f)
    {
        Player = player;
        Ai = ai;
        _deck = deck;
        _handDatabase = handDatabase;
        _enemyPatternDatabase = enemyPatternDatabase;
        _minHandSize = minHandSize;
        _timeReductionPerHand = timeReductionPerHand;

        _enemyTimer = AttackInterval;
    }

    public void Tick(float deltaTime)
    {
        AdvanceEnemyTimer(deltaTime);
    }

    public bool PlayCards(IReadOnlyList<Card> cards, out List<Card> drawnCards)
    {
        drawnCards = new List<Card>();

        if (State != BattleState.Fighting || cards == null || cards.Count == 0)
            return false;

        var cardList = new List<Card>(cards);
        PokerComboType combo = _handEvaluator.Evaluate(cardList);
        if (combo == PokerComboType.Invalid)
            return false;

        PokerHandDatabase.PokerHandEntry entry = _handDatabase.GetEntry(combo);
        int damage = entry != null ? entry.baseDamage : 0;
        Schematic schematic = entry != null ? entry.schematic : null;

        _deck.DiscardPlayedCards(cardList);

        OnActionRequested?.Invoke(new CombatActionRequest(
            this, Player, Ai, damage, schematic, isPlayerAction: true));

        if (State == BattleState.Fighting)
            AdvanceEnemyTimer(_timeReductionPerHand);

        if (State == BattleState.Fighting)
            drawnCards = _deck.DrawUpTo(_minHandSize);

        return true;
    }

    private void AdvanceEnemyTimer(float amount)
    {
        if (State != BattleState.Fighting || amount <= 0f)
            return;

        _enemyTimer -= amount;

        // Le while gère aussi le cas où la réduction dépasserait tout un cycle
        while (_enemyTimer <= 0f)
        {
            ExecuteNextEnemyPattern();

            if (State != BattleState.Fighting)
            {
                OnEnemyTimerChanged?.Invoke(0f, AttackInterval);
                return;
            }

            _enemyTimer += AttackInterval;
        }

        OnEnemyTimerChanged?.Invoke(_enemyTimer, AttackInterval);
    }


    private void ExecuteNextEnemyPattern()
    {
        if (_enemyPatternDatabase == null || _enemyPatternDatabase.patterns.Count == 0)
        {
            Debug.LogWarning("BattleManager : aucun pattern configuré dans EnemyPatternDatabase.");
            return;
        }

        EnemyPatternDatabase.EnemyPatternEntry pattern = _enemyPatternDatabase.GetPattern(_currentPatternIndex);
        _currentPatternIndex = (_currentPatternIndex + 1) % _enemyPatternDatabase.patterns.Count;

        OnActionRequested?.Invoke(new CombatActionRequest(
            this, Ai, Player, pattern.damage, pattern.schematic, isPlayerAction: false));
    }

    public void ApplyDamage(IBattler target, int damage)
    {
        if (State != BattleState.Fighting || target == null || damage <= 0)
            return;

        bool died = target.TakeDamage(damage);
        if (!died) return;

        if (target == Ai)
            SetState(BattleState.Victory);
        else if (target == Player)
            SetState(BattleState.Defeat);
    }

    private void SetState(BattleState newState)
    {
        State = newState;
        OnStateChanged?.Invoke(newState);
    }
}