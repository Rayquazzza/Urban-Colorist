using UnityEngine;

[NodeCategory("Logic")]
public class DebugLogNode : ActionNode
{
    public override string DisplayName => "Debug Log";
    public string message;  
    public override void OnStart()
    {
        Debug.Log($"OnStart: {message}");
    }

    public override void OnStop()
    {
        Debug.Log($"OnStop: {message}");
    }

    public override State OnUpdate()
    {
        Debug.Log($"OnUpdate: {message}");
        return State.Success;
    }
}
