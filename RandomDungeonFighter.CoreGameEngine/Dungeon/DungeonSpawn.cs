using RandomDungeonFighter.Application.DungeonGen;

namespace RandomDungeonFighter.CoreGameEngine.Dungeon;

public static class DungeonSpawn
{
    public static (int X, int Y) FindFirstFloor(DungeonDensityMap map)
    {
        for (var y = 1; y < map.Height - 1; y++)
        for (var x = 1; x < map.Width - 1; x++)
        {
            if (map.Sample(x, y) < 0)
                return (x, y);
        }

        return (1, 1);
    }
}
