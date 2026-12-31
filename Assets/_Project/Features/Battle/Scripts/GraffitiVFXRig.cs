using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

public sealed class GraffitiVFXRig : MonoBehaviour
{
    [Header("Couches (de l'arrière vers l'avant)")]
    [SerializeField] private SpriteRenderer[] _layers;
    [SerializeField] private Material _sharedDissolveMaterial;
    [SerializeField] private string _dissolvePropertyName = "_DissolveAmount";
    [Tooltip("Laisse vide si le shader multiplie par SpriteRenderer.color. Sinon indique la propriété (ex. _BaseColor).")]
    [SerializeField] private string _tintColorPropertyName = "";

    [Header("Dissolve & Vol (valeurs par défaut)")]
    [Min(0.01f), SerializeField] private float _defaultDissolveDuration = 0.6f;
    [Min(0.1f), SerializeField] private float _defaultFlightSpeed = 20f;
    [SerializeField] private bool _autoImpactOnArrival = true;

    [Header("Pop & Snap")]
    [Min(0.01f), SerializeField] private float _popDuration = 0.15f;
    [SerializeField] private Vector3 _squashMultiplier = new Vector3(1.25f, 0.75f, 1f);
    [SerializeField] private Vector3 _stretchMultiplier = new Vector3(0.85f, 1.35f, 1f);

    [Header("Impact")]
    [SerializeField] private GameObject _impactVFXPrefab;

    private MaterialPropertyBlock[] _propertyBlocks;
    private int _dissolvePropId;
    private int _tintPropId;
    private bool _hasTintProp;

    private Vector3 _baseScale;
    private Vector3 _startPos;
    private Vector3 _targetPos;
    private float _dissolveDuration;
    private float _flightDuration;
    private float _currentDissolve;
    private int _activeLayerCount;
    private bool _isConfigured;
    private bool _impactTriggered;

    private Tween _dissolveTween;
    private Tween _popTween;
    private Tween _flightTween;

    private void Awake()
    {
        _baseScale = transform.localScale;
        _dissolvePropId = Shader.PropertyToID(_dissolvePropertyName);
        _hasTintProp = !string.IsNullOrWhiteSpace(_tintColorPropertyName);
        if (_hasTintProp)
            _tintPropId = Shader.PropertyToID(_tintColorPropertyName);

        _propertyBlocks = new MaterialPropertyBlock[_layers.Length];

        for (int i = 0; i < _layers.Length; i++)
        {
            _propertyBlocks[i] = new MaterialPropertyBlock();
            if (_layers[i] == null) continue;

            if (_sharedDissolveMaterial != null)
                _layers[i].sharedMaterial = _sharedDissolveMaterial;

            _layers[i].enabled = false;
        }
    }

    private void OnDestroy() => KillTweens();

    public void Configure(
        IReadOnlyList<Sprite> layerSprites,
        IReadOnlyList<Color> cardColors,
        Vector3 startWorldPos,
        Vector3 targetWorldPos,
        float dissolveDurationOverride = 0f,
        float flightDurationOverride = 0f)
    {
        KillTweens();

        _startPos = startWorldPos;
        _targetPos = targetWorldPos;
        _dissolveDuration = dissolveDurationOverride > 0f ? dissolveDurationOverride : _defaultDissolveDuration;

        float distance = Vector3.Distance(_startPos, _targetPos);
        _flightDuration = flightDurationOverride > 0f
            ? flightDurationOverride
            : Mathf.Max(0.05f, distance / Mathf.Max(0.1f, _defaultFlightSpeed));

        transform.position = _startPos;
        transform.localScale = _baseScale;
        _currentDissolve = 0f;
        _activeLayerCount = 0;
        _impactTriggered = false;

        int spriteCount = layerSprites != null ? layerSprites.Count : 0;
        int colorCount = cardColors != null ? cardColors.Count : 0;

        for (int i = 0; i < _layers.Length; i++)
        {
            SpriteRenderer sr = _layers[i];
            if (sr == null) continue;

            bool active = i < spriteCount && layerSprites[i] != null;
            sr.enabled = false; // affiché dès PlayDissolve() pour éviter un flash à 0
            if (!active) continue;

            _activeLayerCount++;
            sr.sprite = layerSprites[i];

            Color tint = colorCount > 0 ? cardColors[i % colorCount] : Color.white;
            ApplyLayerTint(i, tint);
            ApplyLayerDissolve(i, 0f);
        }

        _isConfigured = _activeLayerCount > 0;
    }

    public void PlayDissolve()
    {
        if (!_isConfigured) return;

        _dissolveTween?.Kill();
        SetLayersVisible(true);
        SetDissolveProgress(0f);

        _dissolveTween = DOTween.To(
            () => _currentDissolve,
            SetDissolveProgress,
            1f,
            _dissolveDuration).SetEase(Ease.Linear);
    }

    public void PlayPop()
    {
        if (!_isConfigured) return;

        SetLayersVisible(true);
        _popTween?.Kill();

        Vector3 squashed = Vector3.Scale(_baseScale, _squashMultiplier);
        Vector3 stretched = Vector3.Scale(_baseScale, _stretchMultiplier);

        float phase = _popDuration * 0.4f;
        float settle = _popDuration * 0.6f;

        _popTween = DOTween.Sequence()
            .Append(transform.DOScale(squashed, phase).SetEase(Ease.OutQuad))
            .Append(transform.DOScale(stretched, phase).SetEase(Ease.OutBack))
            .Append(transform.DOScale(_baseScale, settle).SetEase(Ease.OutQuad));
    }

    public void PlayLaunch()
    {
        if (!_isConfigured) return;

        SetLayersVisible(true);
        _flightTween?.Kill();

        _flightTween = transform
            .DOMove(_targetPos, _flightDuration)
            .SetEase(Ease.InQuad)
            .OnComplete(() =>
            {
                if (_autoImpactOnArrival)
                    TriggerImpact();
            });
    }

    public void TriggerImpact()
    {
        if (!_isConfigured || _impactTriggered) return;

        _impactTriggered = true;
        Hide();

        if (_impactVFXPrefab != null)
            Instantiate(_impactVFXPrefab, _targetPos, Quaternion.identity);
    }

    public void Hide()
    {
        KillTweens();
        _isConfigured = false;
        _activeLayerCount = 0;
        if (transform) transform.localScale = _baseScale;

        for (int i = 0; i < _layers.Length; i++)
        {
            if (_layers[i] != null)
                _layers[i].enabled = false;
        }
    }

    private void SetLayersVisible(bool visible)
    {
        for (int i = 0; i < _layers.Length; i++)
        {
            if (_layers[i] != null && _layers[i].sprite != null && i < _activeLayerCount)
                _layers[i].enabled = visible;
        }
    }

    private void SetDissolveProgress(float progress)
    {
        _currentDissolve = Mathf.Clamp01(progress);
        for (int i = 0; i < _layers.Length; i++)
        {
            if (_layers[i] != null && _layers[i].sprite != null && i < _activeLayerCount)
                ApplyLayerDissolve(i, _currentDissolve);
        }
    }

    private void ApplyLayerDissolve(int index, float amount)
    {
        SpriteRenderer sr = _layers[index];
        MaterialPropertyBlock mpb = _propertyBlocks[index];
        sr.GetPropertyBlock(mpb);
        mpb.SetFloat(_dissolvePropId, amount);
        sr.SetPropertyBlock(mpb);
    }

    private void ApplyLayerTint(int index, Color tint)
    {
        SpriteRenderer sr = _layers[index];
        if (!_hasTintProp)
        {
            sr.color = tint;
            return;
        }

        sr.color = Color.white;
        MaterialPropertyBlock mpb = _propertyBlocks[index];
        sr.GetPropertyBlock(mpb);
        mpb.SetColor(_tintPropId, tint);
        sr.SetPropertyBlock(mpb);
    }

    private void KillTweens()
    {
        _dissolveTween?.Kill();
        _popTween?.Kill();
        _flightTween?.Kill();
    }
}