using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class CardView : VisualElement
{
    public Card Data { get; }

    public event Action<CardView> OnClicked;
    public event Action<CardView> OnDragStarted;
    public event Action<CardView, Vector2> OnDragging;
    public event Func<CardView, bool> OnDraggedUp;
    public event Action<CardView> OnDragCanceled;

    // --- RÉGLAGES VISUELS ---
    private float _selectedRaiseAmount = 50f;
    private float _selectionAnimDuration = 0.15f;

    private float _dragUpThreshold = 80f;
    private float _followSmoothTime = 0.08f;
    private float _returnDuration = 0.25f;

    private float _maxDragUpDistance = 220f;
    private float _maxDragDownDistance = 40f;
    private float _maxDragHorizontalDistance = 60f;

    private Color _lockedTintColor = new Color(0.5f, 0.5f, 0.5f, 1f);
    private Color _originalTintColor = Color.white;
    private float _lockedLowerAmount = 30f;
    private float _lockedAnimDuration = 0.25f;

    // --- ÉTAT ---
    private bool _isSelected;
    private bool _isDragging;
    private bool _isFollowing;
    private bool _isLocked;
    private bool _isDealing;
    private bool _pointerDown;
    private int _activePointerId = -1;

    private Vector2 _arrangedPosition;
    private float _arrangedRotation;

    private Vector2 _currentPosition;
    private float _currentRotation;
    private Vector2 _dragStartPointerPos;
    private Vector2 _dragTargetPosition;
    private Vector2 _dragVelocity;
    private float _dragRotationVelocity;

    private Vector2 _followVelocity;
    private float _followRotationVelocity;

    private const float DragStartThreshold = 5f;
    private IVisualElementScheduledItem _dragLoop;

    public bool IsSelected => _isSelected;

    public CardView(Card card, Sprite faceSprite)
    {
        Data = card;
        AddToClassList("card");

        style.position = Position.Absolute;
        style.unityBackgroundImageTintColor = _originalTintColor;

        SetSprite(faceSprite);

        RegisterCallback<PointerDownEvent>(OnPointerDown);
        RegisterCallback<PointerMoveEvent>(OnPointerMove);
        RegisterCallback<PointerUpEvent>(OnPointerUp);
        RegisterCallback<PointerCancelEvent>(OnPointerCancel);
    }

    public void SetSprite(Sprite sprite)
    {
        style.backgroundImage = sprite != null ? new StyleBackground(sprite) : StyleKeyword.Null;
    }

    public void SetArrangedTransform(Vector2 position, float rotationDegrees, bool animate, float duration)
    {
        _arrangedPosition = position;
        _arrangedRotation = rotationDegrees;

        if (_isDragging || _isFollowing || _isDealing) return;

        MoveTo(GetRestingPosition(), _arrangedRotation, animate ? duration : 0f, EasingMode.EaseOut);
    }

    private Vector2 GetRestingPosition()
    {
        Vector2 pos = _arrangedPosition;
        if (_isSelected) pos.y -= _selectedRaiseAmount;
        if (_isLocked) pos.y += _lockedLowerAmount;
        return pos;
    }

    public void SetSelected(bool selected)
    {
        if (_isSelected == selected) return;
        _isSelected = selected;

        if (_isDragging || _isFollowing || _isDealing) return;
        MoveTo(GetRestingPosition(), _arrangedRotation, _selectionAnimDuration, EasingMode.EaseOut);
    }

    public void SetLocked(bool locked)
    {
        if (_isLocked == locked) return;
        _isLocked = locked;

        if (_isDealing)
        {
            style.unityBackgroundImageTintColor = locked ? _lockedTintColor : _originalTintColor;
            return;
        }

        SetTransitionDuration(new[] { "translate", "rotate", "-unity-background-image-tint-color" }, _lockedAnimDuration, EasingMode.EaseOut);
        style.unityBackgroundImageTintColor = locked ? _lockedTintColor : _originalTintColor;

        if (_isDragging || _isFollowing) return;
        MoveTo(GetRestingPosition(), _arrangedRotation, _lockedAnimDuration, EasingMode.EaseOut);
    }

    // --- ANIMATION DE DISTRIBUTION (pilotée par HandPresenter) ---
    public void PrepareForDeal()
    {
        _isDealing = true;
        SetTransitionDuration(new[] { "translate", "rotate", "opacity", "-unity-background-image-tint-color" }, 0f, EasingMode.Linear);
        style.visibility = Visibility.Hidden;
        style.opacity = 0f;
        style.unityBackgroundImageTintColor = _isLocked ? _lockedTintColor : _originalTintColor;
    }

    public void BeginDeal(Vector2 startOffset, float startRotationOffset)
    {
        _isDealing = true;
        _currentPosition = GetRestingPosition() + startOffset;
        _currentRotation = _arrangedRotation + startRotationOffset;

        SetTransitionDuration(new[] { "translate", "rotate", "opacity" }, 0f, EasingMode.Linear);
        style.translate = new Translate(_currentPosition.x, _currentPosition.y, 0f);
        style.rotate = new Rotate(Angle.Degrees(_currentRotation));
        style.opacity = 0f;
        style.visibility = Visibility.Visible;
    }

    public void UpdateDeal(Vector2 startOffset, float startRotationOffset, float progress)
    {
        float eased = 1f - Mathf.Pow(1f - progress, 3f);
        Vector2 targetPos = GetRestingPosition();

        _currentPosition = targetPos + startOffset * (1f - eased);
        _currentRotation = _arrangedRotation + startRotationOffset * (1f - eased);

        style.translate = new Translate(_currentPosition.x, _currentPosition.y, 0f);
        style.rotate = new Rotate(Angle.Degrees(_currentRotation));
        style.opacity = Mathf.Clamp01(progress * 2.2f);
    }

    public void EndDeal()
    {
        if (!_isDealing) return;

        _isDealing = false;
        _currentPosition = GetRestingPosition();
        _currentRotation = _arrangedRotation;

        style.translate = new Translate(_currentPosition.x, _currentPosition.y, 0f);
        style.rotate = new Rotate(Angle.Degrees(_currentRotation));
        style.opacity = 1f;
        style.visibility = Visibility.Visible;
        style.unityBackgroundImageTintColor = _isLocked ? _lockedTintColor : _originalTintColor;
    }

    // --- SUIVI EN PILE (piloté par HandPresenter) ---
    public void BeginPileFollow()
    {
        if (_isDragging) return;

        _isFollowing = true;
        _followVelocity = Vector2.zero;
        _followRotationVelocity = 0f;
        SetTransitionDuration(new[] { "translate", "rotate" }, 0f, EasingMode.Linear);
    }

    public void UpdatePileFollow(Vector2 targetPos, float targetRotation, float smoothTime)
    {
        if (!_isFollowing) return;

        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        _currentPosition = Vector2.SmoothDamp(_currentPosition, targetPos, ref _followVelocity, smoothTime, Mathf.Infinity, dt);
        _currentRotation = Mathf.SmoothDampAngle(_currentRotation, targetRotation, ref _followRotationVelocity, smoothTime, Mathf.Infinity, dt);

        style.translate = new Translate(_currentPosition.x, _currentPosition.y, 0f);
        style.rotate = new Rotate(Angle.Degrees(_currentRotation));
    }

    public void EndPileFollow()
    {
        if (!_isFollowing) return;

        _isFollowing = false;
        MoveTo(GetRestingPosition(), _arrangedRotation, _returnDuration, EasingMode.EaseOutBack);
    }

    // --- CLIC & DRAG ---
    private void OnPointerDown(PointerDownEvent evt)
    {
        if (_isLocked || _isDealing || evt.button != 0) return;

        _pointerDown = true;
        _isDragging = false;
        _activePointerId = evt.pointerId;
        _dragStartPointerPos = evt.position;

        this.CapturePointer(_activePointerId);
        evt.StopPropagation();
    }

    private void OnPointerMove(PointerMoveEvent evt)
    {
        if (!_pointerDown || evt.pointerId != _activePointerId || _isLocked || _isDealing) return;

        Vector2 screenDelta = (Vector2)evt.position - _dragStartPointerPos;

        if (!_isDragging)
        {
            if (screenDelta.magnitude < DragStartThreshold) return;

            _isDragging = true;
            _dragTargetPosition = _currentPosition;
            _dragVelocity = Vector2.zero;
            _dragRotationVelocity = 0f;

            SetTransitionDuration(new[] { "translate", "rotate" }, 0f, EasingMode.Linear);
            OnDragStarted?.Invoke(this);

            _dragLoop = schedule.Execute(UpdateDrag).Every(1).StartingIn(0);
        }

        float clampedX = Mathf.Clamp(screenDelta.x, -_maxDragHorizontalDistance, _maxDragHorizontalDistance);
        float clampedY = Mathf.Clamp(screenDelta.y, -_maxDragUpDistance, _maxDragDownDistance);

        _dragTargetPosition = GetRestingPosition() + new Vector2(clampedX, clampedY);
    }

    private void OnPointerUp(PointerUpEvent evt)
    {
        if (!_pointerDown || evt.pointerId != _activePointerId) return;

        this.ReleasePointer(_activePointerId);
        _pointerDown = false;
        _activePointerId = -1;

        if (!_isDragging)
        {
            OnClicked?.Invoke(this);
            return;
        }

        StopDragLoop();
        _isDragging = false;

        float dragUpDistance = _dragStartPointerPos.y - evt.position.y;
        bool played = false;

        if (dragUpDistance >= _dragUpThreshold && OnDraggedUp != null)
        {
            played = OnDraggedUp.Invoke(this);
        }

        if (!played)
        {
            MoveTo(GetRestingPosition(), _arrangedRotation, _returnDuration, EasingMode.EaseOutBack);
            OnDragCanceled?.Invoke(this);
        }
    }

    private void OnPointerCancel(PointerCancelEvent evt)
    {
        if (!_pointerDown || evt.pointerId != _activePointerId) return;

        this.ReleasePointer(_activePointerId);
        StopDragLoop();
        _pointerDown = false;
        _isDragging = false;
        _activePointerId = -1;

        MoveTo(GetRestingPosition(), _arrangedRotation, _returnDuration, EasingMode.EaseOutBack);
        OnDragCanceled?.Invoke(this);
    }

    private void UpdateDrag()
    {
        if (!_isDragging) return;

        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        _currentPosition = Vector2.SmoothDamp(_currentPosition, _dragTargetPosition, ref _dragVelocity, _followSmoothTime, Mathf.Infinity, dt);
        _currentRotation = Mathf.SmoothDampAngle(_currentRotation, 0f, ref _dragRotationVelocity, _followSmoothTime, Mathf.Infinity, dt);

        style.translate = new Translate(_currentPosition.x, _currentPosition.y, 0f);
        style.rotate = new Rotate(Angle.Degrees(_currentRotation));

        OnDragging?.Invoke(this, _currentPosition);
    }

    private void StopDragLoop()
    {
        _dragLoop?.Pause();
        _dragLoop = null;
    }

    private void MoveTo(Vector2 targetPos, float targetRotation, float duration, EasingMode easing)
    {
        _currentPosition = targetPos;
        _currentRotation = targetRotation;

        SetTransitionDuration(new[] { "translate", "rotate" }, duration, easing);
        style.translate = new Translate(targetPos.x, targetPos.y, 0f);
        style.rotate = new Rotate(Angle.Degrees(targetRotation));
    }

    private void SetTransitionDuration(string[] properties, float duration, EasingMode easing)
    {
        var props = new List<StylePropertyName>(properties.Length);
        var durations = new List<TimeValue>(properties.Length);
        var timings = new List<EasingFunction>(properties.Length);

        foreach (string prop in properties)
        {
            props.Add(new StylePropertyName(prop));
            durations.Add(new TimeValue(duration, TimeUnit.Second));
            timings.Add(new EasingFunction(easing));
        }

        style.transitionProperty = props;
        style.transitionDuration = durations;
        style.transitionTimingFunction = timings;
    }
}