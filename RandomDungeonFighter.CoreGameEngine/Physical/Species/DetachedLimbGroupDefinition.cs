using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Species;

/// <summary>
/// Data-driven definition of a detached limb assembly label for a species.
/// Used to name severed composite drops (for example: full arm, partial arm, hand).
/// </summary>
public sealed record DetachedLimbGroupDefinition(
    string GroupId,
    string DisplayName,
    BodyPartType RootPartType,
    IReadOnlyList<BodyPartType> IncludedPartTypes);

