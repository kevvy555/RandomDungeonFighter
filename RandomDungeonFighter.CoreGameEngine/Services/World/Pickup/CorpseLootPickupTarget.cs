using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

public sealed class CorpseLootPickupTarget : IWorldPickupTarget
{
    private const float LootRadius = 1.5f;

    public WorldPickupAttempt TryPickup(PickupTileContext context)
    {
        var monsters = context.MonsterService;
        if (monsters is null)
            return WorldPickupAttempt.NotInRange;

        foreach (var corpse in monsters.DeadMonsters)
        {
            if (!corpse.IsActive || corpse.DepthLevel != context.DepthLevel)
                continue;
            if (!corpse.CarriedKeyId.HasValue && corpse.ResourceChunks.Count == 0)
                continue;

            var localX = (float)(corpse.X - context.SegX * context.SegSize);
            var localY = (float)(corpse.Y - context.SegY * context.SegSize);
            if (!context.IsWithinRadius(localX, localY, LootRadius))
                continue;

            var character = context.Character;
            var messages = new List<string>();

            if (corpse.CarriedKeyId.HasValue && character is not null)
            {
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
                context.CharacterService.AddResourceChunkToCurrentCharacter(chunk);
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
