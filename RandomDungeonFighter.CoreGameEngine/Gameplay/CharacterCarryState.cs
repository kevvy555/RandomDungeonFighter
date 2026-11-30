using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>Existing carry-capacity and carried-mass policy formerly evaluated by the HUD.</summary>
public static class CharacterCarryState
{
    public static void Refresh(CreatureEntity character, Func<EntityId, ItemInstance?> resolve,
        IDerivedStatsService? derived, IDefinitionStore? definitions)
    {
        RefreshMass(character, id => derived is not null && definitions is not null && resolve(id) is { } item
            ? derived.ComputeItem(item, character, definitions).TotalMass : null);
    }

    public static void RefreshMass(CreatureEntity character, Func<EntityId, double?> resolveMass)
    {
        character.MaxCarryMass = character.Strength * 5.0;
        var ids = new HashSet<EntityId>(character.OwnedItemIds);
        if (character.MainHandItemId is { } held) ids.Add(held);
        var mass = 0.0;
        foreach (var id in ids)
            if (!character.HeldBodyParts.ContainsKey(id) && !character.ResourceChunks.ContainsKey(id))
                mass += resolveMass(id) ?? 0;
        foreach (var chunk in character.ResourceChunks.Values)
            mass += chunk.Mass;
        foreach (var limb in character.HeldBodyParts.Values)
            mass += limb.Mass;
        character.CurrentCarryMass = mass;
    }
}
