using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

public sealed class CorpseLootPickupTarget : IWorldPickupTarget
{
    public WorldPickupAttempt TryPickup(PickupTileContext context)
    {
        var monsters = context.MonsterService;
        if (monsters is null)
            return WorldPickupAttempt.NotInRange;

        var filter = context.Filter;
        for (var i = 0; i < monsters.DeadMonsters.Count; i++)
        {
            if (filter is not null && !filter.Matches(PickupClickTargetKind.Corpse, i))
                continue;

            var corpse = monsters.DeadMonsters[i];
            if (!corpse.IsActive || corpse.DepthLevel != context.DepthLevel)
                continue;
            if (!corpse.CarriedKeyId.HasValue && corpse.ResourceChunks.Count == 0)
                continue;

            if (filter is null)
            {
                var localX = (float)(corpse.X - context.SegX * context.SegSize);
                var localY = (float)(corpse.Y - context.SegY * context.SegSize);
                var corpseBounds = PickupTileBounds.ForCorpse(
                    localX, localY, context.TileSize, context.CreatureSpriteScale);
                if (!context.Contains(corpseBounds))
                    continue;
            }

            var character = context.Character;
            var messages = new List<string>();

            if (corpse.CarriedKeyId.HasValue)
            {
                if (character is null)
                    return WorldPickupAttempt.Failed("No character!");

                var item = context.CharacterService.ItemStorage.GetItem(corpse.CarriedKeyId.Value);
                if (item is not null)
                {
                    var keyResult = context.ItemPickup.TryLootCorpseKey(character, item);
                    if (!keyResult.Success)
                        return WorldPickupAttempt.Failed(keyResult.Message);
                    messages.Add(keyResult.Message);
                }
                corpse.CarriedKeyId = null;
            }

            var chunksToLoot = new List<ResourceChunkEntity>();
            foreach (var chunk in corpse.ResourceChunks.Values)
                chunksToLoot.Add(chunk);

            foreach (var chunk in chunksToLoot)
            {
                if (!context.CharacterService.AddResourceChunkToCurrentCharacter(chunk))
                    return WorldPickupAttempt.Failed("No space!");

                var chunkName = !string.IsNullOrEmpty(chunk.Name) ? chunk.Name : "Resource";
                messages.Add($"{chunkName}: {chunk.Volume:0.###} m3, {chunk.Mass:0.###} kg");
            }

            corpse.ClearResourceChunks();

            if (messages.Count == 0)
                return WorldPickupAttempt.NotInRange;

            return WorldPickupAttempt.Succeeded(string.Join("\n", messages));
        }

        return WorldPickupAttempt.NotInRange;
    }
}
