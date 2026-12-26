using UnityEngine;


[NodeCategory("Flow")]
public class WaitNode : ActionNode
{
    public float duration = 1;
    float startTime;

    public override void OnStart()
    {
       startTime = Time.time;   
    }

    public override void OnStop()
    {
        
    }

    public override State OnUpdate()
    {
        if(Time.time - startTime >= duration)
        {
            return State.Success;
        }
        else
        {
            return State.Running;
        }
    }

    
}
