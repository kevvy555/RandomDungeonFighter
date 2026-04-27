using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

internal enum CompactBodyRegion
{
    Head,
    LeftShoulder,
    RightShoulder,
    LeftUpperArm,
    RightUpperArm,
    LeftLowerArm,
    RightLowerArm,
    LeftHand,
    RightHand,
    /// <summary>Single front torso hit target (maps to torso body part).</summary>
    Torso,
    LeftUpperLeg,
    RightUpperLeg,
    LeftLowerLeg,
    RightLowerLeg,
    LeftFoot,
    RightFoot
}

internal sealed class CompactBodyRegionState
{
    public required CompactBodyRegion Region { get; init; }
    public CompactBodyPartStateSnapshot? PrimaryPart { get; init; }
    public IReadOnlyList<CompactBodyPartStateSnapshot> ExpandableParts { get; init; } = Array.Empty<CompactBodyPartStateSnapshot>();
    public Color RenderColor { get; init; }
    public bool IsSelectable => PrimaryPart is not null;
    public bool SupportsExpansion => ExpandableParts.Count > 0;
}

internal static class CompactBodySilhouetteMapper
{
    /// <summary>Outermost armour layer that still has durability, or null if none.</summary>
    internal static CompactArmourLayerSnapshot? GetOutermostIntactArmourLayer(CompactBodyPartStateSnapshot part)
    {
        if (part.ArmourLayers.Count == 0)
            return null;
        for (var i = part.ArmourLayers.Count - 1; i >= 0; i--)
        {
            if (!part.ArmourLayers[i].IsDestroyed)
                return part.ArmourLayers[i];
        }

        return null;
    }

    public static IReadOnlyDictionary<CompactBodyRegion, CompactBodyRegionState> Build(
        CompactCombatConditionSnapshot snapshot)
    {
        var map = new Dictionary<CompactBodyRegion, CompactBodyRegionState>();

        map[CompactBodyRegion.Head] = BuildState(snapshot, CompactBodyRegion.Head, BodyPartType.Head, 0);
        map[CompactBodyRegion.LeftShoulder] = BuildState(snapshot, CompactBodyRegion.LeftShoulder, BodyPartType.Shoulder, 0);
        map[CompactBodyRegion.RightShoulder] = BuildState(snapshot, CompactBodyRegion.RightShoulder, BodyPartType.Shoulder, 1);
        map[CompactBodyRegion.LeftUpperArm] = BuildState(snapshot, CompactBodyRegion.LeftUpperArm, BodyPartType.UpperArm, 0);
        map[CompactBodyRegion.RightUpperArm] = BuildState(snapshot, CompactBodyRegion.RightUpperArm, BodyPartType.UpperArm, 1);
        map[CompactBodyRegion.LeftLowerArm] = BuildState(snapshot, CompactBodyRegion.LeftLowerArm, BodyPartType.LowerArm, 0);
        map[CompactBodyRegion.RightLowerArm] = BuildState(snapshot, CompactBodyRegion.RightLowerArm, BodyPartType.LowerArm, 1);
        map[CompactBodyRegion.LeftHand] = BuildState(snapshot, CompactBodyRegion.LeftHand, BodyPartType.Hand, 0);
        map[CompactBodyRegion.RightHand] = BuildState(snapshot, CompactBodyRegion.RightHand, BodyPartType.Hand, 1);
        map[CompactBodyRegion.LeftUpperLeg] = BuildState(snapshot, CompactBodyRegion.LeftUpperLeg, BodyPartType.UpperLeg, 0);
        map[CompactBodyRegion.RightUpperLeg] = BuildState(snapshot, CompactBodyRegion.RightUpperLeg, BodyPartType.UpperLeg, 1);
        map[CompactBodyRegion.LeftLowerLeg] = BuildState(snapshot, CompactBodyRegion.LeftLowerLeg, BodyPartType.LowerLeg, 0);
        map[CompactBodyRegion.RightLowerLeg] = BuildState(snapshot, CompactBodyRegion.RightLowerLeg, BodyPartType.LowerLeg, 1);
        map[CompactBodyRegion.LeftFoot] = BuildState(snapshot, CompactBodyRegion.LeftFoot, BodyPartType.Foot, 0);
        map[CompactBodyRegion.RightFoot] = BuildState(snapshot, CompactBodyRegion.RightFoot, BodyPartType.Foot, 1);

        var torso = FindByTypeAndSide(snapshot.BodyPartStates, BodyPartType.Torso, 0);
        map[CompactBodyRegion.Torso] = BuildStateFromPart(snapshot, CompactBodyRegion.Torso, torso);

        return map;
    }

    private static CompactBodyRegionState BuildState(
        CompactCombatConditionSnapshot snapshot,
        CompactBodyRegion region,
        BodyPartType type,
        int side)
    {
        var part = FindByTypeAndSide(snapshot.BodyPartStates, type, side);
        return BuildStateFromPart(snapshot, region, part);
    }

    private static CompactBodyRegionState BuildStateFromPart(
        CompactCombatConditionSnapshot snapshot,
        CompactBodyRegion region,
        CompactBodyPartStateSnapshot? part)
    {
        // Fingers and toes are separate clickable parts below the silhouette, not expand-in-place targets.
        return new CompactBodyRegionState
        {
            Region = region,
            PrimaryPart = part,
            ExpandableParts = Array.Empty<CompactBodyPartStateSnapshot>(),
            RenderColor = GetRenderColorForPart(snapshot, part)
        };
    }

    private static CompactBodyPartStateSnapshot? FindByTypeAndSide(
        IReadOnlyList<CompactBodyPartStateSnapshot> parts,
        BodyPartType type,
        int side)
    {
        var match = parts
            .Where(p => p.PartType == type && p.SideIndex == side)
            .OrderBy(p => p.InstanceOrdinalWithinType)
            .ThenBy(p => p.BodyPartId.Value)
            .FirstOrDefault();

        if (match is not null)
            return match;

        return parts.FirstOrDefault(p => p.PartType == type);
    }

    /// <summary>Wound/armour tint used for silhouette regions and per-digit part buttons.</summary>
    internal static Color GetRenderColorForPart(
        CompactCombatConditionSnapshot snapshot,
        CompactBodyPartStateSnapshot? part)
    {
        if (part is null)
            return new Color(50, 60, 70, 120);

        Color baseColor;
        if (!part.IsPresent)
        {
            baseColor = new Color(20, 20, 20, 180);
        }
        else if (part.IsSevered)
        {
            baseColor = new Color(30, 30, 30, 220);
        }
        else
        {
            baseColor = BaseColorForWoundState(part.WorstVisibleWoundState);
        }

        if (part.WasRecentlyHit)
            baseColor = Blend(baseColor, new Color(240, 210, 80), 0.38f);

        return baseColor;
    }

    private static Color Blend(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        var inv = 1f - t;
        return new Color(
            (byte)(a.R * inv + b.R * t),
            (byte)(a.G * inv + b.G * t),
            (byte)(a.B * inv + b.B * t),
            (byte)(a.A * inv + b.A * t));
    }

    /// <summary>Base tint for bare skin / no armour (legend and <see cref="GetRenderColorForPart"/>).</summary>
    internal static Color BaseColorForWoundState(CompactBodyPartVisibleState state) =>
        state switch
        {
            CompactBodyPartVisibleState.Healthy => new Color(210, 175, 145),
            CompactBodyPartVisibleState.Scratch => new Color(185, 115, 115),
            CompactBodyPartVisibleState.Cut => new Color(165, 70, 70),
            CompactBodyPartVisibleState.DeepWound => new Color(125, 35, 35),
            CompactBodyPartVisibleState.Severed => new Color(30, 30, 30, 220),
            CompactBodyPartVisibleState.Missing => new Color(20, 20, 20, 180),
            _ => new Color(210, 175, 145)
        };

    /// <summary>Base tint when the part wears armour (legend and <see cref="GetRenderColorForPart"/>).</summary>
    internal static Color BaseColorForArmourState(CompactArmourState state) =>
        state switch
        {
            CompactArmourState.Intact => new Color(65, 65, 70),
            CompactArmourState.Damaged => new Color(95, 95, 105),
            CompactArmourState.Broken => new Color(135, 135, 145),
            CompactArmourState.Destroyed => new Color(70, 70, 75),
            CompactArmourState.Absent => new Color(55, 55, 62),
            _ => new Color(70, 70, 75)
        };
}
