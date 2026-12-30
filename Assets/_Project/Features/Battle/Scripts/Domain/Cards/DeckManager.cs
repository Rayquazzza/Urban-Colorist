using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class DeckManager
{
    private readonly List<Card> _drawPile = new();
    private readonly List<Card> _discardPile = new();
    private readonly List<Card> _hand = new();

    public IReadOnlyList<Card> Hand => _hand;

    public DeckManager(IEnumerable<Card> cards)
    {
        _drawPile.AddRange(cards);
        _discardPile.Clear();
        _hand.Clear();

        Shuffle();
    }

    public static DeckManager CreateStandard52Deck()
    {
        List<Card> cards = new List<Card>(52);

        foreach (Suit suit in Enum.GetValues(typeof(Suit)))
        {
            foreach (Rank rank in Enum.GetValues(typeof(Rank)))
            {
                cards.Add(new Card(suit, rank)); 
            }
        }

        return new DeckManager(cards);
    }


    public List<Card> DrawCards(int count)
    {
        for (int i = 0; i < count; i++)
        {
            if (_drawPile.Count == 0)
                RecycleDiscardIntoDrawPile();

            if (_drawPile.Count == 0)
                break;

            Card drawn = _drawPile[0];
            _drawPile.RemoveAt(0);
            _hand.Add(drawn);
        }

        return _hand;
    }

    public List<Card> DrawUpTo(int minHandSize)
    {
        int needed = minHandSize - _hand.Count;
        List<Card> drawnCards = new();

        for (int i = 0; i < needed; i++)
        {
            if (_drawPile.Count == 0)
                RecycleDiscardIntoDrawPile();

            if (_drawPile.Count == 0)
                break;

            Card drawn = _drawPile[0];
            _drawPile.RemoveAt(0);
            _hand.Add(drawn);
            drawnCards.Add(drawn);
        }

        return drawnCards;
    }

    public void Discard(Card card) => _discardPile.Add(card);

    private void Shuffle()
    {
        for (int i = _drawPile.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (_drawPile[i], _drawPile[j]) = (_drawPile[j], _drawPile[i]);
        }
    }

    public void DiscardPlayedCards(List<Card> playedCards)
    {
        foreach (var card in playedCards)
        {
            if (_hand.Remove(card))
                _discardPile.Add(card);
        }
    }

    private void RecycleDiscardIntoDrawPile()
    {
        _drawPile.AddRange(_discardPile);
        _discardPile.Clear();
        Shuffle();
    }

    public bool TryAddDebugCards(IReadOnlyList<Card> cards, int maxHandSize = 15)
    {
        if (cards == null || cards.Count == 0)
            return false;

        if (_hand.Count + cards.Count > maxHandSize)
            return false;

        _hand.AddRange(cards);
        return true;
    }

}
