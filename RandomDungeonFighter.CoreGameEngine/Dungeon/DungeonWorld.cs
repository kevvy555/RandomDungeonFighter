using RandomDungeonFighter.Application.DungeonGen;

namespace RandomDungeonFighter.CoreGameEngine.Dungeon;

public sealed class DungeonWorld
{
    public DungeonDensityMap Map { get; }

    public float PlayerX { get; private set; }
    public float PlayerY { get; private set; }

    public float CollisionRadiusTiles { get; set; } = 0.35f;

    private float[] _distanceToWall;

    public DungeonWorld(DungeonDensityMap map, float startX, float startY)
    {
        Map = map;
        PlayerX = startX;
        PlayerY = startY;

        _distanceToWall = BuildDistanceField(map);
    }

    public void RebuildDistanceField()
    {
        _distanceToWall = BuildDistanceField(Map);
    }

    public float GetDistanceToWall(float x, float y)
    {
        return SampleDistanceToWall(x, y);
    }

    public bool IsWalkable(float x, float y)
    {
        var dist = SampleDistanceToWall(x, y);
        return dist > CollisionRadiusTiles;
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

    private float SampleDistanceToWall(float x, float y)
    {
        if (x < 0 || y < 0 || x >= Map.Width - 1 || y >= Map.Height - 1)
            return 0f;

        var x0 = (int)MathF.Floor(x);
        var y0 = (int)MathF.Floor(y);
        var x1 = Math.Min(x0 + 1, Map.Width - 1);
        var y1 = Math.Min(y0 + 1, Map.Height - 1);

        var tx = x - x0;
        var ty = y - y0;

        var d00 = _distanceToWall[(y0 * Map.Width) + x0];
        var d10 = _distanceToWall[(y0 * Map.Width) + x1];
        var d01 = _distanceToWall[(y1 * Map.Width) + x0];
        var d11 = _distanceToWall[(y1 * Map.Width) + x1];

        var dx0 = Lerp(d00, d10, tx);
        var dx1 = Lerp(d01, d11, tx);
        return Lerp(dx0, dx1, ty);
    }

    private static float Lerp(float a, float b, float t)
    {
        return a + ((b - a) * t);
    }

    private static float[] BuildDistanceField(DungeonDensityMap map)
    {
        var width = map.Width;
        var height = map.Height;
        var dist = new float[width * height];

        var pq = new PriorityQueue<(int X, int Y), float>();

        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            var idx = (y * width) + x;
            if (map.Sample(x, y) > 0)
            {
                dist[idx] = 0f;
                pq.Enqueue((x, y), 0f);
            }
            else
            {
                dist[idx] = float.PositiveInfinity;
            }
        }

        var neighborOffsets = new (int dx, int dy, float cost)[]
        {
            (1, 0, 1f), (-1, 0, 1f), (0, 1, 1f), (0, -1, 1f),
            (1, 1, 1.4142135f), (1, -1, 1.4142135f), (-1, 1, 1.4142135f), (-1, -1, 1.4142135f)
        };

        while (pq.TryDequeue(out var current, out var currentDist))
        {
            var idx = (current.Y * width) + current.X;
            if (currentDist > dist[idx])
                continue;

            foreach (var (dx, dy, cost) in neighborOffsets)
            {
                var nx = current.X + dx;
                var ny = current.Y + dy;
                if (nx < 0 || ny < 0 || nx >= width || ny >= height)
                    continue;

                var nIdx = (ny * width) + nx;
                var nd = currentDist + cost;
                if (nd < dist[nIdx])
                {
                    dist[nIdx] = nd;
                    pq.Enqueue((nx, ny), nd);
                }
            }
        }

        return dist;
    }
}
