using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Animation.Clips;

/// <summary>
/// Summarises the body layout and grip state for a creature, used by
/// the shared clip factories to generate species-appropriate animation clips.
/// </summary>
public sealed record PortableCreatureAnimationContext
{
    /// <summary>Number of non-severed arm pairs (count of UpperArm parts).</summary>
    public required int ArmCount { get; init; }

    /// <summary>Number of non-severed leg pairs (count of UpperLeg parts).</summary>
    public required int LegCount { get; init; }

    /// <summary>Number of tails.</summary>
    public required int TailCount { get; init; }

    /// <summary>Number of wings.</summary>
    public required int WingCount { get; init; }

    /// <summary>Number of heads.</summary>
    public required int HeadCount { get; init; }

    /// <summary>Number of hands available for gripping.</summary>
    public required int HandCount { get; init; }

    /// <summary>Current weapon grip style (None if unarmed).</summary>
    public required GripStyle Grip { get; init; }

    /// <summary>Side indexes of hands currently participating in the grip.</summary>
    public required IReadOnlyList<int> ParticipatingHandSideIndexes { get; init; }

    /// <summary>
    /// Builds a context from the creature's live body parts and an optional grip assessment.
    /// Only counts non-severed, non-organ parts.
    /// </summary>
    public static PortableCreatureAnimationContext FromBodyParts(
        IReadOnlyList<BodyPartComponent> parts,
        GripAssessment? grip = null)
    {
        var external = parts.Where(p => !p.IsSevered && !p.IsOrgan).ToList();

        return new PortableCreatureAnimationContext
        {
            ArmCount  = external.Count(p => p.PartType == BodyPartType.UpperArm),
            LegCount  = external.Count(p => p.PartType == BodyPartType.UpperLeg),
            TailCount = external.Count(p => p.PartType == BodyPartType.Tail),
            WingCount = external.Count(p => p.PartType == BodyPartType.Wing),
            HeadCount = external.Count(p => p.PartType == BodyPartType.Head),
            HandCount = external.Count(p => p.PartType == BodyPartType.Hand),
            Grip      = grip?.Style ?? GripStyle.None,
            ParticipatingHandSideIndexes = grip?.ParticipatingHandSideIndexes ?? [],
        };
    }
}
