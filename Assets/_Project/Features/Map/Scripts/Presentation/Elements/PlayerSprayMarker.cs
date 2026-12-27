using System;
using DG.Tweening;
using UnityEngine;

namespace Features.Map
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class PlayerSprayMarker : MonoBehaviour
    {
        private RectTransform _rectTransform;
        private Tween _moveTween;

        private RectTransform RectTransform => _rectTransform != null ? _rectTransform : (_rectTransform = (RectTransform)transform);

        public void SnapTo(Vector3 worldCenter)
        {
            CancelAnimation();

            RectTransform rt = RectTransform;
            if (rt.parent == null) return;

            Vector3 localPos = rt.parent.InverseTransformPoint(worldCenter);
            localPos.z = rt.localPosition.z;
            rt.localPosition = localPos;
        }

        public void MoveTo(Vector3 worldCenter, float duration, Action onComplete = null)
        {
            CancelAnimation();

            RectTransform rt = RectTransform;
            if (rt.parent == null) return;

            Vector3 localTarget = rt.parent.InverseTransformPoint(worldCenter);
            localTarget.z = rt.localPosition.z;

            _moveTween = rt.DOLocalMove(localTarget, duration)
                .SetEase(Ease.InOutSine)
                .OnComplete(() => onComplete?.Invoke());
        }

        public void CancelAnimation()
        {
            _moveTween?.Kill();
            _moveTween = null;
        }

        private void OnDestroy()
        {
            CancelAnimation();
        }
    }
}