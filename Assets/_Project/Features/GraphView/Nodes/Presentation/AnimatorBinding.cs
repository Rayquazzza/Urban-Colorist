using System;
using UnityEngine;

[Serializable]
public class AnimatorBinding : BlackboardBinding
{
    public string unitKey = "caster";
    public string blackboardKey = "caster_animator";

    public override void Bind(BlackBoard blackBoard)
    {
        if (blackBoard.TryGetValue<GameObject>(unitKey, out var unit))
            blackBoard.SetValue(blackboardKey, unit.GetComponentInChildren<Animator>());
    }
}