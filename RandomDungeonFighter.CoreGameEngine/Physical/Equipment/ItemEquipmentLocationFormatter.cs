using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

/// <summary>
/// Builds ASCII UI labels describing where on a creature an item is equipped (held or worn).
/// </summary>
public static class ItemEquipmentLocationFormatter
{
    /// <summary>
    /// Returns a comma-separated list of body locations where <paramref name="itemId"/> is held
    /// in a hand or listed in <see cref="BodyPartComponent.WornItems"/>, or <see langword="null"/>
    /// when the item is not equipped anywhere on the creature.
    /// </summary>
    /// <remarks>
    /// One label is emitted per distinct body part. Multiple wear layers on the same part still
    /// produce a single label. When the same <see cref="BodyPartType"/> appears on more than one
    /// part (e.g. two hands), labels are disambiguated with a 1-based side suffix derived from
    /// <see cref="BodyPartComponent.SideIndex"/> (e.g. Hand 1, Hand 2).
    /// </remarks>
    public static string? FormatLocations(CreatureEntity? creature, EntityId itemId)
    {
        if (creature is null)
            return null;

        var byPart = new Dictionary<EntityId, (BodyPartType PartType, int SideIndex)>();

        foreach (var part in creature.BodyParts)
        {
            if (part.IsSevered)
                continue;

            if (part.PartType == BodyPartType.Hand && part.HeldItemId == itemId)
                byPart[part.ComponentId] = (part.PartType, part.SideIndex);

            foreach (var worn in part.WornItems)
            {
                if (worn.ItemId == itemId)
                {
                    byPart[part.ComponentId] = (part.PartType, part.SideIndex);
                    break;
                }
            }
        }

        if (byPart.Count == 0)
            return null;

        var typeGroups = byPart.Values
            .GroupBy(t => t.PartType.ToString(), StringComparer.Ordinal)
            .ToList();

        var needsSideSuffix = new HashSet<string>(
            typeGroups.Where(g => g.Count() > 1).Select(g => g.Key),
            StringComparer.Ordinal);

        var labels = new List<string>(byPart.Count);
        foreach (var (_, tuple) in byPart.OrderBy(kv => kv.Value.PartType.ToString(), StringComparer.Ordinal)
                     .ThenBy(kv => kv.Value.SideIndex)
                     .ThenBy(kv => kv.Key.Value))
        {
            var typeName = tuple.PartType.ToString();
            var label = needsSideSuffix.Contains(typeName)
                ? $"{typeName} {tuple.SideIndex + 1}"
                : typeName;
            labels.Add(label);
        }

        labels.Sort(StringComparer.Ordinal);
        return string.Join(", ", labels);
    }
}
