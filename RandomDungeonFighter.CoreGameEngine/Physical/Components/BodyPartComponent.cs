using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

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

    // ── Organ Containment ───────────────────────────────────────────────

    /// <summary>
    /// ComponentId of the parent body part that contains this organ.
    /// <see langword="null"/> for root external parts (Head, Torso, etc.).
    /// Set for organ body parts to link them to the containing external part.
    /// </summary>
    public Guid? ParentBodyPartId { get; set; }

    /// <summary>
    /// ComponentIds of organs contained within this body part.
    /// Empty for parts that have no organs (or for organ parts themselves).
    /// </summary>
    public List<Guid> ChildOrganIds { get; set; } = new();

    /// <summary>
    /// Health of this organ (0.0 = destroyed, 1.0 = healthy).
    /// <see langword="null"/> for non-organ body parts.
    /// </summary>
    public float? OrganHealth { get; set; }

    /// <summary>
    /// Organ type identifier (e.g. "Heart", "Brain", "Lung").
    /// <see langword="null"/> for non-organ body parts.
    /// </summary>
    public string? OrganType { get; set; }

    // ── Equipment ───────────────────────────────────────────────────────

    /// <summary>
    /// Items currently worn on this body part, ordered by layer index.
    /// Empty for parts that cannot wear equipment or have nothing equipped.
    /// Wear capability is validated by <see cref="EquipService"/> using species data.
    /// </summary>
    public List<WornItemEntry> WornItems { get; set; } = new();

    /// <summary>
    /// Entity ID of the item currently held by this body part.
    /// Only meaningful for holdable body parts (e.g. Hand).
    /// <see langword="null"/> when not holding anything.
    /// </summary>
    public EntityId? HeldItemId { get; set; }

    /// <summary>
    /// Accuracy penalty for aimed strikes targeting this body part.
    /// Populated from species definition <see cref="Species.SpeciesDefinition.AimedStrikePenalties"/>.
    /// 0.0 = no penalty, higher = harder to target precisely.
    /// </summary>
    public float AimedStrikePenalty { get; set; }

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
    /// True when the wound on this part was caused by blunt damage.
    /// Blunt wounds below Severed produce no blood loss (bruising instead of cuts).
    /// Set by the damage pipeline when a wound is applied.
    /// </summary>
    public bool IsBluntWound { get; set; }

    /// <summary>
    /// Multiplier applied to the base bleed rate for this part type.
    /// High-blood-flow parts (legs = 2.0) bleed faster than small extremities (fingers = 0.1).
    /// </summary>
    public double BleedRateMultiplier { get; init; } = 1.0;

    /// <summary>
    /// Active bleed rate in units of blood-volume per second.
    /// Zero when unwounded. Computed from wound severity and <see cref="BleedRateMultiplier"/>.
    /// Blunt wounds below Severed produce no blood loss (bruising does not bleed).
    /// Rates are calibrated so that with realistic body mass (~1050 kg/m3 flesh density) and
    /// typical orc blood volume (~5.5 litres) an untreated Cut is survivable for many minutes,
    /// a DeepWound becomes critical over 2-5 minutes, and a Severed limb is fatal within
    /// 1-3 minutes depending on the part's BleedRateMultiplier.
    /// </summary>
    public double ActiveBleedRate
    {
        get
        {
            // Blunt wounds below Severed produce no blood loss (bruising, not open wounds)
            if (IsBluntWound && CurrentWound < WoundSeverity.Severed)
                return 0.0;

            return CurrentWound switch
            {
                WoundSeverity.None      => 0.0,
                WoundSeverity.Scratch   => 0.0,                           // scratches don't bleed
                WoundSeverity.Cut       => 0.003 * BleedRateMultiplier,   // slow bleed
                WoundSeverity.DeepWound => 0.015 * BleedRateMultiplier,   // moderate bleed
                WoundSeverity.Severed   => 0.05  * BleedRateMultiplier,   // heavy bleed
                _                       => 0.0
            };
        }
    }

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
