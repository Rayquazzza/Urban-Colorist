using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

public sealed class TimelineSignalBridge : MonoBehaviour, INotificationReceiver
{
    private BlackBoard _activeBlackBoard;

    public event Action<SignalAsset> OnSignalReceived;

    public void Setup(BlackBoard blackBoard)
    {
        _activeBlackBoard = blackBoard;
    }

    public void OnNotify(Playable origin, INotification notification, object context)
    {
        if (notification is not SignalEmitter emitter || emitter.asset == null) return;

        if (_activeBlackBoard != null)
        {
            string key = $"signal_{emitter.asset.name}_count";
            int count = _activeBlackBoard.GetValue<int>(key);
            _activeBlackBoard.SetValue(key, count + 1);
        }

        OnSignalReceived?.Invoke(emitter.asset);
    }
}