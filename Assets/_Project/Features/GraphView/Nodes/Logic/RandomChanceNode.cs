using UnityEngine;

[NodeCategory("Logique")]
public class RandomChanceNode : DecoratorNode
{
    [Range(0f, 1f)] public float chance = 1f;

    public override void OnStart() { }
    public override void OnStop() { }

    public override State OnUpdate()
    {
        return Random.value > chance ? State.Failure : child.Update();
    }
}