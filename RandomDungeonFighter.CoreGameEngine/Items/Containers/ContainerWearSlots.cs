using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Items.Containers;

/// <summary>
/// Reads container wear slot priority from part definitions.
/// </summary>
public static class ContainerWearSlots
{
    public static bool TryGetWearSlots(
        ItemInstance item,
        IDefinitionStore definitionStore,
        out IReadOnlyList<BodyPartType> slots)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(definitionStore);

        slots = Array.Empty<BodyPartType>();
        if (!item.Parts.TryGetValue(item.RootPartId, out var rootPart) || rootPart.Compartment is null)
            return false;

        if (!definitionStore.TryGetPart(rootPart.DefinitionId, out var partDef)
            || partDef.WearableOnBodyParts is null
            || partDef.WearableOnBodyParts.Count == 0)
            return false;

        slots = partDef.WearableOnBodyParts;
        return true;
    }

    public static bool IsWearableContainer(ItemInstance item, IDefinitionStore? definitionStore)
    {
        if (definitionStore is null)
            return false;

        return TryGetWearSlots(item, definitionStore, out _);
    }
}
