using RandomDungeonFighter.Application.DungeonGen;

namespace RandomDungeonFighter.Core.Dungeon;

public sealed class DungeonWorld
{
    public DungeonDensityMap Map { get; }

    public float PlayerX { get; private set; }
    public float PlayerY { get; private set; }

    public DungeonWorld(DungeonDensityMap map, float startX, float startY)
    {
        Map = map;
        PlayerX = startX;
        PlayerY = startY;
    }

    public bool IsWalkable(float x, float y)
    {
        var tx = (int)MathF.Floor(x);
        var ty = (int)MathF.Floor(y);
        return Map.Sample(tx, ty) < 0;
    }

    public bool TryMove(float dx, float dy)
    {
        if (dx == 0 && dy == 0)
            return false;

        var nx = PlayerX + dx;
        var ny = PlayerY + dy;

        if (!IsWalkable(nx, ny))
            return false;

        PlayerX = nx;
        PlayerY = ny;
        return true;
    }

    public void MoveWithSlide(float dx, float dy)
    {
        if (dx == 0 && dy == 0)
            return;

        if (TryMove(dx, dy))
            return;

        if (dx != 0)
            TryMove(dx, 0);

        if (dy != 0)
            TryMove(0, dy);
    }
}
