using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Features.Map
{
    [RequireComponent(typeof(Button))]
    [RequireComponent(typeof(RectTransform))]
    public sealed class MapNodeView : MonoBehaviour
    {
        [SerializeField] private int _nodeIndex;
        [SerializeField] private Image _backgroundImage;
        [SerializeField] private Image _iconImage;
        [SerializeField] private TextMeshProUGUI _label;

        [Header("State Visuals")]
        [SerializeField] private Color _lockedColor = new Color(0.6f, 0.6f, 0.6f, 0.7f);
        [SerializeField] private Color _availableColor = Color.white;
        [SerializeField] private Color _clearedColor = new Color(0.95f, 0.2f, 0.3f, 1f);
        [SerializeField] private float _availableScale = 1.08f;

        private Button _button;
        private RectTransform _rectTransform;
        private MapNodeType _nodeType = MapNodeType.Battle;
        private Tween _revealTween;

        public int NodeIndex => _nodeIndex;
        public MapNodeState CurrentState { get; private set; } = MapNodeState.Locked;
        public RectTransform RectTransform => _rectTransform != null ? _rectTransform : (_rectTransform = (RectTransform)transform);

        public event Action<int> OnClicked;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _rectTransform = (RectTransform)transform;
            _button.onClick.AddListener(HandleClick);
        }

        private void OnDestroy()
        {
            _revealTween?.Kill();
            if (_button != null)
                _button.onClick.RemoveListener(HandleClick);
        }

        public void Bind(MapNodeData data)
        {
            if (data == null)
            {
                _nodeType = MapNodeType.Battle;
                if (_label != null) _label.text = string.Empty;
                if (_iconImage != null)
                {
                    _iconImage.sprite = null;
                    _iconImage.enabled = false;
                }
                return;
            }

            _nodeType = data.NodeType;

            if (_label != null)
                _label.text = data.DisplayName;

            if (_iconImage != null)
            {
                _iconImage.sprite = data.Icon;
                _iconImage.enabled = data.Icon != null;
            }
        }

        public void SetState(MapNodeState state)
        {
            _revealTween?.Kill();
            CurrentState = state;

            if (_button == null)
                _button = GetComponent<Button>();

            if (_nodeType == MapNodeType.Start)
            {
                _button.interactable = false;
                if (_backgroundImage != null)
                    _backgroundImage.color = _availableColor;
                transform.localScale = Vector3.one;
                return;
            }

            _button.interactable = state == MapNodeState.Available;

            if (_backgroundImage != null)
            {
                _backgroundImage.color = state switch
                {
                    MapNodeState.Available => _availableColor,
                    MapNodeState.Cleared => _clearedColor,
                    _ => _lockedColor
                };
            }

            float scale = state == MapNodeState.Available ? _availableScale : 1f;
            transform.localScale = new Vector3(scale, scale, 1f);
        }

        public void PrepareHiddenForReveal()
        {
            _revealTween?.Kill();
            CurrentState = MapNodeState.Locked;

            if (_button == null)
                _button = GetComponent<Button>();

            _button.interactable = false;
            transform.localScale = Vector3.zero;
        }

        public void PlayRevealAsAvailable(float duration = 0.35f)
        {
            _revealTween?.Kill();
            CurrentState = MapNodeState.Available;

            if (_button == null)
                _button = GetComponent<Button>();

            _button.interactable = true;

            if (_backgroundImage != null)
                _backgroundImage.color = _availableColor;

            transform.localScale = Vector3.zero;
            _revealTween = transform
                .DOScale(new Vector3(_availableScale, _availableScale, 1f), duration)
                .SetEase(Ease.OutBack);
        }

        private void HandleClick()
        {
            if (CurrentState == MapNodeState.Available)
                OnClicked?.Invoke(_nodeIndex);
        }
    }
}