using System.Threading;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Yarn.Unity;
using System;

namespace Features.Dialogue
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class UIToolkitDialoguePresenter : DialoguePresenterBase
    {
        private const string HiddenClass = "hidden";
        private static readonly Color DefaultAccent = new Color(0.9f, 0.18f, 0.3f, 1f);

        [Header("Data")]
        [SerializeField] private CharacterPortraitDatabase _portraitDatabase;

        [Header("Typewriter")]
        [Min(0f), SerializeField] private float _charactersPerSecond = 55f;

        private UIDocument _uiDocument;
        private VisualElement _root;
        private VisualElement _optionsContainer;
        private VisualElement _portraitFrame;
        private VisualElement _portraitImage;
        private Label _portraitPlaceholder;
        private VisualElement _speakerBadge;
        private Label _speakerLabel;
        private Label _dialogueText;
        private Label _continueIndicator;

        private bool _advancePressed;
        private string _activeSpeaker;
        private string _forcedPortraitCharacter;
        private string _forcedExpression = "default";

        public static UIToolkitDialoguePresenter ActiveInstance { get; private set; }

        public event Action OnDialogueBoxOpened;
        public event Action OnDialogueBoxClosed;
        public event Action<string> OnLineStarted;
        public event Action<string, char> OnCharacterRevealed;


        private void Awake()
        {
            _uiDocument = GetComponent<UIDocument>();
        }

        private void OnEnable()
        {
            ActiveInstance = this;
            BindUI();
            HideAll();
        }

        private void OnDisable()
        {
            if (_root != null)
                _root.UnregisterCallback<PointerDownEvent>(HandlePointerDown);

            if (ActiveInstance == this)
                ActiveInstance = null;
        }

        public void SetPortraitOverride(string characterName, string expression = "default")
        {
            _forcedPortraitCharacter = string.IsNullOrWhiteSpace(characterName) ? null : characterName.Trim();
            _forcedExpression = string.IsNullOrWhiteSpace(expression) ? "default" : expression.Trim();
            RefreshPortrait(_forcedPortraitCharacter ?? _activeSpeaker);
        }

        public void ClearPortraitOverride()
        {
            _forcedPortraitCharacter = null;
            _forcedExpression = "default";
            RefreshPortrait(_activeSpeaker);
        }

        public override YarnTask OnDialogueStartedAsync(CancellationToken token)
        {
            BindUI();
            _advancePressed = false;
            _forcedPortraitCharacter = null;
            _forcedExpression = "default";

            _optionsContainer?.Clear();
            _optionsContainer?.AddToClassList(HiddenClass);
            _continueIndicator?.AddToClassList(HiddenClass);
            _root?.RemoveFromClassList(HiddenClass);
            OnDialogueBoxOpened?.Invoke();

            return YarnTask.CompletedTask;
        }

        public override YarnTask OnDialogueCompleteAsync(CancellationToken token)
        {
            HideAll();
            OnDialogueBoxClosed?.Invoke();
            return YarnTask.CompletedTask;
        }

        public override async YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
        {
            if (_root == null)
                BindUI();

            _root?.RemoveFromClassList(HiddenClass);
            _optionsContainer?.AddToClassList(HiddenClass);
            _continueIndicator?.AddToClassList(HiddenClass);

            string speaker = line.CharacterName != null ? line.CharacterName.Trim() : string.Empty;
            string fullText = line.TextWithoutCharacterName.Text ?? string.Empty;

            _activeSpeaker = speaker;
            UpdateSpeakerHeader(speaker);
            RefreshPortrait(_forcedPortraitCharacter ?? speaker);
            OnLineStarted?.Invoke(speaker);

            if (_dialogueText != null)
                _dialogueText.text = string.Empty;

            // Laisse passer 1 frame pour éviter qu'un clic d'ouverture saute la 1re ligne
            _advancePressed = false;
            await YarnTask.Yield();

            if (token.NextContentToken.IsCancellationRequested || this == null || !isActiveAndEnabled)
                return;

            // 1. Effet typewriter
            if (_charactersPerSecond > 0f && fullText.Length > 0)
            {
                float shownCount = 0f;
                int lastLength = 0;
                while (shownCount < fullText.Length)
                {
                    if (token.NextContentToken.IsCancellationRequested || this == null || !isActiveAndEnabled)
                        return;

                    if (Time.timeScale > 0f)
                    {
                        bool skipTyping = ConsumeAdvanceInput() || token.HurryUpToken.IsCancellationRequested;
                        if (skipTyping)
                            break;

                        shownCount += _charactersPerSecond * Time.deltaTime;
                        int length = Mathf.Clamp(Mathf.FloorToInt(shownCount), 0, fullText.Length);
                        if (length > lastLength)
                        {
                            lastLength = length;
                            if (_dialogueText != null)
                                _dialogueText.text = fullText.Substring(0, length);

                            OnCharacterRevealed?.Invoke(speaker, fullText[length - 1]);
                        }
                    }

                    await YarnTask.Yield();
                }
            }

            if (_dialogueText != null)
                _dialogueText.text = fullText;

            _continueIndicator?.RemoveFromClassList(HiddenClass);

            // 2. Attente du clic / Espace / Entrée pour la ligne suivante
            _advancePressed = false;
            await YarnTask.Yield();

            while (!token.NextContentToken.IsCancellationRequested && this != null && isActiveAndEnabled)
            {
                if (Time.timeScale > 0f && ConsumeAdvanceInput())
                    break;

                await YarnTask.Yield();
            }

            _continueIndicator?.AddToClassList(HiddenClass);
        }

        public override async YarnTask<DialogueOption> RunOptionsAsync(DialogueOption[] dialogueOptions, LineCancellationToken cancellationToken)
        {
            if (_optionsContainer == null)
                return null;

            _optionsContainer.Clear();
            _continueIndicator?.AddToClassList(HiddenClass);

            int selectedIndex = -1;

            for (int i = 0; i < dialogueOptions.Length; i++)
            {
                DialogueOption option = dialogueOptions[i];
                if (!option.IsAvailable)
                    continue;

                int capturedIndex = i;
                var button = new Button(() => selectedIndex = capturedIndex)
                {
                    text = option.Line.TextWithoutCharacterName.Text
                };
                button.AddToClassList("option-button");
                _optionsContainer.Add(button);
            }

            _optionsContainer.RemoveFromClassList(HiddenClass);

            while (selectedIndex < 0 && !cancellationToken.NextContentToken.IsCancellationRequested && this != null && isActiveAndEnabled)
                await YarnTask.Yield();

            _optionsContainer.Clear();
            _optionsContainer.AddToClassList(HiddenClass);

            return selectedIndex >= 0 ? dialogueOptions[selectedIndex] : null;
        }

        private void HandlePointerDown(PointerDownEvent evt)
        {
            if (evt.button != 0 || Time.timeScale <= 0f)
                return;

            // Ne consomme pas le clic sur un bouton de choix
            if (_optionsContainer != null && !_optionsContainer.ClassListContains(HiddenClass))
                return;

            _advancePressed = true;
        }

        private bool ConsumeAdvanceInput()
        {
            bool keyboardPressed = Keyboard.current != null
                && (Keyboard.current.spaceKey.wasPressedThisFrame
                    || Keyboard.current.enterKey.wasPressedThisFrame
                    || Keyboard.current.numpadEnterKey.wasPressedThisFrame);

            bool triggered = _advancePressed || keyboardPressed;
            _advancePressed = false;
            return triggered;
        }

        private void UpdateSpeakerHeader(string speaker)
        {
            bool hasSpeaker = !string.IsNullOrEmpty(speaker);
            _speakerBadge?.EnableInClassList(HiddenClass, !hasSpeaker);
            _portraitFrame?.EnableInClassList(HiddenClass, !hasSpeaker && string.IsNullOrEmpty(_forcedPortraitCharacter));

            if (_speakerLabel != null)
                _speakerLabel.text = speaker;

            Color accent = DefaultAccent;
            if (hasSpeaker && _portraitDatabase != null && _portraitDatabase.TryGetCharacter(speaker, out var entry))
                accent = entry.AccentColor;

            if (_speakerBadge != null)
                _speakerBadge.style.borderTopColor =
                _speakerBadge.style.borderBottomColor =
                _speakerBadge.style.borderLeftColor =
                _speakerBadge.style.borderRightColor = accent;
        }

        private void RefreshPortrait(string speaker)
        {
            if (_portraitFrame == null)
                return;

            if (string.IsNullOrEmpty(speaker))
            {
                _portraitFrame.AddToClassList(HiddenClass);
                return;
            }

            _portraitFrame.RemoveFromClassList(HiddenClass);

            Sprite sprite = _portraitDatabase != null
                ? _portraitDatabase.GetPortrait(speaker, _forcedExpression)
                : null;

            Color accent = DefaultAccent;
            if (_portraitDatabase != null && _portraitDatabase.TryGetCharacter(speaker, out var entry))
                accent = entry.AccentColor;

            if (sprite != null && _portraitImage != null)
            {
                _portraitImage.style.backgroundImage = new StyleBackground(sprite);
                _portraitImage.RemoveFromClassList(HiddenClass);
                _portraitPlaceholder?.AddToClassList(HiddenClass);
            }
            else
            {
                _portraitImage?.AddToClassList(HiddenClass);
                if (_portraitPlaceholder != null)
                {
                    _portraitPlaceholder.text = speaker.Substring(0, 1).ToUpperInvariant();
                    _portraitPlaceholder.style.color = accent;
                    _portraitPlaceholder.RemoveFromClassList(HiddenClass);
                }
            }
        }

        private void BindUI()
        {
            if (_root != null)
                _root.UnregisterCallback<PointerDownEvent>(HandlePointerDown);

            if (_uiDocument == null || _uiDocument.rootVisualElement == null)
                return;

            VisualElement docRoot = _uiDocument.rootVisualElement;
            _root = docRoot.Q<VisualElement>("dialogue-root");
            _optionsContainer = docRoot.Q<VisualElement>("options-container");
            _portraitFrame = docRoot.Q<VisualElement>("portrait-frame");
            _portraitImage = docRoot.Q<VisualElement>("portrait-image");
            _portraitPlaceholder = docRoot.Q<Label>("portrait-placeholder");
            _speakerBadge = docRoot.Q<VisualElement>("speaker-badge");
            _speakerLabel = docRoot.Q<Label>("speaker-label");
            _dialogueText = docRoot.Q<Label>("dialogue-text");
            _continueIndicator = docRoot.Q<Label>("continue-indicator");

            if (_root != null)
                _root.RegisterCallback<PointerDownEvent>(HandlePointerDown);
        }

        private void HideAll()
        {
            _advancePressed = false;
            _optionsContainer?.Clear();
            _optionsContainer?.AddToClassList(HiddenClass);
            _continueIndicator?.AddToClassList(HiddenClass);
            _root?.AddToClassList(HiddenClass);
        }
    }
}