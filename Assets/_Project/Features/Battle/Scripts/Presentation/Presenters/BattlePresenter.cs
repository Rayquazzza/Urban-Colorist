using System;
using System.Collections.Generic;

public sealed class BattlePresenter : IDisposable
{
    private readonly BattleManager _battleManager;
    private readonly HandPresenter _handPresenter;
    private readonly CardSelection _cardSelection;
    private readonly ComboBar _comboBar;

    public BattlePresenter(BattleManager battleManager, HandPresenter handPresenter, CardSelection cardSelection, ComboBar comboBar)
    {
        _battleManager = battleManager;
        _handPresenter = handPresenter;
        _cardSelection = cardSelection;
        _comboBar = comboBar;

        _comboBar?.SetActiveCombo(_cardSelection.CurrentCombo);

        _handPresenter.OnCardClicked += HandleCardClicked;
        _handPresenter.OnCardDragStarted += HandleCardDragStarted;
        _handPresenter.OnCardDraggedUp += HandleCardDraggedUp;
        _cardSelection.OnSelectionChanged += HandleSelectionChanged;
    }

    private void HandleCardClicked(CardView view)
    {
        _cardSelection.ToggleCard(view.Data);
    }

    private void HandleSelectionChanged(IReadOnlyList<Card> selected, PokerComboType combo)
    {
        _handPresenter.SyncSelection(selected);
        _comboBar?.SetActiveCombo(combo);
    }

    private void HandleCardDragStarted(CardView leader)
    {
        _cardSelection.EnsureSelected(leader.Data);
        _handPresenter.BeginPileDrag(leader, _cardSelection.SelectedCards);
    }

    private bool HandleCardDraggedUp(CardView leader)
    {
        var cardsToPlay = new List<Card>(_cardSelection.SelectedCards);
        if (!_battleManager.PlayCards(cardsToPlay, out List<Card> drawnCards))
            return false;

        _cardSelection.ClearSelection();
        _handPresenter.RemoveCards(cardsToPlay, rearrange: drawnCards.Count == 0);
        _handPresenter.AddCards(drawnCards);
        return true;
    }

    public void Dispose()
    {
        _handPresenter.OnCardClicked -= HandleCardClicked;
        _handPresenter.OnCardDragStarted -= HandleCardDragStarted;
        _handPresenter.OnCardDraggedUp -= HandleCardDraggedUp;
        _cardSelection.OnSelectionChanged -= HandleSelectionChanged;
    }
}