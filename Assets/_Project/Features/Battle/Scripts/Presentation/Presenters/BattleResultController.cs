using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Features.Battle
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class BattleResultController : MonoBehaviour
    {
        private const string HiddenClass = "hidden";
        private const string VictoryTitleClass = "result-title--victory";
        private const string DefeatTitleClass = "result-title--defeat";

        private UIDocument _uiDocument;
        private VisualElement _resultRoot;
        private Label _resultTitle;
        private Button _retryButton;
        private Button _continueButton;
        private Button _mapButton;

        private bool _actionSent;
        private bool _isShowing;

        public event Action OnRetryClicked;
        public event Action OnContinueClicked;
        public event Action OnReturnToMapClicked;

        private void Awake()
        {
            _uiDocument = GetComponent<UIDocument>();
        }

        private void OnEnable()
        {
            if (_uiDocument == null || _uiDocument.rootVisualElement == null)
                return;

            VisualElement root = _uiDocument.rootVisualElement;
            _resultRoot = root.Q<VisualElement>("result-root");
            _resultTitle = root.Q<Label>("result-title");
            _retryButton = root.Q<Button>("retry-button");
            _continueButton = root.Q<Button>("continue-button");
            _mapButton = root.Q<Button>("map-button");

            if (_retryButton != null)
                _retryButton.clicked += HandleRetryClicked;

            if (_continueButton != null)
                _continueButton.clicked += HandleContinueClicked;

            if (_mapButton != null)
                _mapButton.clicked += HandleReturnToMapClicked;

            if (!_isShowing)
                Hide();
        }

        private void OnDisable()
        {
            if (_retryButton != null)
                _retryButton.clicked -= HandleRetryClicked;

            if (_continueButton != null)
                _continueButton.clicked -= HandleContinueClicked;

            if (_mapButton != null)
                _mapButton.clicked -= HandleReturnToMapClicked;
        }

        public void Show(bool victory)
        {
            _isShowing = true;
            _actionSent = false;

            if (_resultTitle != null)
            {
                _resultTitle.text = victory ? "VICTOIRE" : "GAME OVER";
                _resultTitle.EnableInClassList(VictoryTitleClass, victory);
                _resultTitle.EnableInClassList(DefeatTitleClass, !victory);
            }

            if (_continueButton != null)
                _continueButton.style.display = victory ? DisplayStyle.Flex : DisplayStyle.None;

            if (_mapButton != null)
                _mapButton.style.display = victory ? DisplayStyle.None : DisplayStyle.Flex;

            SetButtonsEnabled(true);
            _resultRoot?.RemoveFromClassList(HiddenClass);
        }

        public void Hide()
        {
            _isShowing = false;
            _resultRoot?.AddToClassList(HiddenClass);
        }

        private void HandleRetryClicked()
        {
            if (_actionSent) return;
            _actionSent = true;
            SetButtonsEnabled(false);
            OnRetryClicked?.Invoke();
        }

        private void HandleContinueClicked()
        {
            if (_actionSent) return;
            _actionSent = true;
            SetButtonsEnabled(false);
            OnContinueClicked?.Invoke();
        }

        private void HandleReturnToMapClicked()
        {
            if (_actionSent) return;
            _actionSent = true;
            SetButtonsEnabled(false);
            OnReturnToMapClicked?.Invoke();
        }

        private void SetButtonsEnabled(bool enabled)
        {
            _retryButton?.SetEnabled(enabled);
            _continueButton?.SetEnabled(enabled);
            _mapButton?.SetEnabled(enabled);
        }
    }
}