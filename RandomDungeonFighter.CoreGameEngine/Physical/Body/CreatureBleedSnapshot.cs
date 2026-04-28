using System;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Body;

/// <summary>
/// Per-frame snapshot of a bleeding creature's state, consumed by the rendering layer
/// to drive wound-based drip particle emitters and blood pool growth.
/// </summary>
public readonly record struct CreatureBleedSnapshot(
    EntityId CreatureId,
    float WorldX,
    float WorldY,
    int DepthLevel,
    int DungeonIndex,
    double TotalBleedRateLitresPerSec,
    int TotalCutCount,
    int TotalDeepWoundCount,
    bool HasSeveredStump,
    uint BloodColorPacked);
