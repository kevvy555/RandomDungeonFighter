using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
namespace RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

/// <summary>
/// Builds pickup menus and handles acquisition for dead monster corpses.
/// </summary>
public sealed class CorpsePickupChoiceProvider : IPickupChoiceProvider
{
    private const string KeyPrefix = "key:";
    private const string ChunkPrefix = "chunk:";
    private const string WornPrefix = "worn:";

    public bool TryBuildMenu(PickupChoiceContext context, out PickupChoiceMenu menu)
    {
        menu = new PickupChoiceMenu(Array.Empty<PickupChoiceEntry>());
        if (context.MonsterService is null || context.CorpseListIndex < 0)
            return false;

        var corpses = context.MonsterService.DeadMonsters;
        if (context.CorpseListIndex >= corpses.Count)
            return false;

        var corpse = corpses[context.CorpseListIndex];
        if (!corpse.IsActive)
            return false;

        if (!PickupTileBounds.IsPlayerWithinCorpseLootRange(
                context.PlayerLocalX,
                context.PlayerLocalY,
                corpse.X,
                corpse.Y,
                context.PlayerSegmentX,
                context.PlayerSegmentY,
                context.SegmentSizeTiles))
            return false;

        var entries = new List<PickupChoiceEntry>();

        if (corpse.CarriedKeyId is { } keyId)
        {
            var keyItem = context.CharacterService.ItemStorage.GetItem(keyId);
            var name = keyItem is not null && !string.IsNullOrWhiteSpace(keyItem.Name)
                ? keyItem.Name
                : "Dungeon Key";
            entries.Add(new PickupChoiceEntry($"{KeyPrefix}{keyId.Value}", name));
        }

        var chunkIndex = 0;
        foreach (var chunk in corpse.ResourceChunks.Values)
        {
            chunkIndex++;
            var label = string.IsNullOrWhiteSpace(chunk.Name) ? $"Resource {chunkIndex}" : chunk.Name;
            var subtitle = $"{chunk.Volume:0.###} m3, {chunk.Mass:0.###} kg";
            entries.Add(new PickupChoiceEntry($"{ChunkPrefix}{chunk.Id.Value}", label, subtitle));
        }

        foreach (var bodyPart in corpse.BodyParts)
        {
            foreach (var worn in bodyPart.WornItems)
            {
                var item = context.CharacterService.ItemStorage.GetItem(worn.ItemId);
                if (item is null)
                    continue;

                var display = string.IsNullOrWhiteSpace(item.Name) ? "Armour" : item.Name;
                entries.Add(new PickupChoiceEntry(
                    $"{WornPrefix}{bodyPart.ComponentId.Value}:{worn.ItemId.Value}",
                    display));
            }
        }

        if (entries.Count == 0)
            return false;

        var title = string.IsNullOrWhiteSpace(corpse.Name) ? "Loot" : corpse.Name;
        menu = new PickupChoiceMenu(entries, title);
        return true;
    }

    public PickupChoiceResult TryPickupEntry(PickupChoiceContext context, PickupChoiceEntry entry)
    {
        if (context.Character is null)
            return PickupChoiceResult.Failed("No character!");

        if (context.MonsterService is null || context.CorpseListIndex < 0)
            return PickupChoiceResult.Failed("Invalid corpse.");

        var corpses = context.MonsterService.DeadMonsters;
        if (context.CorpseListIndex >= corpses.Count)
            return PickupChoiceResult.Failed("Invalid corpse.");

        var corpse = corpses[context.CorpseListIndex];
        if (!corpse.IsActive)
            return PickupChoiceResult.Failed("Corpse is gone.");

        if (!PickupTileBounds.IsPlayerWithinCorpseLootRange(
                context.PlayerLocalX,
                context.PlayerLocalY,
                corpse.X,
                corpse.Y,
                context.PlayerSegmentX,
                context.PlayerSegmentY,
                context.SegmentSizeTiles))
            return PickupChoiceResult.Failed("Too far to loot.");

        if (entry.Id.StartsWith(KeyPrefix, StringComparison.Ordinal))
            return TryPickupKey(context, corpse, entry.Id[KeyPrefix.Length..]);

        if (entry.Id.StartsWith(ChunkPrefix, StringComparison.Ordinal))
            return TryPickupChunk(context, corpse, entry.Id[ChunkPrefix.Length..]);

        if (entry.Id.StartsWith(WornPrefix, StringComparison.Ordinal))
            return TryPickupWorn(context, corpse, entry.Id[WornPrefix.Length..]);

        return PickupChoiceResult.Failed("Unknown item.");
    }

    private PickupChoiceResult TryPickupKey(PickupChoiceContext context, MonsterInstance corpse, string keyIdRaw)
    {
        if (!Guid.TryParse(keyIdRaw, out var keyGuid))
            return PickupChoiceResult.Failed("Invalid key.");

        var keyId = new EntityId(keyGuid);
        if (corpse.CarriedKeyId != keyId)
            return PickupChoiceResult.Failed("Key is gone.");

        var item = context.CharacterService.ItemStorage.GetItem(keyId);
        if (item is null)
        {
            corpse.CarriedKeyId = null;
            return PickupChoiceResult.Failed("Invalid item.");
        }

        var result = context.ItemPickup.TryLootCorpseKey(context.Character!, item);
        if (!result.Success)
            return PickupChoiceResult.Failed(result.Message);

        corpse.CarriedKeyId = null;
        return PickupChoiceResult.Succeeded(result.Message);
    }

    private PickupChoiceResult TryPickupChunk(PickupChoiceContext context, MonsterInstance corpse, string chunkIdRaw)
    {
        if (!Guid.TryParse(chunkIdRaw, out var chunkGuid))
            return PickupChoiceResult.Failed("Invalid resource.");

        var chunkId = new EntityId(chunkGuid);
        if (!corpse.ResourceChunks.TryGetValue(chunkId, out var chunk))
            return PickupChoiceResult.Failed("Resource is gone.");

        if (!context.CharacterService.AddResourceChunkToCurrentCharacter(chunk))
            return PickupChoiceResult.Failed("No space!");

        corpse.RemoveResourceChunk(chunkId);
        var label = string.IsNullOrWhiteSpace(chunk.Name) ? "Resource" : chunk.Name;
        return PickupChoiceResult.Succeeded($"{label}: {chunk.Volume:0.###} m3, {chunk.Mass:0.###} kg");
    }

    private PickupChoiceResult TryPickupWorn(PickupChoiceContext context, MonsterInstance corpse, string payload)
    {
        var sep = payload.IndexOf(':');
        if (sep <= 0 || sep >= payload.Length - 1)
            return PickupChoiceResult.Failed("Invalid armour.");

        if (!Guid.TryParse(payload[..sep], out var bodyPartGuid)
            || !Guid.TryParse(payload[(sep + 1)..], out var itemGuid))
            return PickupChoiceResult.Failed("Invalid armour.");

        var bodyPartId = new EntityId(bodyPartGuid);
        var itemId = new EntityId(itemGuid);

        BodyPartComponent? bodyPart = null;
        foreach (var part in corpse.BodyParts)
        {
            if (part.ComponentId.Value == bodyPartId.Value)
            {
                bodyPart = part;
                break;
            }
        }

        if (bodyPart is null)
            return PickupChoiceResult.Failed("Armour is gone.");

        var item = context.CharacterService.ItemStorage.GetItem(itemId);
        if (item is null)
        {
            bodyPart.RemoveWornItemsByItemId(itemId);
            return PickupChoiceResult.Failed("Invalid item.");
        }

        bodyPart.RemoveWornItemsByItemId(itemId);

        var acquire = context.ItemPickup.TryAcquireItem(context.Character!, item);
        if (!acquire.Success)
            return PickupChoiceResult.Failed(acquire.Message);

        return PickupChoiceResult.Succeeded(acquire.Message);
    }
}
