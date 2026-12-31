using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Timeline;

namespace Features.Battle
{
    public sealed class GraffitiVFXPresenter : MonoBehaviour
    {
        [Header("Références")]
        [SerializeField] private GraffitiVFXRig _rig;
        [SerializeField] private SuitColorPalette _suitPalette;

        [Header("Ancres optionnelles (joueur)")]
        [SerializeField] private Transform _playerSpawnAnchor;
        [SerializeField] private Transform _enemyHitAnchor;
        [SerializeField] private Vector3 _fallbackAnchorOffset = new Vector3(0f, 1.2f, 0f);

        [Header("Signaux Timeline")]
        [SerializeField] private SignalAsset _dissolveSignal;
        [SerializeField] private SignalAsset _popSignal;
        [SerializeField] private SignalAsset _launchSignal;
        [SerializeField] private SignalAsset _impactSignal;

        private TimelineSignalBridge _signalBridge;

        public void Bind(TimelineSignalBridge signalBridge)
        {
            Unbind();
            _signalBridge = signalBridge;
            if (_signalBridge != null)
                _signalBridge.OnSignalReceived += HandleSignal;
        }

        public void Unbind()
        {
            if (_signalBridge != null)
            {
                _signalBridge.OnSignalReceived -= HandleSignal;
                _signalBridge = null;
            }
            _rig?.Hide();
        }

        public void Prepare(
            IReadOnlyList<Sprite> layerSprites,
            IReadOnlyList<Card> playedCards,
            GameObject casterObject,
            GameObject targetObject,
            bool isPlayerAction,
            float dissolveDurationOverride = 0f,
            float flightDurationOverride = 0f)
        {
            if (_rig == null || layerSprites == null || layerSprites.Count == 0)
            {
                _rig?.Hide();
                return;
            }

            Vector3 startPos = isPlayerAction && _playerSpawnAnchor != null
                ? _playerSpawnAnchor.position
                : (casterObject != null ? casterObject.transform.position + _fallbackAnchorOffset : Vector3.zero);

            Vector3 targetPos = isPlayerAction && _enemyHitAnchor != null
                ? _enemyHitAnchor.position
                : (targetObject != null ? targetObject.transform.position + _fallbackAnchorOffset : startPos);

            List<Color> colors = _suitPalette != null
                ? _suitPalette.ResolveColors(playedCards)
                : new List<Color>();

            _rig.Configure(
                layerSprites,
                colors,
                startPos,
                targetPos,
                dissolveDurationOverride,
                flightDurationOverride);
        }

        public void ResetRig() => _rig?.Hide();

        private void OnDestroy() => Unbind();

        private void HandleSignal(SignalAsset signal)
        {
            if (signal == null || _rig == null) return;

            if (signal == _dissolveSignal)
                _rig.PlayDissolve();
            else if (signal == _popSignal)
                _rig.PlayPop();
            else if (signal == _launchSignal)
                _rig.PlayLaunch();
            else if (signal == _impactSignal)
                _rig.TriggerImpact();
        }
    }
}