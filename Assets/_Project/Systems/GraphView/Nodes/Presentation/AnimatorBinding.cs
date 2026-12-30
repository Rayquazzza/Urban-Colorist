using System;
using UnityEngine;

[Serializable]
public class AnimatorBinding : BlackboardBinding
{
    public string unitKey = "caster_go"; // aligner avec CombatBlackboardKeys.CasterObject
    public string blackboardKey = "caster_animator";

    public override void Bind(BlackBoard blackBoard)
    {
        if (!blackBoard.TryGetValue<GameObject>(unitKey, out var unit) || unit == null)
        {
            Debug.LogWarning($"[AnimatorBinding] Aucun GameObject trouvé pour la clé '{unitKey}'.");
            return;
        }

        var animator = unit.GetComponentInChildren<Animator>();
        if (animator == null)
        {
            Debug.LogWarning($"[AnimatorBinding] Aucun Animator trouvé sur '{unit.name}'.");
            return;
        }

        blackBoard.SetValue(blackboardKey, animator);
    }
}