using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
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

    /// <summary>
    /// Blood volume contained in this body part (litres), derived from part mass.
    /// Used to subtract from creature blood on severance and to drive severed-limb drain effects.
    /// </summary>
    public double BloodVolumeLitres => Mass * BloodState.BloodVolumePerKg;

    /// <summary>Tissue layers present in this part (skin/flesh/bone). Used in future wound-depth logic.</summary>
    public IReadOnlyList<BodyPartTissue> Tissues { get; init; } = new List<BodyPartTissue> { BodyPartTissue.Skin, BodyPartTissue.Flesh };

    /// <summary>Whether this part can regenerate naturally over time.</summary>
    public bool CanRegenerate { get; init; } = true;

    /// <summary>
    /// Identifies which side of the body this part belongs to for symmetric distribution.
    /// 0-based index: for a humanoid with 2 arms, left arm = 0, right arm = 1.
    /// Unpaired parts (Head, Torso) default to 0. Sub-parts inherit their parent's SideIndex.
    /// </summary>
    public int SideIndex { get; set; }

    // ── Organ Containment ───────────────────────────────────────────────

    /// <summary>
    /// True when this body part is an internal organ (Brain, Heart, Lung, etc.).
    /// Organs are reached only via WoundDepthStep organ rolls — they cannot be
    /// selected as direct hit targets and cannot be severed.
    /// </summary>
    public bool IsOrgan => ParentBodyPartId.HasValue;

    /// <summary>
    /// True when this body part can physically be severed by a high-damage hit.
    /// Organs and the Torso are never severable.
    /// </summary>
    public bool CanBeSevered => !IsOrgan
        && PartType != BodyPartType.Torso;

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
    /// Removes all worn entries that reference the specified item ID.
    /// Returns the number of removed entries.
    /// </summary>
    public int RemoveWornItemsByItemId(EntityId itemId)
        => WornItems.RemoveAll(w => w.ItemId == itemId);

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
    // Wounds are tracked as independent counts per severity type.
    // Each hit adds +1 to the appropriate wound type — wounds do not escalate.
    // Severing is threshold-based: a single hit must exceed the part's mass × sever threshold.

    /// <summary>Number of scratch wounds on this part. Cosmetic — no blood loss.</summary>
    public int ScratchCount { get; set; }

    /// <summary>Number of cut wounds on this part. Each contributes to bleed rate.</summary>
    public int CutCount { get; set; }

    /// <summary>Number of deep wounds on this part. Each contributes significant bleed rate.</summary>
    public int DeepWoundCount { get; set; }

    /// <summary>
    /// Number of blunt-force cut-equivalent wounds (bruises). Do not produce blood loss.
    /// Tracked separately so blunt impacts are visible but don't bleed.
    /// </summary>
    public int BluntCutCount { get; set; }

    /// <summary>
    /// Number of blunt-force deep-wound-equivalent wounds (severe bruises). Do not produce blood loss.
    /// </summary>
    public int BluntDeepWoundCount { get; set; }

    /// <summary>True when this body part has been completely severed from the creature.</summary>
    public bool IsSevered { get; set; }

    /// <summary>
    /// Computed highest wound severity for backward compatibility.
    /// Returns the most severe wound state based on counts and severed flag.
    /// </summary>
    public WoundSeverity CurrentWound
    {
        get
        {
            if (IsSevered) return WoundSeverity.Severed;
            if (DeepWoundCount > 0 || BluntDeepWoundCount > 0) return WoundSeverity.DeepWound;
            if (CutCount > 0 || BluntCutCount > 0) return WoundSeverity.Cut;
            if (ScratchCount > 0) return WoundSeverity.Scratch;
            return WoundSeverity.None;
        }
        set
        {
            // Legacy setter for deserialization backward compatibility.
            // Translates the old single-severity model into the new count model.
            switch (value)
            {
                case WoundSeverity.Severed:
                    IsSevered = true;
                    break;
                case WoundSeverity.DeepWound:
                    if (DeepWoundCount == 0) DeepWoundCount = 1;
                    break;
                case WoundSeverity.Cut:
                    if (CutCount == 0) CutCount = 1;
                    break;
                case WoundSeverity.Scratch:
                    if (ScratchCount == 0) ScratchCount = 1;
                    break;
                case WoundSeverity.None:
                    break;
            }
        }
    }

    /// <summary>
    /// Multiplier applied to the base bleed rate for this part type.
    /// High-blood-flow parts (legs = 2.0) bleed faster than small extremities (fingers = 0.1).
    /// </summary>
    public double BleedRateMultiplier { get; init; } = 1.0;

    /// <summary>
    /// When <see cref="IsSevered"/> is set by <see cref="Combat.SeveranceService"/>, stores the
    /// species <c>SeveranceBleedRates</c> value (litres per second) for this <see cref="PartType"/>.
    /// 0 means no species entry was used; <see cref="ActiveBleedRate"/> then falls back to a
    /// legacy default stump rate. This is the field <see cref="Physical.Body.BleedService"/> sums.
    /// </summary>
    public double AppliedSeveranceBleedLitresPerSec { get; set; }

    /// <summary>
    /// Active bleed rate in units of blood-volume per second.
    /// When not severed: only non-blunt cuts and deep wounds produce blood loss.
    /// When severed: species severance rate (or legacy default) plus the same wound terms on the stump.
    /// Scratches and blunt wounds produce no blood loss.
    /// </summary>
    public double ActiveBleedRate
    {
        get
        {
            // Only non-blunt cuts and deep wounds produce blood loss (same on living tissue and stumps)
            var woundBleed = CutCount * 0.003 + DeepWoundCount * 0.015;

            if (IsSevered)
            {
                // Authoritative: species data from SeveranceService; legacy when no data was applied
                var severance = AppliedSeveranceBleedLitresPerSec > 0.0
                    ? AppliedSeveranceBleedLitresPerSec
                    : 0.05;
                return (severance + woundBleed) * BleedRateMultiplier;
            }

            return woundBleed * BleedRateMultiplier;
        }
    }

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

    /// <summary>
    /// Attaches or replaces the material density resolver used for <see cref="Physical.PhysicalBase.Mass"/>.
    /// Call after deserialising body parts without a resolver (otherwise <see cref="Physical.PhysicalBase.Density"/> is zero and mass is zero).
    /// </summary>
    public void AttachDensityResolver(Func<DefinitionId, double> densityResolver)
    {
        ArgumentNullException.ThrowIfNull(densityResolver);
        DensityResolver = densityResolver;
    }
}
