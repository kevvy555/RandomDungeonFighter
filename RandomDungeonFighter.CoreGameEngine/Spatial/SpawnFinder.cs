
namespace RandomDungeonFighter.CoreGameEngine.Spatial;

public static class SpawnFinder
{
    public static (int X, int Y) FindFirstFloor(DensityMap map)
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
