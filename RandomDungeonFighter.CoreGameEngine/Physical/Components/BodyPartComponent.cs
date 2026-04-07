using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Components;

/// <summary>
/// A physical body part on any creature (player or monster).
/// Extends <see cref="ComponentObject"/> with wound state, bleed mechanics,
/// joint type, and tissue composition.
/// Dimensions (Width/Height/Depth) feed into <see cref="PhysicalBase.Mass"/>,
/// which drives blood volume and hit-location weighting.
/// </summary>
public sealed class BodyPartComponent : ComponentObject
{
    // ── Anatomy ──────────────────────────────────────────────────────────

    /// <summary>The anatomical role of this part.</summary>
    public BodyPartType PartType { get; init; }

    /// <summary>How this part attaches to its parent in the skeleton.</summary>
    public JointType JointType { get; init; } = JointType.Fixed;

    /// <summary>Tissue layers present in this part (skin/flesh/bone). Used in future wound-depth logic.</summary>
    public IReadOnlyList<BodyPartTissue> Tissues { get; init; } = new List<BodyPartTissue> { BodyPartTissue.Skin, BodyPartTissue.Flesh };

    /// <summary>Whether this part can regenerate naturally over time.</summary>
    public bool CanRegenerate { get; init; } = true;

    // ── Rendering ───────────────────────────────────────────────────────

    /// <summary>
    /// Content path template for this body part's sprite (e.g. "Sprites/Orc/HeadAndShoulders").
    /// Null uses the renderer's hardcoded fallback paths.
    /// Populated from <see cref="Species.BodyPartSlotTemplate.SpritePathTemplate"/> at generation time.
    /// </summary>
    public string? SpritePathTemplate { get; init; }

    // ── Wound State ───────────────────────────────────────────────────────

    /// <summary>Current wound severity on this part. Drives active bleed rate.</summary>
    public WoundSeverity CurrentWound { get; set; } = WoundSeverity.None;

    /// <summary>
    /// Multiplier applied to the base bleed rate for this part type.
    /// High-blood-flow parts (legs = 2.0) bleed faster than small extremities (fingers = 0.1).
    /// </summary>
    public double BleedRateMultiplier { get; init; } = 1.0;

    /// <summary>
    /// Active bleed rate in units of blood-volume per second.
    /// Zero when unwounded. Computed from wound severity and <see cref="BleedRateMultiplier"/>.
    /// Rates are tuned so that with realistic body mass (~1050 kg/m3 flesh density)
    /// a single Cut bleeds slowly (minutes to death) while a Severed limb is critical
    /// (30-90 seconds depending on the part).
    /// </summary>
    public double ActiveBleedRate => CurrentWound switch
    {
        WoundSeverity.None      => 0.0,
        WoundSeverity.Scratch   => 0.0,                          // scratches don't bleed
        WoundSeverity.Cut       => 0.01 * BleedRateMultiplier,   // slow bleed — survivable for minutes
        WoundSeverity.DeepWound => 0.05 * BleedRateMultiplier,   // moderate bleed — dangerous within 1-2 min
        WoundSeverity.Severed   => 0.15 * BleedRateMultiplier,   // heavy bleed — critical, 30-90 sec
        _                       => 0.0
    };

    /// <summary>True when this body part has been completely severed from the creature.</summary>
    public bool IsSevered => CurrentWound == WoundSeverity.Severed;

    public BodyPartComponent(
        EntityId componentId,
        DefinitionId definitionId,
        BodyPartType partType,
        double width,
        double height,
        double depth,
        Func<DefinitionId, double>? densityResolver = null)
        : base(componentId, definitionId)
    {
        PartType = partType;
        Width = width;
        Height = height;
        Depth = depth;
        DensityResolver = densityResolver;
    }
}
