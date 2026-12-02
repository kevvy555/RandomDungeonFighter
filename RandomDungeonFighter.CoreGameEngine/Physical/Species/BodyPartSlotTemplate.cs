using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Species;

/// <summary>
/// Template describing one slot of body-part within a <see cref="SpeciesDefinition"/>.
/// Controls how many instances of this part type are generated, their dimension ranges,
/// bleed multiplier, and tissue layers.
/// Sub-parts are supported recursively (stub for MVP — e.g. head containing eye slots).
/// </summary>
public sealed record BodyPartSlotTemplate(
    /// <summary>Anatomical role of this slot (e.g. Head, UpperLeg).</summary>
    BodyPartType PartType,

    /// <summary>Minimum number of this part on the body (e.g. 2 for legs).</summary>
    int MinCount,

    /// <summary>Maximum number of this part on the body (e.g. 2 for legs, 100 for centipede).</summary>
    int MaxCount,

    // ── Dimension ranges ────────────────────────────────────────────
    double MinWidth,
    double MaxWidth,
    double MinHeight,
    double MaxHeight,
    double MinDepth,
    double MaxDepth,

    // ── Material / bleed ────────────────────────────────────────────
    /// <summary>
    /// Override material for this part.
    /// When null the species-level <see cref="SpeciesDefinition.DefaultBodyMaterialId"/> is used.
    /// </summary>
    DefinitionId? MaterialOverride,

    /// <summary>
    /// Multiplier applied to base bleed rate.
    /// High-flow parts (legs = 2.0) bleed faster; small extremities (fingers = 0.1) slower.
    /// </summary>
    double BleedRateMultiplier,

    /// <summary>Tissue layers present in this part. Used in future wound-depth logic.</summary>
    IReadOnlyList<BodyPartTissue> Tissues,

    /// <summary>
    /// Optional sprite path template for this part (e.g. "{SpeciesPrefix}HeadAndShoulders").
    /// Null uses the renderer's fallback.
    /// </summary>
    string? SpritePathTemplate = null,

    /// <summary>
    /// Recursive sub-part templates (e.g. head contains eye/ear slots).
    /// Stub for MVP — generation recurses but sub-parts are kept on the flat body-part list.
    /// </summary>
    IReadOnlyList<BodyPartSlotTemplate>? SubParts = null,

    /// <summary>
    /// Optional articulation constraint for this body part's joint.
    /// When null, the animation system uses unconstrained rotation or falls back to
    /// <see cref="JointConstraint.HumanoidDefaults"/> where appropriate.
    /// </summary>
    JointConstraint? JointConstraint = null)
{
    /// <summary>Repeated bilateral parts share dimensions by pair. Set false
    /// for explicitly asymmetric or individually variable repeated anatomy.</summary>
    public bool SharePairedDimensions { get; init; } = true;

    /// <summary>Optional native physical joint limits; legacy constraints remain separate.</summary>
    public NativeJointLimits? NativeLimits { get; init; }
}
