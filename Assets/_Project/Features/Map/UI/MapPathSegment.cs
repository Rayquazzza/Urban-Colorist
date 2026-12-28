using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Features.Map
{
    [RequireComponent(typeof(Image))]
    public sealed class MapPathSegment : MonoBehaviour
    {
        private static readonly int ProgressProp = Shader.PropertyToID("_Progress");

        [SerializeField] private int _fromNodeIndex;
        [SerializeField] private float _revealDuration = 0.6f;

        private Material _runtimeMaterial;
        private Tween _tween;

        public int FromNodeIndex => _fromNodeIndex;

        private void Awake()
        {
            Image image = GetComponent<Image>();
            // Clone le material pour animer chaque fleche independamment
            _runtimeMaterial = new Material(image.material);
            image.material = _runtimeMaterial;
        }

        public void SetInstant(bool revealed)
        {
            _tween?.Kill();
            _runtimeMaterial.SetFloat(ProgressProp, revealed ? 1f : 0f);
        }

        public void PlayReveal(Action onComplete = null)
        {
            _tween?.Kill();
            _runtimeMaterial.SetFloat(ProgressProp, 0f);

            _tween = DOTween.To(
                    () => _runtimeMaterial.GetFloat(ProgressProp),
                    v => _runtimeMaterial.SetFloat(ProgressProp, v),
                    1f,
                    _revealDuration)
                .SetEase(Ease.InOutSine)
                .OnComplete(() => onComplete?.Invoke());
        }

        private void OnDestroy()
        {
            _tween?.Kill();
            if (_runtimeMaterial != null)
                Destroy(_runtimeMaterial);
        }
    }
}