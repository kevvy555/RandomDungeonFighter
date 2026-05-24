namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Early-return guards for <see cref="ItemRenderer"/> bake paths.
/// </summary>
public static class ItemRendererPolicy
{
    public static bool ShouldSkipItemBake(object? item, int partCount) =>
        item is null || partCount == 0;

    public static bool ShouldSkipPartBake(object? part, bool definitionFound) =>
        part is null || !definitionFound;

    public static bool ShouldDisposeEmptyBake(int partsDrawn) => partsDrawn == 0;
}
