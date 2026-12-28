using UnityEngine;

[NodeCategory("Flow")]
public class SequencerNode : CompositeNode
{
    public override string DisplayName => "Sequencer";
    int current;
    public override void OnStart()
    {
        current = 0;
    }

    public override void OnStop()
    {
        
    }

    public override State OnUpdate()
    {
        var child = children[current];
        switch(child.Update())
        {
            case State.Running:
                return State.Running;
            case State.Failure:
                return State.Failure;
            case State.Success:
                current++;
                break;
        }

        return current == children.Count ? State.Success : State.Running;
    }


}
