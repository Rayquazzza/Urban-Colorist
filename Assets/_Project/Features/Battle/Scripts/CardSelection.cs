using System;
using System.Collections.Generic;

public sealed class CardSelection
{
    private readonly DeckManager _deck;
    private readonly PokerHandEvaluator _handEvaluator = new();
    private readonly List<Card> _selectedCards = new();

    public IReadOnlyList<Card> SelectedCards => _selectedCards;
    public PokerComboType CurrentCombo { get; private set; } = PokerComboType.Invalid;

    // Utile aussi plus tard pour afficher un aperçu du combo en direct
    public event Action<IReadOnlyList<Card>, PokerComboType> OnSelectionChanged;

    public CardSelection(DeckManager deck)
    {
        _deck = deck;
    }

    public void ToggleCard(Card card)
    {
        if (card == null) return;

        if (!_selectedCards.Remove(card))
            _selectedCards.Add(card);

        NotifySelectionChanged();
    }

    public void EnsureSelected(Card card)
    {
        if (card == null || _selectedCards.Contains(card)) return;

        _selectedCards.Add(card);
        NotifySelectionChanged();
    }

    public bool AutoSelectForCombo(PokerComboType requiredCombo)
    {
        if (!CardComboMatcher.TryFindCards(requiredCombo, _deck.Hand, out List<Card> matched))
            return false;

        _selectedCards.Clear();
        _selectedCards.AddRange(matched);
        NotifySelectionChanged();
        return true;
    }

    public void ClearSelection()
    {
        if (_selectedCards.Count == 0) return;

        _selectedCards.Clear();
        NotifySelectionChanged();
    }

    private void NotifySelectionChanged()
    {
        CurrentCombo = _handEvaluator.Evaluate(_selectedCards);
        OnSelectionChanged?.Invoke(_selectedCards, CurrentCombo);
    }
}