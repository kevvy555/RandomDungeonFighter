namespace RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

public sealed class ResourceChunkPickupTarget : IWorldPickupTarget
{
    private const float PickupRadius = 1.2f;

    public WorldPickupAttempt TryPickup(PickupTileContext context)
    {
        var digState = context.DigState;
        var layout = digState?.DungeonLayout;
        if (digState is null || digState.ResourceChunks.Count == 0 || layout is null)
            return WorldPickupAttempt.NotInRange;

        var chunks = digState.ResourceChunks;
        for (var i = chunks.Count - 1; i >= 0; i--)
        {
            var chunk = chunks[i];
            if (!chunk.IsActive)
                continue;

            var chunkLevel = layout.ResolveLevelIndex((long)System.Math.Round(chunk.Z));
            if (chunkLevel != context.DepthLevel)
                continue;

            var localX = (float)(chunk.X - context.SegX * context.SegSize);
            var localY = (float)(chunk.Y - context.SegY * context.SegSize);
            if (!context.IsWithinRadius(localX, localY, PickupRadius))
                continue;

            if (!context.CharacterService.AddResourceChunkToCurrentCharacter(chunk))
                return WorldPickupAttempt.Failed("No space!");

            chunks.RemoveAt(i);
            var label = string.IsNullOrWhiteSpace(chunk.Name) ? "Resource" : chunk.Name;
            return WorldPickupAttempt.Succeeded($"Picked up {label}: {chunk.Volume:0.###} m3, {chunk.Mass:0.###} kg");
        }

        return WorldPickupAttempt.NotInRange;
    }
}
