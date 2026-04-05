using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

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
    double MaxTotalHeight);
