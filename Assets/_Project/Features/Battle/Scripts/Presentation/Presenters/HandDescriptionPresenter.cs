using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

public sealed class HandDescriptionPresenter : IDisposable
{
    private const string VisibleClass = "hand-desc-banner--visible";
    private const string DimmedClass = "hand-desc-banner--dimmed";
    private const string PulseClass = "hand-desc-banner--pulse";
    private const long PulseDurationMs = 90;

    private readonly CardSelection _cardSelection;
    private readonly HandPresenter _handPresenter;
    private readonly PokerHandDatabase _handDatabase;
    private readonly VisualElement _banner;
    private readonly Label _label;

    private PokerComboType _currentCombo = PokerComboType.Invalid;
    private bool _isDragging;
    private IVisualElementScheduledItem _pulseResetTask;

    public HandDescriptionPresenter(
        CardSelection cardSelection,
        HandPresenter handPresenter,
        PokerHandDatabase handDatabase,
        VisualElement banner,
        Label label)
    {
        _cardSelection = cardSelection;
        _handPresenter = handPresenter;
        _handDatabase = handDatabase;
        _banner = banner;
        _label = label;

        if (_cardSelection != null)
            _cardSelection.OnSelectionChanged += HandleSelectionChanged;

        if (_handPresenter != null)
        {
            _handPresenter.OnCardDragStarted += HandleDragStarted;
            _handPresenter.OnCardDragEnded += HandleDragEnded;
        }

        ApplyCombo(_cardSelection != null ? _cardSelection.CurrentCombo : PokerComboType.Invalid);
    }

    public void Dispose()
    {
        _pulseResetTask?.Pause();
        _pulseResetTask = null;

        if (_cardSelection != null)
            _cardSelection.OnSelectionChanged -= HandleSelectionChanged;

        if (_handPresenter != null)
        {
            _handPresenter.OnCardDragStarted -= HandleDragStarted;
            _handPresenter.OnCardDragEnded -= HandleDragEnded;
        }
    }

    private void HandleSelectionChanged(IReadOnlyList<Card> _, PokerComboType combo)
    {
        ApplyCombo(combo);
    }

    private void HandleDragStarted(CardView _)
    {
        _isDragging = true;
        UpdateVisualState();
    }

    private void HandleDragEnded(CardView _)
    {
        _isDragging = false;
        UpdateVisualState();
    }

    private void ApplyCombo(PokerComboType combo)
    {
        bool wasVisible = _currentCombo != PokerComboType.Invalid;
        bool isVisible = combo != PokerComboType.Invalid;
        bool comboChanged = combo != _currentCombo;

        _currentCombo = combo;

        if (!isVisible)
        {
            // On laisse l'ancien texte pendant le fade-out pour éviter que la bulle se rétracte d'un coup
            _isDragging = false;
            CancelPulse();
            UpdateVisualState();
            return;
        }

        if (_label != null && comboChanged)
            _label.text = FormatDescription(combo);

        UpdateVisualState();

        // Petit pop quand on passe d'une main valide à une autre (ex. Paire -> Brelan)
        if (wasVisible && comboChanged && !_isDragging)
            TriggerPulse();
    }

    private void UpdateVisualState()
    {
        if (_banner == null)
            return;

        bool isVisible = _currentCombo != PokerComboType.Invalid;
        _banner.EnableInClassList(VisibleClass, isVisible);
        _banner.EnableInClassList(DimmedClass, isVisible && _isDragging);
    }

    private void TriggerPulse()
    {
        if (_banner == null)
            return;

        CancelPulse();
        _banner.AddToClassList(PulseClass);
        _pulseResetTask = _banner.schedule
            .Execute(() => _banner?.RemoveFromClassList(PulseClass))
            .StartingIn(PulseDurationMs);
    }

    private void CancelPulse()
    {
        _pulseResetTask?.Pause();
        _pulseResetTask = null;
        _banner?.RemoveFromClassList(PulseClass);
    }

    private string FormatDescription(PokerComboType combo)
    {
        PokerHandDatabase.PokerHandEntry entry = _handDatabase != null ? _handDatabase.GetEntry(combo) : null;
        if (entry == null)
            return combo.ToString();

        string title = string.IsNullOrWhiteSpace(entry.displayName) ? combo.ToString() : entry.displayName;
        string desc = entry.GetFormattedDescription();

        return string.IsNullOrWhiteSpace(desc)
            ? title
            : $"{title}\u00A0: {desc}";
    }
}