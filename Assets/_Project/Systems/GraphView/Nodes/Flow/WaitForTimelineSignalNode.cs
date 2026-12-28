using UnityEngine.Timeline;

public class WaitForTimelineSignalNode : DecoratorNode
{
    public override string DisplayName => "Wait For Timeline Signal";
    public SignalAsset expectedSignal;
    public int occurrence = 1;

    public override void OnStart() { }
    public override void OnStop() { }

    public override State OnUpdate()
    {
        if (expectedSignal == null) return State.Failure;

        string key = $"signal_{expectedSignal.name}_count";
        if (blackBoard.TryGetValue<int>(key, out var count) && count >= occurrence)
            return child.Update();

        return State.Running;
    }
}