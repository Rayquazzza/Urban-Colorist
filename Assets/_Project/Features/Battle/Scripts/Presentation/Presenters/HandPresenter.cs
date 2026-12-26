using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class HandPresenter
{
    private readonly CardHandLayout _handLayout;
    private readonly CardSpriteDatabase _spriteDatabase;
    private readonly List<CardView> _cardViews = new();
    private readonly List<CardView> _pileOrder = new();

    // Réglages de la pile serrée pendant le drag
    private const float PileSpacingX = 16f;
    private const float PileArcY = 4f;
    private const float PileRotationPerCard = 3f;
    private const float PileFollowSmoothTime = 0.05f;

    public event Action<CardView> OnCardClicked;
    public event Action<CardView> OnCardDragStarted;
    public event Func<CardView, bool> OnCardDraggedUp;

    public HandPresenter(CardHandLayout handLayout, CardSpriteDatabase spriteDatabase)
    {
        _handLayout = handLayout;
        _spriteDatabase = spriteDatabase;
    }

    public void Refresh(IReadOnlyList<Card> hand)
    {
        foreach (CardView oldView in _cardViews)
            Unsubscribe(oldView);

        _pileOrder.Clear();
        _handLayout.Clear();
        _cardViews.Clear();

        foreach (Card card in hand)
            AddCardView(card);

        _handLayout.ArrangeCards(_cardViews);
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

        // On conserve l'ordre gauche -> droite de la main
        foreach (CardView view in _cardViews)
        {
            if (selectedSet.Contains(view.Data))
                _pileOrder.Add(view);
        }

        // On place les suiveuses derrière, puis le leader au-dessus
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
            AddCardView(card);

        _handLayout.ArrangeCards(_cardViews);
        RestoreVisualOrder();
    }

    public void RemoveCards(IReadOnlyList<Card> playedCards, bool rearrange = true)
    {
        _pileOrder.Clear();
        var playedSet = new HashSet<Card>(playedCards);

        for (int i = _cardViews.Count - 1; i >= 0; i--)
        {
            CardView view = _cardViews[i];
            if (!playedSet.Contains(view.Data)) continue;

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

    private void AddCardView(Card card)
    {
        Sprite sprite = _spriteDatabase.GetSprite(card);
        var cardView = new CardView(card, sprite);

        cardView.OnClicked += HandleCardClicked;
        cardView.OnDragStarted += HandleCardDragStarted;
        cardView.OnDragging += HandleCardDragging;
        cardView.OnDraggedUp += HandleCardDraggedUp;
        cardView.OnDragCanceled += HandleCardDragCanceled;

        _handLayout.Add(cardView);
        _cardViews.Add(cardView);
    }

    public void SetLocked(bool locked)
    {
        foreach (CardView view in _cardViews)
            view.SetLocked(locked);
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
        return OnCardDraggedUp != null && OnCardDraggedUp.Invoke(view);
    }

    private void HandleCardDragCanceled(CardView leader)
    {
        foreach (CardView view in _pileOrder)
            view.EndPileFollow();

        _pileOrder.Clear();
        RestoreVisualOrder();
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