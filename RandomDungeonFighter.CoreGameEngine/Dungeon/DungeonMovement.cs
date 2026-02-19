namespace RandomDungeonFighter.CoreGameEngine.Dungeon;

public static class DungeonMovement
{
    public static void Step(DungeonWorld world, in DungeonInputState input, float speedTilesPerSecond, float deltaSeconds)
    {
        if (world is null)
            throw new ArgumentNullException(nameof(world));

        var dx = 0f;
        var dy = 0f;

        if (input.Left) dx -= 1;
        if (input.Right) dx += 1;
        if (input.Up) dy -= 1;
        if (input.Down) dy += 1;

        if (dx == 0 && dy == 0)
            return;

        var len = MathF.Sqrt((dx * dx) + (dy * dy));
        if (len <= 0)
            return;

        dx /= len;
        dy /= len;

        var step = speedTilesPerSecond * deltaSeconds;
        world.MoveWithSlide(dx * step, dy * step);
    }
}
