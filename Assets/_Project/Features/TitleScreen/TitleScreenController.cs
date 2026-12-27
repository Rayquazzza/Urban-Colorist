using Core.Events;
using Core.GameFlow;
using UnityEngine;
using UnityEngine.UIElements;

namespace Features.TitleScreen
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class TitleScreenController : MonoBehaviour
    {
        [SerializeField] private string _defaultRouteId = "akiba_trash";

        private UIDocument _uiDocument;
        private Button _playButton;
        private Button _quitButton;
        private bool _playSent;

        private void Awake()
        {
            _uiDocument = GetComponent<UIDocument>();
        }

        private void OnEnable()
        {
            if (_uiDocument == null || _uiDocument.rootVisualElement == null)
                return;

            VisualElement root = _uiDocument.rootVisualElement;
            _playButton = root.Q<Button>("play-button");
            _quitButton = root.Q<Button>("quit-button");

            if (_playButton != null)
                _playButton.clicked += HandlePlayClicked;

            if (_quitButton != null)
                _quitButton.clicked += HandleQuitClicked;
        }

        private void OnDisable()
        {
            if (_playButton != null)
                _playButton.clicked -= HandlePlayClicked;

            if (_quitButton != null)
                _quitButton.clicked -= HandleQuitClicked;
        }

        private void HandlePlayClicked()
        {
            if (_playSent)
                return;

            _playSent = true;
            if (_playButton != null)
                _playButton.SetEnabled(false);

            EventBus.Publish(new StartRunRequestedEvent
            {
                RouteId = _defaultRouteId
            });
        }

        private void HandleQuitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}