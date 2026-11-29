using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using Shared = RandomDungeonFighter.CoreGameEngine.Animation.AnatomicalHierarchy;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

/// <summary>Compatibility facade over the shared anatomical hierarchy.</summary>
public static class LimbHierarchyRules
{
    public static BodyPartType? GetParentType(BodyPartType type) => Shared.GetParentType(type);
    public static bool IsRootPart(BodyPartType type) => Shared.IsRootPart(type);
    public static IReadOnlyList<BodyPartType> GetChildTypes(BodyPartType type) => Shared.GetChildTypes(type);
    public static bool IsKnownExternalPart(BodyPartType type) => Shared.IsKnownExternalPart(type);
}
