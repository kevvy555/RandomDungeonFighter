using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.Godot.UI.Screens;

public static class AnatomyView
{
    public static bool IsBilateral(BodyPartType type) => type is BodyPartType.Shoulder or BodyPartType.UpperArm
        or BodyPartType.LowerArm or BodyPartType.Hand or BodyPartType.UpperLeg or BodyPartType.LowerLeg
        or BodyPartType.Foot or BodyPartType.Ear or BodyPartType.Eye or BodyPartType.Wing;

    public static string PartName(BodyPartComponent part)
    {
        var name = part.PartType switch
        {
            BodyPartType.UpperArm => "Upper arm", BodyPartType.LowerArm => "Forearm",
            BodyPartType.UpperLeg => "Thigh", BodyPartType.LowerLeg => "Lower leg",
            _ => part.PartType.ToString()
        };
        if (part.IsOrgan || !IsBilateral(part.PartType)) return name;
        if (!part.HasKnownSideIndex) return name + " (side unknown)";
        return (part.SideIndex == 0 ? "Left " : part.SideIndex == 1 ? "Right " : $"Side {part.SideIndex + 1} ") + name.ToLowerInvariant();
    }

    public static string Condition(BodyPartComponent part)
    {
        if (part.IsSevered) return "Severed";
        if (part.IsOrgan)
            return part.OrganHealth is { } health && float.IsFinite(health)
                ? $"Organ health {Math.Clamp(health, 0, 1):P0}" : "Organ health unavailable";
        return part.CurrentWound switch
        {
            WoundSeverity.None => "Healthy",
            WoundSeverity.Scratch => "Scratch",
            WoundSeverity.Cut => part.CutCount > 0 ? "Cut" : "Bruise",
            WoundSeverity.DeepWound => part.DeepWoundCount > 0 ? "Deep wound" : "Severe bruise",
            _ => part.CurrentWound.ToString()
        };
    }

    // Front view: the character's right is on the viewer's left.
    public static BodyPartComponent? FindSlot(IEnumerable<BodyPartComponent> parts, BodyPartType type, int? side = null)
    {
        var matches = parts.Where(p => !p.IsOrgan && p.PartType == type
            && (!side.HasValue || (p.HasKnownSideIndex && p.SideIndex == side.Value))).Take(2).ToArray();
        return matches.Length == 1 ? matches[0] : null;
    }
}
