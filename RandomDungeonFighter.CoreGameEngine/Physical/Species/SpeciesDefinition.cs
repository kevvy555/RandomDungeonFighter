using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Species;

/// <summary>
/// Data-driven definition of a creature species' body layout.
/// Describes what body parts a species has, their size ranges, and the default material.
/// Used by <see cref="SpeciesBodyGenerator"/> to procedurally generate body instances.
/// </summary>
public sealed record SpeciesDefinition(
    /// <summary>Unique species identifier (e.g. "human", "orc").</summary>
    string SpeciesId,

    /// <summary>Display name shown in HUD / species selection.</summary>
    string DisplayName,

    /// <summary>Templates for each type of body part this species has.</summary>
    IReadOnlyList<BodyPartSlotTemplate> BodyPartSlots,

    /// <summary>Default body material used when a slot does not override the material.</summary>
    DefinitionId DefaultBodyMaterialId,

    /// <summary>Minimum total standing height (metres) for this species.</summary>
    double MinTotalHeight,

    /// <summary>Maximum total standing height (metres) for this species.</summary>
    double MaxTotalHeight)
{
    /// <summary>Number of hands this species has (default 2 for humanoids).</summary>
    public int HandCount { get; init; } = 2;

    /// <summary>Internal organs carried by this species.</summary>
    public List<OrganDefinition>? Organs { get; init; }

    /// <summary>Per-body-part wear/hold capabilities for this species.</summary>
    public Dictionary<BodyPartType, BodyPartWearCapability>? WearCapabilities { get; init; }

    /// <summary>Per-body-part bleed rate on severance (units per second).</summary>
    public Dictionary<BodyPartType, float>? SeveranceBleedRates { get; init; }

    /// <summary>Per-body-part aimed-strike accuracy penalties.</summary>
    public Dictionary<BodyPartType, float>? AimedStrikePenalties { get; init; }

    /// <summary>
    /// Data-driven detached limb group naming rules used when composite limb chains are severed.
    /// </summary>
    public IReadOnlyList<DetachedLimbGroupDefinition>? DetachedLimbGroups { get; init; }
}
