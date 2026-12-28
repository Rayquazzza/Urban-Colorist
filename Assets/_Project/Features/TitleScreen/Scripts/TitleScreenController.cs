using Core.Events;
using Core.GameFlow;
using Core.Save;
using Core.ServiceLocator;
using Features.Settings;
using UnityEngine;
using UnityEngine.UIElements;

namespace Features.TitleScreen
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class TitleScreenController : MonoBehaviour
    {
        private const string HiddenClass = "hidden";

        [SerializeField] private string _defaultRouteId = "akiba_trash";
        [SerializeField] private SettingsScreenController _settingsScreen;

        private UIDocument _uiDocument;
        private Button _continueButton;
        private Button _newGameButton;
        private Button _optionsButton;
        private Button _quitButton;
        private ISaveService _saveService;
        private bool _actionSent;

        private void Awake()
        {
            _uiDocument = GetComponent<UIDocument>();
        }

        private void OnEnable()
        {
            _actionSent = false;

            if (_uiDocument == null || _uiDocument.rootVisualElement == null)
                return;

            VisualElement root = _uiDocument.rootVisualElement;
            _continueButton = root.Q<Button>("continue-button");
            _newGameButton = root.Q<Button>("new-game-button");
            _optionsButton = root.Q<Button>("options-button");
            _quitButton = root.Q<Button>("quit-button");

            if (_continueButton != null)
                _continueButton.clicked += HandleContinueClicked;

            if (_newGameButton != null)
                _newGameButton.clicked += HandleNewGameClicked;

            if (_optionsButton != null)
                _optionsButton.clicked += HandleOptionsClicked;

            if (_quitButton != null)
                _quitButton.clicked += HandleQuitClicked;

            if (GameServiceLocator.IsAvailable<ISaveService>())
            {
                _saveService = GameServiceLocator.Get<ISaveService>();
                _saveService.OnSaveChanged += RefreshContinueButton;
            }

            RefreshContinueButton();
        }

        private void OnDisable()
        {
            if (_continueButton != null)
                _continueButton.clicked -= HandleContinueClicked;

            if (_newGameButton != null)
                _newGameButton.clicked -= HandleNewGameClicked;

            if (_optionsButton != null)
                _optionsButton.clicked -= HandleOptionsClicked;

            if (_quitButton != null)
                _quitButton.clicked -= HandleQuitClicked;

            if (_saveService != null)
            {
                _saveService.OnSaveChanged -= RefreshContinueButton;
                _saveService = null;
            }
        }

        private void RefreshContinueButton()
        {
            bool hasSave = _saveService != null && _saveService.HasSave;
            _continueButton?.EnableInClassList(HiddenClass, !hasSave);
        }

        private void HandleContinueClicked()
        {
            if (_actionSent) return;
            _actionSent = true;
            SetStartButtonsEnabled(false);

            EventBus.Publish(new ContinueRunRequestedEvent
            {
                FallbackRouteId = _defaultRouteId
            });
        }

        private void HandleNewGameClicked()
        {
            if (_actionSent) return;
            _actionSent = true;
            SetStartButtonsEnabled(false);

            EventBus.Publish(new StartRunRequestedEvent
            {
                RouteId = _defaultRouteId
            });
        }

        private void HandleOptionsClicked()
        {
            _settingsScreen?.Open();
        }

        private void HandleQuitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void SetStartButtonsEnabled(bool enabled)
        {
            _continueButton?.SetEnabled(enabled);
            _newGameButton?.SetEnabled(enabled);
        }
    }
}