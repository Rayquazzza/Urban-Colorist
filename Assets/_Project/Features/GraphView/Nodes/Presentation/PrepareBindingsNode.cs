using System.Collections.Generic;
using UnityEngine;

[NodeCategory("Présentation/Timeline")]
public class PrepareBindingsNode : ActionNode
{
    public override string DisplayName => "Setup Bindings";
    //[SerializeReference]
    //public List<BlackboardBinding> bindings = new List<BlackboardBinding>();

    public override void OnStart()
    {
        //foreach (var binding in bindings)
        //    binding?.Bind(blackBoard);
    }
    public override void OnStop() { }
    public override State OnUpdate() => State.Success;
}