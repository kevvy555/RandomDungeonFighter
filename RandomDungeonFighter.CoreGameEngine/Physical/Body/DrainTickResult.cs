using System;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Body;

/// <summary>
/// Per-frame snapshot of a single limb drain, consumed by the rendering layer
/// to update blood pool size and particle emission rate.
/// </summary>
public readonly record struct DrainTickResult(
    Guid LimbObjectId,
    float WorldX,
    float WorldY,
    int DepthLevel,
    int DungeonIndex,
    double LitresLostThisTick,
    double TotalDrainedLitres,
    double RemainingRatio,
    uint BloodColorPacked);
