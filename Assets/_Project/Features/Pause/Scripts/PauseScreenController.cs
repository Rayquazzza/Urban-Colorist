using System;
using System.Collections.Generic;
using Core.Audio;
using Core.Events;
using Core.GameFlow;
using Core.ServiceLocator;
using Features.Settings;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Features.Pause
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class PauseScreenController : MonoBehaviour
    {
        private enum PendingConfirmAction
        {
            None,
            ReturnToMap,
            ReturnToTitle
        }

        private const string HiddenClass = "hidden";
        private const string SelectedClass = "menu-button--selected";

        private const string ResumeDescription = "Reprendre le combat en cours.";
        private const string OptionsDescription = "Ouvrir les réglages graphiques, audio et contrôles.";
        private const string MapDescription = "Abandonner le combat actuel et revenir à la map nodale.";
        private const string TitleDescription = "Quitter la partie en cours et revenir à l'écran titre.";

        [Header("References")]
        [SerializeField] private SettingsScreenController _settingsScreen;

        [Header("Behavior")]
        [Tooltip("Décoche si tu réutilises cet écran sur la Map pour masquer le bouton d'abandon de combat.")]
        [SerializeField] private bool _showReturnToMapButton = true;
        [SerializeField] private bool _showHudPauseButton = true;
        [SerializeField] private bool _canPause = true;
        [SerializeField] private bool _requireConfirmation = true;

        [Header("Input (optional)")]
        [Tooltip("Si vide, utilise la touche Échap via le New Input System.")]
        [SerializeField] private InputActionReference _pauseAction;

        [Header("Audio")]
        [SerializeField] private bool _pauseSfxOnPause = true;
        [SerializeField] private bool _pauseMusicOnPause;

        private readonly List<Action> _unbindActions = new List<Action>();

        private UIDocument _uiDocument;
        private Button _hudPauseButton;
        private VisualElement _root;
        private Button _resumeButton;
        private Button _optionsButton;
        private Button _mapButton;
        private Button _titleButton;
        private Button _selectedButton;
        private Label _descriptionLabel;

        private VisualElement _confirmOverlay;
        private Label _confirmTitle;
        private Label _confirmMessage;
        private Button _confirmCancelButton;
        private Button _confirmAcceptButton;

        private PendingConfirmAction _pendingConfirm = PendingConfirmAction.None;
        private bool _isPaused;
        private bool _actionSent;
        private float _previousTimeScale = 1f;

        public bool IsPaused => _isPaused;

        public event Action OnPaused;
        public event Action OnResumed;

        private void Awake()
        {
            _uiDocument = GetComponent<UIDocument>();
        }

        private void OnEnable()
        {
            BindUI();

            if (_settingsScreen != null)
                _settingsScreen.OnClosed += HandleSettingsClosed;

            if (_pauseAction != null && _pauseAction.action != null)
            {
                _pauseAction.action.Enable();
                _pauseAction.action.performed += HandlePauseActionPerformed;
            }

            _root?.AddToClassList(HiddenClass);
            HideConfirmation();
            UpdateHudPauseButtonVisibility();
        }

        private void OnDisable()
        {
            if (_settingsScreen != null)
                _settingsScreen.OnClosed -= HandleSettingsClosed;

            if (_pauseAction != null && _pauseAction.action != null)
                _pauseAction.action.performed -= HandlePauseActionPerformed;

            UnbindAll();
        }

        private void OnDestroy()
        {
            if (_isPaused)
                ReleasePauseState();
        }

        private void Update()
        {
            // Fallback Échap si aucune InputActionReference n'est assignée
            if (_pauseAction != null && _pauseAction.action != null)
                return;

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                HandleCancelOrToggle();
        }

        public void SetCanPause(bool canPause)
        {
            _canPause = canPause;
            if (!_canPause && _isPaused)
                Resume();

            UpdateHudPauseButtonVisibility();
        }

        public void TogglePause()
        {
            if (_isPaused)
                Resume();
            else
                Pause();
        }

        public void Pause()
        {
            if (_isPaused || !_canPause || _actionSent)
                return;

            _isPaused = true;
            _previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;

            SetAudioPaused(true);
            HideConfirmation();

            _root?.RemoveFromClassList(HiddenClass);
            UpdateHudPauseButtonVisibility();

            SelectOption(_resumeButton, ResumeDescription);
            _resumeButton?.Focus();

            OnPaused?.Invoke();

        }

        public void Resume()
        {
            if (!_isPaused || _actionSent)
                return;

            HideConfirmation();

            if (_settingsScreen != null && _settingsScreen.IsOpen)
                _settingsScreen.Close();

            ReleasePauseState();
            _root?.AddToClassList(HiddenClass);
            UpdateHudPauseButtonVisibility();

            OnResumed?.Invoke();
        }

        private void HandlePauseActionPerformed(InputAction.CallbackContext ctx)
        {
            HandleCancelOrToggle();
        }

        private void HandleCancelOrToggle()
        {
            if (_actionSent)
                return;

            if (_pendingConfirm != PendingConfirmAction.None)
            {
                CancelConfirmation();
                return;
            }

            if (_settingsScreen != null && _settingsScreen.IsOpen)
            {
                _settingsScreen.Close();
                return;
            }

            TogglePause();
        }

        private void HandleOptionsClicked()
        {
            if (_settingsScreen == null || _actionSent)
                return;

            HideConfirmation();
            _root?.AddToClassList(HiddenClass);
            _settingsScreen.Open();
        }

        private void HandleSettingsClosed()
        {
            if (!_isPaused || _actionSent)
                return;

            _root?.RemoveFromClassList(HiddenClass);
            SelectOption(_optionsButton, OptionsDescription);
            _optionsButton?.Focus();
        }

        private void HandleReturnToMapClicked()
        {
            if (_actionSent)
                return;

            if (_requireConfirmation)
            {
                ShowConfirmation(
                    PendingConfirmAction.ReturnToMap,
                    "ABANDONNER LE COMBAT ?",
                    "La progression de ce combat sera perdue et tu retourneras à la map nodale.",
                    "ABANDONNER");
                return;
            }

            ExecuteReturnToMap();
        }

        private void HandleReturnToTitleClicked()
        {
            if (_actionSent)
                return;

            if (_requireConfirmation)
            {
                ShowConfirmation(
                    PendingConfirmAction.ReturnToTitle,
                    "RETOUR À L'ÉCRAN TITRE ?",
                    "La partie en cours sera réinitialisée et tu retourneras à l'écran titre.",
                    "QUITTER");
                return;
            }

            ExecuteReturnToTitle();
        }

        private void ShowConfirmation(
            PendingConfirmAction action,
            string title,
            string message,
            string acceptLabel)
        {
            _pendingConfirm = action;

            if (_confirmTitle != null) _confirmTitle.text = title;
            if (_confirmMessage != null) _confirmMessage.text = message;
            if (_confirmAcceptButton != null) _confirmAcceptButton.text = acceptLabel;

            _confirmOverlay?.RemoveFromClassList(HiddenClass);
            _confirmCancelButton?.Focus();
        }

        private void HideConfirmation()
        {
            _pendingConfirm = PendingConfirmAction.None;
            _confirmOverlay?.AddToClassList(HiddenClass);
        }

        private void CancelConfirmation()
        {
            PendingConfirmAction previous = _pendingConfirm;
            HideConfirmation();

            if (previous == PendingConfirmAction.ReturnToMap)
            {
                SelectOption(_mapButton, MapDescription);
                _mapButton?.Focus();
            }
            else if (previous == PendingConfirmAction.ReturnToTitle)
            {
                SelectOption(_titleButton, TitleDescription);
                _titleButton?.Focus();
            }
        }

        private void HandleConfirmAcceptClicked()
        {
            if (_actionSent)
                return;

            PendingConfirmAction action = _pendingConfirm;
            HideConfirmation();

            switch (action)
            {
                case PendingConfirmAction.ReturnToMap:
                    ExecuteReturnToMap();
                    break;
                case PendingConfirmAction.ReturnToTitle:
                    ExecuteReturnToTitle();
                    break;
            }
        }

        private void ExecuteReturnToMap()
        {
            _actionSent = true;
            ReleasePauseState();
            UpdateHudPauseButtonVisibility();

            EventBus.Publish(new BattleFinishedEvent
            {
                PlayerWon = false,
                OverrideDefeatBehavior = true,
                ReturnToTitleOnDefeat = false
            });
        }

        private void ExecuteReturnToTitle()
        {
            _actionSent = true;
            ReleasePauseState();
            UpdateHudPauseButtonVisibility();

            EventBus.Publish(new ReturnToTitleRequestedEvent());
        }

        private void ReleasePauseState()
        {
            _isPaused = false;
            Time.timeScale = _previousTimeScale;
            SetAudioPaused(false);
        }

        private void UpdateHudPauseButtonVisibility()
        {
            bool visible = _showHudPauseButton && _canPause && !_isPaused && !_actionSent;
            _hudPauseButton?.EnableInClassList(HiddenClass, !visible);
        }

        private void SetAudioPaused(bool paused)
        {
            if (!GameServiceLocator.IsAvailable<IAudioService>())
                return;

            IAudioService audio = GameServiceLocator.Get<IAudioService>();
            if (_pauseSfxOnPause)
                audio.PauseBus(AudioBus.Sfx, paused);

            if (_pauseMusicOnPause)
                audio.PauseBus(AudioBus.Music, paused);
        }

        private void BindUI()
        {
            UnbindAll();

            if (_uiDocument == null || _uiDocument.rootVisualElement == null)
                return;

            VisualElement docRoot = _uiDocument.rootVisualElement;
            _hudPauseButton = docRoot.Q<Button>("hud-pause-button");
            _root = docRoot.Q<VisualElement>("pause-root");
            _resumeButton = docRoot.Q<Button>("resume-button");
            _optionsButton = docRoot.Q<Button>("options-button");
            _mapButton = docRoot.Q<Button>("map-button");
            _titleButton = docRoot.Q<Button>("title-button");
            _descriptionLabel = docRoot.Q<Label>("description-label");

            _confirmOverlay = docRoot.Q<VisualElement>("confirm-overlay");
            _confirmTitle = docRoot.Q<Label>("confirm-title");
            _confirmMessage = docRoot.Q<Label>("confirm-message");
            _confirmCancelButton = docRoot.Q<Button>("confirm-cancel-button");
            _confirmAcceptButton = docRoot.Q<Button>("confirm-accept-button");

            if (_mapButton != null)
                _mapButton.EnableInClassList(HiddenClass, !_showReturnToMapButton);

            if (_hudPauseButton != null)
            {
                _hudPauseButton.clicked += Pause;
                _unbindActions.Add(() => _hudPauseButton.clicked -= Pause);
            }

            BindOption(_resumeButton, ResumeDescription, Resume);
            BindOption(_optionsButton, OptionsDescription, HandleOptionsClicked);
            BindOption(_mapButton, MapDescription, HandleReturnToMapClicked);
            BindOption(_titleButton, TitleDescription, HandleReturnToTitleClicked);

            if (_confirmCancelButton != null)
            {
                _confirmCancelButton.clicked += CancelConfirmation;
                _unbindActions.Add(() => _confirmCancelButton.clicked -= CancelConfirmation);
            }

            if (_confirmAcceptButton != null)
            {
                _confirmAcceptButton.clicked += HandleConfirmAcceptClicked;
                _unbindActions.Add(() => _confirmAcceptButton.clicked -= HandleConfirmAcceptClicked);
            }
        }

        private void BindOption(Button button, string description, Action onClick)
        {
            if (button == null)
                return;

            EventCallback<PointerEnterEvent> onHover = _ => SelectOption(button, description);
            EventCallback<FocusInEvent> onFocus = _ => SelectOption(button, description);

            button.clicked += onClick;
            button.RegisterCallback(onHover);
            button.RegisterCallback(onFocus);

            _unbindActions.Add(() =>
            {
                button.clicked -= onClick;
                button.UnregisterCallback(onHover);
                button.UnregisterCallback(onFocus);
            });
        }

        private void SelectOption(Button button, string description)
        {
            if (button != null && _selectedButton != button)
            {
                _selectedButton?.RemoveFromClassList(SelectedClass);
                _selectedButton = button;
                _selectedButton.AddToClassList(SelectedClass);
            }

            if (_descriptionLabel != null)
                _descriptionLabel.text = description;
        }

        private void UnbindAll()
        {
            for (int i = 0; i < _unbindActions.Count; i++)
                _unbindActions[i]?.Invoke();

            _unbindActions.Clear();
            _selectedButton = null;
        }
    }
}