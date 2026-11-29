using System;
using System.Collections.Generic;
using System.Globalization;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Arena;

/// <summary>
/// Armour grid toggle rules shared by the arena setup scene and the combat test tool.
/// </summary>
public static class ArenaArmourSetupPolicy
{
    public sealed record ArmourGridRow(BodyPartType PartType, string Label, bool SplitSides);

    public static readonly ArmourGridRow[] ArmourGridRows =
    {
        new(BodyPartType.Torso, "Torso", false),
        new(BodyPartType.Head, "Head", false),
        new(BodyPartType.Hand, "Hand", true),
        new(BodyPartType.Finger, "Finger", true),
        new(BodyPartType.UpperArm, "Upper Arm", true),
        new(BodyPartType.LowerArm, "Lower Arm", true),
        new(BodyPartType.UpperLeg, "Upper Leg", true),
        new(BodyPartType.LowerLeg, "Lower Leg", true),
        new(BodyPartType.Foot, "Foot", true),
    };

    public static string BuildToggleKey(BodyPartType bodyPart, int? sideIndex, string layer)
    {
        var sideToken = sideIndex.HasValue
            ? sideIndex.Value.ToString(CultureInfo.InvariantCulture)
            : "*";
        return string.Create(CultureInfo.InvariantCulture, $"{bodyPart}:{sideToken}:{layer}");
    }

    public static void ApplyDefaultArmourSelections(IDictionary<string, bool> toggles)
    {
        toggles[BuildToggleKey(BodyPartType.Torso, null, "Metal")] = true;
        toggles[BuildToggleKey(BodyPartType.Head, null, "Metal")] = true;
    }

    public static bool TryGetToggle(IReadOnlyDictionary<string, bool> toggles, BodyPartType bodyPart, int? side, string layer)
    {
        var key = BuildToggleKey(bodyPart, side, layer);
        return toggles.TryGetValue(key, out var enabled) && enabled;
    }

    public static Dictionary<string, ArenaArmourLayerSelection> BuildLayerSelectionsFromToggles(
        IReadOnlyDictionary<string, bool> toggles)
    {
        var result = new Dictionary<string, ArenaArmourLayerSelection>(StringComparer.Ordinal);
        foreach (var row in ArmourGridRows)
        {
            var sides = row.SplitSides ? new int?[] { 0, 1 } : new int?[] { null };
            foreach (var side in sides)
            {
                var cloth = TryGetToggle(toggles, row.PartType, side, "Cloth");
                var leather = TryGetToggle(toggles, row.PartType, side, "Leather");
                var metal = TryGetToggle(toggles, row.PartType, side, "Metal");
                if (!cloth && !leather && !metal)
                    continue;

                result[ArenaArmourConfig.BuildSelectionKey(row.PartType, side)] = new ArenaArmourLayerSelection(
                    Cloth: cloth,
                    Leather: leather,
                    Metal: metal);
            }
        }

        return result;
    }
}
