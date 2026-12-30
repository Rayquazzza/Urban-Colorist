using UnityEngine;

[NodeCategory("Combat")]
public class DealDamageNode : ActionNode
{
    public override string DisplayName => "Deal Damage";

    [Tooltip("Multiplicateur sur les dégâts de base (ex: 0.5 pour un coup sur 2)")]
    public float damageMultiplier = 1f;

    [Tooltip("Si >= 0, remplace les dégâts de base de la main ou du pattern")]
    public int overrideDamage = -1;

    public override void OnStart() { }
    public override void OnStop() { }

    public override State OnUpdate()
    {
        if (!blackBoard.TryGetValue(CombatBlackboardKeys.BattleManager, out BattleManager battleManager) ||
            !blackBoard.TryGetValue(CombatBlackboardKeys.Target, out IBattler target))
        {
            Debug.LogWarning("DealDamageNode : battle_manager ou target manquant dans le Blackboard.");
            return State.Failure;
        }

        int baseDamage = overrideDamage >= 0
            ? overrideDamage
            : blackBoard.GetValue<int>(CombatBlackboardKeys.Damage);

        int finalDamage = Mathf.RoundToInt(baseDamage * damageMultiplier);
        battleManager.ApplyDamage(target, finalDamage);

        return State.Success;
    }
}