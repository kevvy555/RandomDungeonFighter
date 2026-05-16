namespace RandomDungeonFighter.CoreGameEngine.Combat.Motion;

/// <summary>
/// Built-in melee attack identifiers. Maps to <see cref="AttackMotionScripts"/> entries.
/// </summary>
public enum AttackId
{
    Forward = 0,
    Side = 1,
    Whirl = 2,
    /// <summary>Mining swing: raise from upper-right, drive weapon forward into wall.</summary>
    MiningAngled = 3,
    /// <summary>Mining swing: arms lift overhead, push weapon straight out toward wall.</summary>
    MiningOverhead = 4
}
