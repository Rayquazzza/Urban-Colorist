using System;
using System.Collections.Generic;
using Features.Battle;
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

    public float AttackInterval => _attackInterval > 0f ? _attackInterval : 20f;
    public float EnemyTimeRemaining => _enemyTimer;
    public float TimeReductionPerHand => _timeReductionPerHand;

    public float DrawInterval => _drawInterval;
    public float DrawTimeRemaining => _drawTimer;
    public int MaxAutoDrawHandSize => _maxAutoDrawHandSize;
    public int CurrentHandCount => _deck != null && _deck.Hand != null ? _deck.Hand.Count : 0;
    public bool IsHandFullForAutoDraw => _maxAutoDrawHandSize > 0 && CurrentHandCount >= _maxAutoDrawHandSize;

    private readonly DeckManager _deck;
    private readonly PokerHandDatabase _handDatabase;
    private readonly IReadOnlyList<EnemyPatternEntry> _enemyPatterns;
    private float _attackInterval;
    private readonly PokerHandEvaluator _handEvaluator = new();
    private readonly int _minHandSize;
    private readonly float _drawInterval;
    private readonly int _maxAutoDrawHandSize;

    private float _enemyTimer;
    private float _drawTimer;
    private bool _wasDrawFull;
    private int _lastReportedHandCount = -1;
    private int _currentPatternIndex;
    private float _timeReductionPerHand;

    public event Action<BattleState> OnStateChanged;
    public event Action<float, float> OnEnemyTimerChanged;
    public event Action<float, float, int, int, bool> OnDrawTimerChanged;
    public event Action<CombatActionRequest> OnActionRequested;
    public event Action<PokerComboType, int> OnPlayerHandPlayed;
    public event Action<int> OnCardsDrawn;
    public event Action<IReadOnlyList<Card>> OnAutoCardsDrawn;

    public BattleManager(
        IBattler player,
        IBattler ai,
        DeckManager deck,
        PokerHandDatabase handDatabase,
        float attackInterval,
        IReadOnlyList<EnemyPatternEntry> enemyPatterns,
        int minHandSize = 8,
        float timeReductionPerHand = 5f,
        float drawInterval = 10f,
        int maxAutoDrawHandSize = 10)
    {
        Player = player;
        Ai = ai;
        _deck = deck;
        _handDatabase = handDatabase;
        _attackInterval = attackInterval;
        _enemyPatterns = enemyPatterns ?? Array.Empty<EnemyPatternEntry>();
        _minHandSize = minHandSize;
        _timeReductionPerHand = timeReductionPerHand;
        _drawInterval = Mathf.Max(0f, drawInterval);
        _maxAutoDrawHandSize = Mathf.Max(0, maxAutoDrawHandSize);

        _enemyTimer = AttackInterval;
        _drawTimer = _drawInterval;
    }

    public void Tick(float deltaTime)
    {
        AdvanceEnemyTimer(deltaTime);
        AdvanceDrawTimer(deltaTime);
    }

    public void RefreshDrawTimerDisplay()
    {
        if (_drawInterval <= 0f || _maxAutoDrawHandSize <= 0)
            return;

        int handCount = CurrentHandCount;
        bool isFull = handCount >= _maxAutoDrawHandSize;
        _wasDrawFull = isFull;
        EmitDrawTimerChanged(handCount, isFull);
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

        OnPlayerHandPlayed?.Invoke(combo, damage);

        OnActionRequested?.Invoke(new CombatActionRequest(
            this, Player, Ai, damage, schematic, isPlayerAction: true, playedCards: cardList));

        if (State == BattleState.Fighting)
            AdvanceEnemyTimer(_timeReductionPerHand);

        if (State == BattleState.Fighting)
        {
            drawnCards = _deck.DrawUpTo(_minHandSize);
            if (drawnCards.Count > 0)
                OnCardsDrawn?.Invoke(drawnCards.Count);

            // Met immédiatement à jour l'état du compteur (ex. passage de 10 à 9 cartes)
            AdvanceDrawTimer(0f);
        }

        return true;
    }

    private void AdvanceDrawTimer(float deltaTime)
    {
        if (State != BattleState.Fighting || _drawInterval <= 0f || _maxAutoDrawHandSize <= 0)
            return;

        int handCount = CurrentHandCount;
        if (handCount >= _maxAutoDrawHandSize)
        {
            _drawTimer = _drawInterval;
            if (!_wasDrawFull || _lastReportedHandCount != handCount)
            {
                _wasDrawFull = true;
                EmitDrawTimerChanged(handCount, isFull: true);
            }
            return;
        }

        _wasDrawFull = false;

        if (deltaTime > 0f)
            _drawTimer -= deltaTime;

        while (_drawTimer <= 0f)
        {
            handCount = CurrentHandCount;
            if (handCount >= _maxAutoDrawHandSize)
            {
                _drawTimer = _drawInterval;
                _wasDrawFull = true;
                EmitDrawTimerChanged(handCount, isFull: true);
                return;
            }

            List<Card> drawn = _deck.DrawUpTo(handCount + 1);
            if (drawn == null || drawn.Count == 0)
            {
                // Pioche et défausse épuisées : on réarme sans boucler à l'infini
                _drawTimer = _drawInterval;
                break;
            }

            OnAutoCardsDrawn?.Invoke(drawn);
            OnCardsDrawn?.Invoke(drawn.Count);

            handCount = CurrentHandCount;
            if (handCount >= _maxAutoDrawHandSize)
            {
                _drawTimer = _drawInterval;
                _wasDrawFull = true;
                EmitDrawTimerChanged(handCount, isFull: true);
                return;
            }

            _drawTimer += _drawInterval;
        }

        EmitDrawTimerChanged(CurrentHandCount, isFull: false);
    }

    private void EmitDrawTimerChanged(int handCount, bool isFull)
    {
        _lastReportedHandCount = handCount;
        OnDrawTimerChanged?.Invoke(Mathf.Max(0f, _drawTimer), _drawInterval, handCount, _maxAutoDrawHandSize, isFull);
    }

    private void AdvanceEnemyTimer(float amount)
    {
        if (State != BattleState.Fighting || amount <= 0f)
            return;

        _enemyTimer -= amount;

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
        if (_enemyPatterns == null || _enemyPatterns.Count == 0)
        {
            Debug.LogWarning("[BattleManager] Aucun pattern configuré dans LevelData.Enemy.Patterns.");
            return;
        }

        int safeIndex = ((_currentPatternIndex % _enemyPatterns.Count) + _enemyPatterns.Count) % _enemyPatterns.Count;
        EnemyPatternEntry pattern = _enemyPatterns[safeIndex];
        _currentPatternIndex = (safeIndex + 1) % _enemyPatterns.Count;

        if (pattern == null)
            return;

        OnActionRequested?.Invoke(new CombatActionRequest(
            this, Ai, Player, pattern.Damage, pattern.Schematic, isPlayerAction: false));
    }

    public void AdjustEnemyHealth(int delta)
    {
        if (State != BattleState.Fighting || Ai == null || delta == 0)
            return;

        if (delta < 0)
            ApplyDamage(Ai, -delta);
        else if (Ai is BattlerBase battler)
            battler.Heal(delta);
    }

    public void SetAttackInterval(float seconds)
    {
        _attackInterval = Mathf.Max(0.5f, seconds);
        _enemyTimer = Mathf.Clamp(_enemyTimer, 0f, _attackInterval);
        OnEnemyTimerChanged?.Invoke(_enemyTimer, AttackInterval);
    }

    public void SetTimeReductionPerHand(float seconds)
    {
        _timeReductionPerHand = Mathf.Max(0f, seconds);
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