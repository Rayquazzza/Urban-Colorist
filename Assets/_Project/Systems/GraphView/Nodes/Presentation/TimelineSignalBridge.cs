using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

public sealed class TimelineSignalBridge : MonoBehaviour, INotificationReceiver
{
    private BlackBoard _activeBlackBoard;

    public void Setup(BlackBoard blackBoard)
    {
        _activeBlackBoard = blackBoard;
    }

    public void OnNotify(Playable origin, INotification notification, object context)
    {
        if (_activeBlackBoard == null) return;
        if (notification is not SignalEmitter emitter || emitter.asset == null) return;

        string key = $"signal_{emitter.asset.name}_count";
        int count = _activeBlackBoard.GetValue<int>(key);
        _activeBlackBoard.SetValue(key, count + 1);
    }
}