namespace RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

public sealed class ResourceChunkPickupTarget : IWorldPickupTarget
{
    public WorldPickupAttempt TryPickup(PickupTileContext context)
    {
        var digState = context.DigState;
        var layout = digState?.DungeonLayout;
        if (digState is null || digState.ResourceChunks.Count == 0 || layout is null)
            return WorldPickupAttempt.NotInRange;

        var filter = context.Filter;
        var chunks = digState.ResourceChunks;
        for (var i = chunks.Count - 1; i >= 0; i--)
        {
            if (filter is not null && !filter.Matches(PickupClickTargetKind.ResourceChunk, i))
                continue;

            var chunk = chunks[i];
            if (!chunk.IsActive)
                continue;

            var chunkLevel = layout.ResolveLevelIndex((long)System.Math.Round(chunk.Z));
            if (chunkLevel != context.DepthLevel)
                continue;

            if (filter is null)
            {
                var localX = (float)(chunk.X - context.SegX * context.SegSize);
                var localY = (float)(chunk.Y - context.SegY * context.SegSize);
                if (!context.Contains(PickupTileBounds.ForResourceChunk(localX, localY, chunk.Volume)))
                    continue;
            }

            if (!context.CharacterService.AddResourceChunkToCurrentCharacter(chunk))
                return WorldPickupAttempt.Failed("No space!");

            chunks.RemoveAt(i);
            var label = string.IsNullOrWhiteSpace(chunk.Name) ? "Resource" : chunk.Name;
            return WorldPickupAttempt.Succeeded($"Picked up {label}: {chunk.Volume:0.###} m3, {chunk.Mass:0.###} kg");
        }

        return WorldPickupAttempt.NotInRange;
    }
}
