using UnityEngine;

public class RootNode : Node
{
    public override string DisplayName => "Root";
    public Node child;
    public override void OnStart()
    {
        
    }

    public override void OnStop()
    {
       
    }

    public override State OnUpdate()
    {
        return child.Update();
    }

    public override Node Clone()
    {
        RootNode node = Instantiate(this);
        node.child = child.Clone();
        return node;
    }
}
