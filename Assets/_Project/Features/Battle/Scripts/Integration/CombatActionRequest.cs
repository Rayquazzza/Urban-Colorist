public sealed class CombatActionRequest
{
    public BattleManager BattleManager { get; }
    public IBattler Caster { get; }
    public IBattler Target { get; }
    public int Damage { get; }
    public Schematic Schematic { get; }
    public bool IsPlayerAction { get; }

    public CombatActionRequest(
        BattleManager battleManager,
        IBattler caster,
        IBattler target,
        int damage,
        Schematic schematic,
        bool isPlayerAction)
    {
        BattleManager = battleManager;
        Caster = caster;
        Target = target;
        Damage = damage;
        Schematic = schematic;
        IsPlayerAction = isPlayerAction;
    }
}