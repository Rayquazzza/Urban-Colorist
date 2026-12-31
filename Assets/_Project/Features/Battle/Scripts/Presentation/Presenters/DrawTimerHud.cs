using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Features.Battle
{
    public sealed class DrawTimerHud : IDisposable
    {
        private const string FullClass = "draw-timer--full";

        private readonly BattleManager _battleManager;
        private readonly VisualElement _root;
        private readonly VisualElement _fill;
        private readonly Label _label;

        public DrawTimerHud(BattleManager battleManager, VisualElement root)
        {
            _battleManager = battleManager;
            _root = root;

            if (_root != null)
            {
                _fill = _root.Q<VisualElement>("draw-timer-fill");
                _label = _root.Q<Label>("draw-timer-label");
            }

            if (_battleManager != null)
            {
                _battleManager.OnDrawTimerChanged += HandleDrawTimerChanged;
                _battleManager.RefreshDrawTimerDisplay();
            }
        }

        public void Dispose()
        {
            if (_battleManager != null)
                _battleManager.OnDrawTimerChanged -= HandleDrawTimerChanged;
        }

        private void HandleDrawTimerChanged(
            float remaining,
            float interval,
            int handCount,
            int maxHandSize,
            bool isFull)
        {
            if (_root == null)
                return;

            _root.EnableInClassList(FullClass, isFull);

            if (isFull)
            {
                if (_fill != null)
                    _fill.style.width = Length.Percent(100f);

                if (_label != null)
                    _label.text = $"MAX ({handCount}/{maxHandSize})";

                return;
            }

            float progress = interval > 0f ? Mathf.Clamp01(1f - (remaining / interval)) : 0f;

            if (_fill != null)
                _fill.style.width = Length.Percent(progress * 100f);

            if (_label != null)
                _label.text = $"Pioche : {remaining:0.0}s ({handCount}/{maxHandSize})";
        }
    }
}