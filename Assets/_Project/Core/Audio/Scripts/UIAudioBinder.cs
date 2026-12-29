using Core.ServiceLocator;
using UnityEngine;
using UnityEngine.UIElements;

namespace Core.Audio
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class UIAudioBinder : MonoBehaviour
    {
        private const string SilentClass = "sfx-silent";
        private const string BackClass = "sfx-back";
        private const string ConfirmClass = "sfx-confirm";

        [Header("Audio Cues")]
        [SerializeField] private AudioCue _hoverCue;
        [SerializeField] private AudioCue _clickCue;
        [SerializeField] private AudioCue _backClickCue;
        [SerializeField] private AudioCue _confirmClickCue;

        [Header("Timing")]
        [Min(0f), SerializeField] private float _minHoverInterval = 0.04f;
        [Min(0f), SerializeField] private float _minClickInterval = 0.03f;

        private UIDocument _uiDocument;
        private VisualElement _root;
        private VisualElement _lastHovered;
        private float _lastHoverTime = -999f;
        private float _lastClickTime = -999f;

        private void Awake()
        {
            _uiDocument = GetComponent<UIDocument>();
        }

        private void OnEnable()
        {
            Bind();
        }

        private void OnDisable()
        {
            Unbind();
        }

        private void Bind()
        {
            Unbind();

            if (_uiDocument == null || _uiDocument.rootVisualElement == null)
                return;

            _root = _uiDocument.rootVisualElement;
            _root.RegisterCallback<PointerOverEvent>(HandlePointerOver, TrickleDown.TrickleDown);
            _root.RegisterCallback<PointerLeaveEvent>(HandlePointerLeave);
            _root.RegisterCallback<ClickEvent>(HandleClick, TrickleDown.TrickleDown);
            _root.RegisterCallback<NavigationSubmitEvent>(HandleNavigationSubmit, TrickleDown.TrickleDown);
        }

        private void Unbind()
        {
            if (_root != null)
            {
                _root.UnregisterCallback<PointerOverEvent>(HandlePointerOver, TrickleDown.TrickleDown);
                _root.UnregisterCallback<PointerLeaveEvent>(HandlePointerLeave);
                _root.UnregisterCallback<ClickEvent>(HandleClick, TrickleDown.TrickleDown);
                _root.UnregisterCallback<NavigationSubmitEvent>(HandleNavigationSubmit, TrickleDown.TrickleDown);
                _root = null;
            }

            _lastHovered = null;
        }

        private void HandlePointerOver(PointerOverEvent evt)
        {
            Button button = FindButton(evt.target as VisualElement);
            if (button == null || !button.enabledInHierarchy)
            {
                _lastHovered = null;
                return;
            }

            if (button == _lastHovered || button.ClassListContains(SilentClass))
                return;

            _lastHovered = button;

            if (Time.unscaledTime - _lastHoverTime < _minHoverInterval)
                return;

            _lastHoverTime = Time.unscaledTime;
            PlayCue(_hoverCue);
        }

        private void HandlePointerLeave(PointerLeaveEvent evt)
        {
            _lastHovered = null;
        }

        private void HandleClick(ClickEvent evt)
        {
            TryPlayClick(evt.target as VisualElement);
        }

        private void HandleNavigationSubmit(NavigationSubmitEvent evt)
        {
            TryPlayClick(evt.target as VisualElement);
        }

        private void TryPlayClick(VisualElement target)
        {
            Button button = FindButton(target);
            if (button == null || !button.enabledInHierarchy || button.ClassListContains(SilentClass))
                return;

            if (Time.unscaledTime - _lastClickTime < _minClickInterval)
                return;

            _lastClickTime = Time.unscaledTime;

            AudioCue cue = _clickCue;
            if (button.ClassListContains(BackClass) && _backClickCue != null)
                cue = _backClickCue;
            else if (button.ClassListContains(ConfirmClass) && _confirmClickCue != null)
                cue = _confirmClickCue;

            PlayCue(cue);
        }

        private static Button FindButton(VisualElement element)
        {
            if (element == null)
                return null;

            return element as Button ?? element.GetFirstAncestorOfType<Button>();
        }

        private static void PlayCue(AudioCue cue)
        {
            if (cue == null || !GameServiceLocator.IsAvailable<IAudioService>())
                return;

            GameServiceLocator.Get<IAudioService>().PlayOneShot(cue);
        }
    }
}