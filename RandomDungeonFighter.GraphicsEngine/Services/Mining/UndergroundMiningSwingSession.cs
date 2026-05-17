using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;

namespace RandomDungeonFighter.GraphicsEngine.Services.Mining;

internal enum UndergroundMiningSwingPhase
{
    Striking,
    Recovering,
}

/// <summary>
/// Tracks an in-progress underground mining swing (per-frame contact until hit or miss).
/// </summary>
internal sealed class UndergroundMiningSwingSession
{
    public required UndergroundMiningSwingPhase Phase { get; set; }
    public required AttackId MiningAttackId { get; init; }
    public required float AttackSpeedScale { get; init; }
    public required Character Character { get; init; }
    public required ItemInstance Weapon { get; init; }
    public required ICreatureStats Wielder { get; init; }
    public required float Interval { get; init; }
    public required GripStyle GripStyle { get; init; }
    public required int ParticipatingHandCount { get; init; }
    public bool DamageResolved { get; set; }
}
