using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

/// <summary>
/// Encodes the implicit anatomical parent-child hierarchy for body parts.
/// This is the <b>only</b> place the hierarchy exists - Core remains engine-agnostic
/// with a flat body-part list. The layout calculator uses these rules to build
/// the spatial tree and propagate animation down limb chains.
/// </summary>
public static class LimbHierarchyRules
{
    private static readonly Dictionary<BodyPartType, BodyPartType> ParentMap = new()
    {
        // Head attaches to Torso
        [BodyPartType.Head] = BodyPartType.Torso,

        // Head sub-parts
        [BodyPartType.Eye] = BodyPartType.Head,
        [BodyPartType.Ear] = BodyPartType.Head,
        [BodyPartType.Nose] = BodyPartType.Head,
        [BodyPartType.Antenna] = BodyPartType.Head,
        [BodyPartType.Mandible] = BodyPartType.Head,

        // Arm chain
        [BodyPartType.Shoulder] = BodyPartType.Torso,
        [BodyPartType.UpperArm] = BodyPartType.Torso,
        [BodyPartType.LowerArm] = BodyPartType.UpperArm,
        [BodyPartType.Hand] = BodyPartType.LowerArm,
        [BodyPartType.Finger] = BodyPartType.Hand,

        // Leg chain
        [BodyPartType.UpperLeg] = BodyPartType.Torso,
        [BodyPartType.LowerLeg] = BodyPartType.UpperLeg,
        [BodyPartType.Foot] = BodyPartType.LowerLeg,
        [BodyPartType.Toe] = BodyPartType.Foot,

        // Other appendages
        [BodyPartType.Tail] = BodyPartType.Torso,
        [BodyPartType.Wing] = BodyPartType.Torso,
    };

    private static readonly Dictionary<BodyPartType, List<BodyPartType>> ChildMap;

    static LimbHierarchyRules()
    {
        ChildMap = new Dictionary<BodyPartType, List<BodyPartType>>();
        foreach (var (child, parent) in ParentMap)
        {
            if (!ChildMap.TryGetValue(parent, out var list))
            {
                list = new List<BodyPartType>();
                ChildMap[parent] = list;
            }
            list.Add(child);
        }
    }

    /// <summary>
    /// Returns the parent body part type in the anatomical tree.
    /// Returns <c>null</c> for Torso (root) and for organ types.
    /// </summary>
    public static BodyPartType? GetParentType(BodyPartType partType)
    {
        return ParentMap.TryGetValue(partType, out var parent) ? parent : null;
    }

    /// <summary>True when <paramref name="partType"/> is Torso (the root of the anatomical tree).</summary>
    public static bool IsRootPart(BodyPartType partType) => partType == BodyPartType.Torso;

    /// <summary>
    /// Returns the direct child types that attach to <paramref name="partType"/>.
    /// Returns an empty list for leaf parts (Finger, Toe, Eye, etc.).
    /// </summary>
    public static IReadOnlyList<BodyPartType> GetChildTypes(BodyPartType partType)
    {
        return ChildMap.TryGetValue(partType, out var children)
            ? children
            : (IReadOnlyList<BodyPartType>)[];
    }

    /// <summary>
    /// Returns true if <paramref name="partType"/> is a known external part in the hierarchy.
    /// Organ types (Brain, Heart, etc.) return false.
    /// </summary>
    public static bool IsKnownExternalPart(BodyPartType partType)
    {
        return partType == BodyPartType.Torso || ParentMap.ContainsKey(partType);
    }
}
