using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Body;

/// <summary>
/// Per-body-part bleed source data for rendering drip emitters.
/// </summary>
public readonly record struct CreatureBodyPartBleedSnapshot(
    EntityId BodyPartId,
    BodyPartType PartType,
    int SideIndex,
    BodyPartType SourcePartType,
    int SourceSideIndex,
    float WorldX,
    float WorldY,
    double BleedRateLitresPerSec,
    int CutCount,
    int DeepWoundCount,
    bool IsSevered);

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
    uint BloodColorPacked,
    IReadOnlyList<CreatureBodyPartBleedSnapshot> BodyPartBleeds);
