using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Body;

/// <summary>
/// One-shot request for a blood burst particle effect at a combat hit site.
/// Accumulated by <see cref="Creatures.Monsters.MonsterService"/> each frame and consumed
/// by the rendering layer to spawn burst emitters.
/// </summary>
public readonly record struct HitBloodBurstRequest(
    float WorldX,
    float WorldY,
    int DepthLevel,
    int DungeonIndex,
    double DamageRatio,
    WoundSeverity WoundType,
    uint BloodColorPacked);
