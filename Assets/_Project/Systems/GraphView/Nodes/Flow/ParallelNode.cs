using System.Collections.Generic;

[NodeCategory("Flow")]
public class ParallelNode : CompositeNode
{
    public override string DisplayName => "Parallel";
    private List<State> childStates = new List<State>();

    public override void OnStart()
    {
        childStates.Clear();
        foreach (var child in children)
            childStates.Add(State.Running);
    }

    public override void OnStop() { }

    public override State OnUpdate()
    {
        bool anyFailed = false;
        bool allDone = true;

        for (int i = 0; i < children.Count; i++)
        {
            if (childStates[i] == State.Running)
                childStates[i] = children[i].Update();

            if (childStates[i] == State.Failure)
                anyFailed = true;
            if (childStates[i] == State.Running)
                allDone = false;
        }

        if (anyFailed) return State.Failure;
        return allDone ? State.Success : State.Running;
    }
}