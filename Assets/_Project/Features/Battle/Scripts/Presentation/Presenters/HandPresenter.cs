using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class HandPresenter : IDisposable
{
    private sealed class DealEntry
    {
        public CardView View;
        public float Elapsed;
    }

    private readonly CardHandLayout _handLayout;
    private readonly CardSpriteDatabase _spriteDatabase;
    private readonly List<CardView> _cardViews = new();
    private readonly List<CardView> _pileOrder = new();

    private readonly Queue<CardView> _pendingDeals = new();
    private readonly List<DealEntry> _activeDeals = new();

    private IVisualElementScheduledItem _dealScheduler;
    private float _dealSpawnTimer;
    private bool _isHandLocked;

    // Réglages de la pile serrée pendant le drag
    private const float PileSpacingX = 16f;
    private const float PileArcY = 4f;
    private const float PileRotationPerCard = 3f;
    private const float PileFollowSmoothTime = 0.05f;

    // Réglages de la séquence de distribution (mets X en négatif pour arriver par la gauche)
    private const float DealInterval = 0.09f;
    private const float DealDuration = 0.24f;
    private const float MaxFrameDeltaTime = 0.05f;
    private const float DealStartRotationOffset = 12f;
    private static readonly Vector2 DealStartOffset = new(700f, -40f);

    public event Action<CardView> OnCardClicked;
    public event Action<CardView> OnCardDragStarted;
    public event Func<CardView, bool> OnCardDraggedUp;
    public event Action<CardView> OnCardDragEnded;
    public event Action<CardView> OnCardDealt;

    public HandPresenter(CardHandLayout handLayout, CardSpriteDatabase spriteDatabase)
    {
        _handLayout = handLayout;
        _spriteDatabase = spriteDatabase;
    }

    public void Dispose()
    {
        CancelDealSequence();

        foreach (CardView view in _cardViews)
            Unsubscribe(view);

        _pileOrder.Clear();
        _cardViews.Clear();
    }

    public void Refresh(IReadOnlyList<Card> hand)
    {
        CancelDealSequence();

        foreach (CardView oldView in _cardViews)
            Unsubscribe(oldView);

        _pileOrder.Clear();
        _handLayout.Clear();
        _cardViews.Clear();

        if (hand == null || hand.Count == 0)
            return;

        foreach (Card card in hand)
        {
            CardView view = AddCardView(card);
            EnqueueDeal(view);
        }

        _handLayout.ArrangeCards(_cardViews);
        RestoreVisualOrder();
        StartDealSchedulerIfNeeded();
    }

    public void SyncSelection(IReadOnlyList<Card> selectedCards)
    {
        HashSet<Card> selectedSet = new HashSet<Card>(selectedCards);
        foreach (CardView view in _cardViews)
            view.SetSelected(selectedSet.Contains(view.Data));
    }

    public void BeginPileDrag(CardView leader, IReadOnlyList<Card> selectedCards)
    {
        _pileOrder.Clear();
        var selectedSet = new HashSet<Card>(selectedCards);

        foreach (CardView view in _cardViews)
        {
            if (selectedSet.Contains(view.Data))
                _pileOrder.Add(view);
        }

        foreach (CardView view in _pileOrder)
        {
            if (view == leader) continue;
            view.BeginPileFollow();
            view.BringToFront();
        }

        leader.BringToFront();
    }

    public void AddCards(IReadOnlyList<Card> newCards)
    {
        if (newCards == null || newCards.Count == 0) return;

        foreach (Card card in newCards)
        {
            CardView view = AddCardView(card);
            EnqueueDeal(view);
        }

        _handLayout.ArrangeCards(_cardViews);
        RestoreVisualOrder();
        StartDealSchedulerIfNeeded();
    }

    public void RemoveCards(IReadOnlyList<Card> playedCards, bool rearrange = true)
    {
        _pileOrder.Clear();
        var playedSet = new HashSet<Card>(playedCards);

        for (int i = _cardViews.Count - 1; i >= 0; i--)
        {
            CardView view = _cardViews[i];
            if (!playedSet.Contains(view.Data)) continue;

            RemoveActiveDeal(view);
            Unsubscribe(view);
            _handLayout.Remove(view);
            _cardViews.RemoveAt(i);
        }

        if (rearrange)
        {
            _handLayout.ArrangeCards(_cardViews);
            RestoreVisualOrder();
        }
    }

    public void SetLocked(bool locked)
    {
        _isHandLocked = locked;
        foreach (CardView view in _cardViews)
            view.SetLocked(locked);
    }

    // ───────────── Séquence de distribution ─────────────

    private void EnqueueDeal(CardView view)
    {
        if (view == null)
            return;

        view.PrepareForDeal();
        _pendingDeals.Enqueue(view);
    }

    private void StartDealSchedulerIfNeeded()
    {
        if (_dealScheduler != null || _handLayout == null)
            return;

        if (_pendingDeals.Count == 0 && _activeDeals.Count == 0)
            return;

        _dealScheduler = _handLayout.schedule.Execute(TickDealSequence).Every(0);
    }

    private void TickDealSequence()
    {
        if (_handLayout == null || _handLayout.panel == null)
        {
            CancelDealSequence();
            return;
        }

        float dt = Mathf.Min(Time.deltaTime, MaxFrameDeltaTime);
        if (dt <= 0f)
            return;

        _dealSpawnTimer = Mathf.Max(0f, _dealSpawnTimer - dt);

        if (_dealSpawnTimer <= 0f)
        {
            while (_pendingDeals.Count > 0)
            {
                CardView next = _pendingDeals.Dequeue();
                if (!_cardViews.Contains(next))
                    continue;

                StartCardDeal(next);
                _dealSpawnTimer = DealInterval;
                break;
            }
        }

        for (int i = _activeDeals.Count - 1; i >= 0; i--)
        {
            DealEntry anim = _activeDeals[i];
            anim.Elapsed += dt;

            float progress = Mathf.Clamp01(anim.Elapsed / DealDuration);
            anim.View.UpdateDeal(DealStartOffset, DealStartRotationOffset, progress);

            if (progress >= 1f)
            {
                anim.View.EndDeal();
                _activeDeals.RemoveAt(i);
            }
        }

        if (_pendingDeals.Count == 0 && _activeDeals.Count == 0)
            StopDealScheduler();
    }

    private void StartCardDeal(CardView view)
    {
        view.BeginDeal(DealStartOffset, DealStartRotationOffset);
        _activeDeals.Add(new DealEntry { View = view, Elapsed = 0f });
        OnCardDealt?.Invoke(view);
    }

    private void RemoveActiveDeal(CardView view)
    {
        for (int i = _activeDeals.Count - 1; i >= 0; i--)
        {
            if (_activeDeals[i].View == view)
                _activeDeals.RemoveAt(i);
        }
    }

    private void CancelDealSequence()
    {
        StopDealScheduler();
        _pendingDeals.Clear();
        _activeDeals.Clear();
    }

    private void StopDealScheduler()
    {
        _dealScheduler?.Pause();
        _dealScheduler = null;
        _dealSpawnTimer = 0f;
    }

    // ───────────── Gestion des CardView ─────────────

    private CardView AddCardView(Card card)
    {
        Sprite sprite = _spriteDatabase.GetSprite(card);
        var cardView = new CardView(card, sprite);

        if (_isHandLocked)
            cardView.SetLocked(true);

        cardView.OnClicked += HandleCardClicked;
        cardView.OnDragStarted += HandleCardDragStarted;
        cardView.OnDragging += HandleCardDragging;
        cardView.OnDraggedUp += HandleCardDraggedUp;
        cardView.OnDragCanceled += HandleCardDragCanceled;

        _handLayout.Add(cardView);
        _cardViews.Add(cardView);
        return cardView;
    }

    private void HandleCardClicked(CardView view) => OnCardClicked?.Invoke(view);

    private void HandleCardDragStarted(CardView leader) => OnCardDragStarted?.Invoke(leader);

    private void HandleCardDragging(CardView leader, Vector2 leaderPos)
    {
        if (_pileOrder.Count <= 1) return;

        int leaderIndex = _pileOrder.IndexOf(leader);
        if (leaderIndex < 0) return;

        for (int i = 0; i < _pileOrder.Count; i++)
        {
            CardView view = _pileOrder[i];
            if (view == leader) continue;

            int diff = i - leaderIndex;
            Vector2 targetPos = leaderPos + new Vector2(diff * PileSpacingX, Mathf.Abs(diff) * PileArcY);
            float targetRot = diff * PileRotationPerCard;

            view.UpdatePileFollow(targetPos, targetRot, PileFollowSmoothTime);
        }
    }

    private bool HandleCardDraggedUp(CardView view)
    {
        bool accepted = OnCardDraggedUp != null && OnCardDraggedUp.Invoke(view);
        OnCardDragEnded?.Invoke(view);
        return accepted;
    }

    private void HandleCardDragCanceled(CardView leader)
    {
        foreach (CardView view in _pileOrder)
            view.EndPileFollow();

        _pileOrder.Clear();
        RestoreVisualOrder();
        OnCardDragEnded?.Invoke(leader);
    }

    private void RestoreVisualOrder()
    {
        foreach (CardView view in _cardViews)
            view.BringToFront();
    }

    private void Unsubscribe(CardView view)
    {
        view.OnClicked -= HandleCardClicked;
        view.OnDragStarted -= HandleCardDragStarted;
        view.OnDragging -= HandleCardDragging;
        view.OnDraggedUp -= HandleCardDraggedUp;
        view.OnDragCanceled -= HandleCardDragCanceled;
    }
}