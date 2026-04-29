using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Body;

/// <summary>
/// Core-side external body-part hierarchy used for severance cascade and stump-source resolution.
/// </summary>
public static class BodyPartHierarchyRules
{
    private static readonly Dictionary<BodyPartType, BodyPartType?> ParentByType = new()
    {
        [BodyPartType.Head] = BodyPartType.Torso,
        [BodyPartType.Shoulder] = BodyPartType.Torso,
        [BodyPartType.UpperArm] = BodyPartType.Shoulder,
        [BodyPartType.LowerArm] = BodyPartType.UpperArm,
        [BodyPartType.Hand] = BodyPartType.LowerArm,
        [BodyPartType.Finger] = BodyPartType.Hand,
        [BodyPartType.UpperLeg] = BodyPartType.Torso,
        [BodyPartType.LowerLeg] = BodyPartType.UpperLeg,
        [BodyPartType.Foot] = BodyPartType.LowerLeg,
        [BodyPartType.Toe] = BodyPartType.Foot,
        [BodyPartType.Tail] = BodyPartType.Torso,
        [BodyPartType.Wing] = BodyPartType.Torso,
        [BodyPartType.Ear] = BodyPartType.Head,
        [BodyPartType.Eye] = BodyPartType.Head,
        [BodyPartType.Nose] = BodyPartType.Head,
        [BodyPartType.Antenna] = BodyPartType.Head,
        [BodyPartType.Mandible] = BodyPartType.Head,
        [BodyPartType.Torso] = null,
    };

    private static readonly Dictionary<BodyPartType, IReadOnlyList<BodyPartType>> ChildrenByType = BuildChildren();

    public static BodyPartType? GetParentType(BodyPartType partType)
        => ParentByType.TryGetValue(partType, out var parent) ? parent : null;

    public static IReadOnlyList<BodyPartType> GetChildTypes(BodyPartType partType)
        => ChildrenByType.TryGetValue(partType, out var children) ? children : [];

    private static Dictionary<BodyPartType, IReadOnlyList<BodyPartType>> BuildChildren()
    {
        var map = new Dictionary<BodyPartType, List<BodyPartType>>();
        foreach (var kvp in ParentByType)
        {
            if (!kvp.Value.HasValue)
                continue;
            if (!map.TryGetValue(kvp.Value.Value, out var list))
            {
                list = new List<BodyPartType>();
                map[kvp.Value.Value] = list;
            }
            list.Add(kvp.Key);
        }

        var result = new Dictionary<BodyPartType, IReadOnlyList<BodyPartType>>();
        foreach (var kvp in map)
            result[kvp.Key] = kvp.Value;
        return result;
    }
}

