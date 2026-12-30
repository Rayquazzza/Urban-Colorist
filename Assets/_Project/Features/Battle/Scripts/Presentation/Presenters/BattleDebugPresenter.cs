using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Features.Battle
{
    public sealed class BattleDebugPresenter : IDisposable
    {
        public const int MaxHandSize = 15;
        private const string HiddenClass = "hidden";

        private readonly BattleManager _battleManager;
        private readonly DeckManager _deck;
        private readonly HandPresenter _handPresenter;
        private readonly Action _resumeCallback;
        private readonly VisualElement _panel;

        private readonly Label _handCountLabel;
        private readonly Slider _timerSlider;
        private readonly Label _timerValueLabel;
        private readonly Slider _reductionSlider;
        private readonly Label _reductionValueLabel;

        private readonly List<(Button button, Action handler)> _buttonBindings = new();
        private readonly List<(Button button, int cardCount)> _comboButtons = new();

        public BattleDebugPresenter(
            VisualElement pauseRoot,
            BattleManager battleManager,
            DeckManager deck,
            HandPresenter handPresenter,
            Action resumeCallback)
        {
            _battleManager = battleManager;
            _deck = deck;
            _handPresenter = handPresenter;
            _resumeCallback = resumeCallback;

            if (pauseRoot == null)
                return;

            _panel = pauseRoot.Q<VisualElement>("debug-panel");
            if (_panel == null)
                return;

            _panel.RemoveFromClassList(HiddenClass);

            _handCountLabel = _panel.Q<Label>("debug-hand-count");
            _timerSlider = _panel.Q<Slider>("debug-timer-slider");
            _timerValueLabel = _panel.Q<Label>("debug-timer-value");
            _reductionSlider = _panel.Q<Slider>("debug-reduction-slider");
            _reductionValueLabel = _panel.Q<Label>("debug-reduction-value");

            BindHpButton("debug-hp-m50", -50);
            BindHpButton("debug-hp-m10", -10);
            BindHpButton("debug-hp-p10", 10);
            BindHpButton("debug-hp-p50", 50);

            BindComboButton("debug-add-card", PokerComboType.HighCard, 1);
            BindComboButton("debug-add-pair", PokerComboType.Pair, 2);
            BindComboButton("debug-add-twopair", PokerComboType.TwoPair, 4);
            BindComboButton("debug-add-trips", PokerComboType.ThreeOfAKind, 3);
            BindComboButton("debug-add-straight", PokerComboType.Straight, 5);
            BindComboButton("debug-add-flush", PokerComboType.Flush, 5);
            BindComboButton("debug-add-full", PokerComboType.FullHouse, 5);
            BindComboButton("debug-add-quads", PokerComboType.FourOfAKind, 4);
            BindComboButton("debug-add-straightflush", PokerComboType.StraightFlush, 5);

            if (_timerSlider != null)
                _timerSlider.RegisterValueChangedCallback(HandleTimerSliderChanged);

            if (_reductionSlider != null)
                _reductionSlider.RegisterValueChangedCallback(HandleReductionSliderChanged);

            Refresh();
        }

        public void Refresh()
        {
            if (_panel == null)
                return;

            int handCount = _deck != null && _deck.Hand != null ? _deck.Hand.Count : 0;

            if (_handCountLabel != null)
                _handCountLabel.text = $"{handCount}/{MaxHandSize}";

            for (int i = 0; i < _comboButtons.Count; i++)
            {
                var (button, needed) = _comboButtons[i];
                button.SetEnabled(handCount + needed <= MaxHandSize);
            }

            if (_battleManager != null)
            {
                if (_timerSlider != null)
                {
                    float interval = Mathf.Clamp(_battleManager.AttackInterval, _timerSlider.lowValue, _timerSlider.highValue);
                    _timerSlider.SetValueWithoutNotify(interval);
                    UpdateSecondsLabel(_timerValueLabel, _battleManager.AttackInterval);
                }

                if (_reductionSlider != null)
                {
                    float reduction = Mathf.Clamp(_battleManager.TimeReductionPerHand, _reductionSlider.lowValue, _reductionSlider.highValue);
                    _reductionSlider.SetValueWithoutNotify(reduction);
                    UpdateSecondsLabel(_reductionValueLabel, _battleManager.TimeReductionPerHand);
                }
            }
        }

        public void Dispose()
        {
            for (int i = 0; i < _buttonBindings.Count; i++)
            {
                var (button, handler) = _buttonBindings[i];
                if (button != null)
                    button.clicked -= handler;
            }
            _buttonBindings.Clear();
            _comboButtons.Clear();

            if (_timerSlider != null)
                _timerSlider.UnregisterValueChangedCallback(HandleTimerSliderChanged);

            if (_reductionSlider != null)
                _reductionSlider.UnregisterValueChangedCallback(HandleReductionSliderChanged);

            _panel?.AddToClassList(HiddenClass);
        }

        // ───────────── Bindings UI ─────────────

        private void BindHpButton(string buttonName, int delta)
        {
            Button button = _panel.Q<Button>(buttonName);
            if (button == null)
                return;

            Action handler = () => _battleManager?.AdjustEnemyHealth(delta);
            button.clicked += handler;
            _buttonBindings.Add((button, handler));
        }

        private void BindComboButton(string buttonName, PokerComboType combo, int neededCards)
        {
            Button button = _panel.Q<Button>(buttonName);
            if (button == null)
                return;

            Action handler = () => AddComboAndResume(combo);
            button.clicked += handler;
            _buttonBindings.Add((button, handler));
            _comboButtons.Add((button, neededCards));
        }

        private void HandleTimerSliderChanged(ChangeEvent<float> evt)
        {
            float snapped = SnapHalfSecond(evt.newValue);
            _battleManager?.SetAttackInterval(snapped);
            UpdateSecondsLabel(_timerValueLabel, snapped);
        }

        private void HandleReductionSliderChanged(ChangeEvent<float> evt)
        {
            float snapped = SnapHalfSecond(evt.newValue);
            _battleManager?.SetTimeReductionPerHand(snapped);
            UpdateSecondsLabel(_reductionValueLabel, snapped);
        }

        private void AddComboAndResume(PokerComboType combo)
        {
            if (_deck == null || _handPresenter == null)
                return;

            List<Card> cards = BuildCardsForCombo(combo);
            if (!_deck.TryAddDebugCards(cards, MaxHandSize))
            {
                Refresh();
                return;
            }

            // On ferme d'abord la pause pour que Time.timeScale revienne à 1 avant l'anim d'ajout
            _resumeCallback?.Invoke();
            _handPresenter.AddCards(cards);
            Refresh();
        }

        // ───────────── Génération de cartes à la volée ─────────────

        private static List<Card> BuildCardsForCombo(PokerComboType combo)
        {
            Suit[] suits = GetSortedSuits();
            Rank[] ranks = GetSortedRanks();
            Shuffle(suits);

            var result = new List<Card>(5);

            switch (combo)
            {
                case PokerComboType.HighCard:
                    result.Add(CreateCard(suits[0], ranks[UnityEngine.Random.Range(0, ranks.Length)]));
                    break;

                case PokerComboType.Pair:
                    AddOfSameRank(result, PickRandomRank(ranks), suits, 2);
                    break;

                case PokerComboType.TwoPair:
                    {
                        int r1 = UnityEngine.Random.Range(0, ranks.Length);
                        int r2 = PickDifferentIndex(ranks.Length, r1);
                        AddOfSameRank(result, ranks[r1], suits, 2);
                        AddOfSameRank(result, ranks[r2], suits, 2);
                        break;
                    }

                case PokerComboType.ThreeOfAKind:
                    AddOfSameRank(result, PickRandomRank(ranks), suits, 3);
                    break;

                case PokerComboType.Straight:
                    {
                        // Plage [1 .. Length-6] : reste entre 3 et K (valide que l'As vaille 1 ou 14)
                        int start = UnityEngine.Random.Range(1, Mathf.Max(2, ranks.Length - 5));
                        for (int i = 0; i < 5; i++)
                        {
                            Suit suit = i == 4 ? suits[1] : suits[0]; // évite une quinte flush
                            result.Add(CreateCard(suit, ranks[start + i]));
                        }
                        break;
                    }

                case PokerComboType.Flush:
                    {
                        int[] nonConsecutive = { 1, 3, 5, 7, 10 };
                        Suit suit = suits[0];
                        for (int i = 0; i < nonConsecutive.Length; i++)
                            result.Add(CreateCard(suit, ranks[nonConsecutive[i]]));
                        break;
                    }

                case PokerComboType.FullHouse:
                    {
                        int r1 = UnityEngine.Random.Range(0, ranks.Length);
                        int r2 = PickDifferentIndex(ranks.Length, r1);
                        AddOfSameRank(result, ranks[r1], suits, 3);
                        AddOfSameRank(result, ranks[r2], suits, 2);
                        break;
                    }

                case PokerComboType.FourOfAKind:
                    AddOfSameRank(result, PickRandomRank(ranks), suits, 4);
                    break;

                case PokerComboType.StraightFlush:
                    {
                        int start = UnityEngine.Random.Range(1, Mathf.Max(2, ranks.Length - 5));
                        Suit suit = suits[0];
                        for (int i = 0; i < 5; i++)
                            result.Add(CreateCard(suit, ranks[start + i]));
                        break;
                    }
            }

            return result;
        }

        // Adapte CardSuit, CardRank et l'ordre des paramètres si ton Card.cs diffère.
        private static Card CreateCard(Suit suit, Rank rank) => new Card(suit, rank);

        private static void AddOfSameRank(List<Card> target, Rank rank, Suit[] shuffledSuits, int count)
        {
            for (int i = 0; i < count; i++)
                target.Add(CreateCard(shuffledSuits[i % shuffledSuits.Length], rank));
        }

        private static Suit[] GetSortedSuits()
        {
            var values = (Suit[])Enum.GetValues(typeof(Suit));
            Array.Sort(values, (a, b) => Convert.ToInt32(a).CompareTo(Convert.ToInt32(b)));
            return values;
        }

        private static Rank[] GetSortedRanks()
        {
            var values = (Rank[])Enum.GetValues(typeof(Rank));
            Array.Sort(values, (a, b) => Convert.ToInt32(a).CompareTo(Convert.ToInt32(b)));
            return values;
        }

        private static Rank PickRandomRank(Rank[] ranks) =>
            ranks[UnityEngine.Random.Range(0, ranks.Length)];

        private static int PickDifferentIndex(int length, int excluded)
        {
            int index = UnityEngine.Random.Range(0, length - 1);
            return index >= excluded ? index + 1 : index;
        }

        private static void Shuffle<T>(T[] array)
        {
            for (int i = array.Length - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (array[i], array[j]) = (array[j], array[i]);
            }
        }

        private static float SnapHalfSecond(float value) => Mathf.Round(value * 2f) * 0.5f;

        private static void UpdateSecondsLabel(Label label, float seconds)
        {
            if (label == null) return;
            label.text = Mathf.Approximately(seconds % 1f, 0f)
                ? $"{Mathf.RoundToInt(seconds)} s"
                : $"{seconds:0.0} s";
        }
    }
}