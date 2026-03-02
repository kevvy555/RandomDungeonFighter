using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.Application.DungeonGen;

public sealed class DungeonGenerator
{
    private const int ResolutionMultiplier = 6;
    public TileMap Generate(int width, int height, int seed)
    {
        var rng = new Random(seed);
        var map = new TileMap(width, height);

        // Fill with walls.
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                map.Tiles[y][x] = TileType.Wall;

        // Random rooms.
        var roomCount = Math.Clamp((width * height) / 350, 8, 24);
        var rooms = new List<Rect>();

        for (var i = 0; i < roomCount; i++)
        {
            var rw = rng.Next(5, 15) * ResolutionMultiplier;
            var rh = rng.Next(4, 12) * ResolutionMultiplier;
            var rx = rng.Next(1, Math.Max(2, width - rw - 1));
            var ry = rng.Next(1, Math.Max(2, height - rh - 1));
            var r = new Rect(rx, ry, rw, rh);

            if (rooms.Any(existing => existing.Intersects(r, padding: 1)))
                continue;

            rooms.Add(r);
            CarveRoom(map, r);
        }

        // Connect rooms with corridors (passageways).
        for (var i = 1; i < rooms.Count; i++)
        {
            var a = rooms[i - 1].Center;
            var b = rooms[i].Center;

            if (rng.Next(2) == 0)
            {
                CarveHorizontal(map, a.X, b.X, a.Y, ResolutionMultiplier);
                CarveVertical(map, a.Y, b.Y, b.X, ResolutionMultiplier);
            }
            else
            {
                CarveVertical(map, a.Y, b.Y, a.X, ResolutionMultiplier);
                CarveHorizontal(map, a.X, b.X, b.Y, ResolutionMultiplier);
            }
        }

        EnsureOuterWalls(map);
        PlaceDoors(map);

        return map;
    }

    private static void CarveRoom(TileMap map, Rect r)
    {
        for (var y = r.Y; y < r.Y + r.H; y++)
            for (var x = r.X; x < r.X + r.W; x++)
                map.Tiles[y][x] = TileType.Floor;
    }

    private static void CarveHorizontal(TileMap map, int x1, int x2, int y, int width)
    {
        var start = Math.Min(x1, x2);
        var end = Math.Max(x1, x2);
        var half = Math.Max(0, width / 2);
        for (var x = start; x <= end; x++)
            for (var dy = -half; dy < width - half; dy++)
                if (y + dy >= 0 && y + dy < map.Height)
                    map.Tiles[y + dy][x] = TileType.Floor;
    }

    private static void CarveVertical(TileMap map, int y1, int y2, int x, int width)
    {
        var start = Math.Min(y1, y2);
        var end = Math.Max(y1, y2);
        var half = Math.Max(0, width / 2);
        for (var y = start; y <= end; y++)
            for (var dx = -half; dx < width - half; dx++)
                if (x + dx >= 0 && x + dx < map.Width)
                    map.Tiles[y][x + dx] = TileType.Floor;
    }

    private static void EnsureOuterWalls(TileMap map)
    {
        for (var x = 0; x < map.Width; x++)
        {
            map.Tiles[0][x] = TileType.Wall;
            map.Tiles[map.Height - 1][x] = TileType.Wall;
        }

        for (var y = 0; y < map.Height; y++)
        {
            map.Tiles[y][0] = TileType.Wall;
            map.Tiles[y][map.Width - 1] = TileType.Wall;
        }
    }

    private static void PlaceDoors(TileMap map)
    {
        for (var y = 1; y < map.Height - 1; y++)
        {
            for (var x = 1; x < map.Width - 1; x++)
            {
                if (map.Tiles[y][x] != TileType.Floor)
                    continue;

                var up = map.Tiles[y - 1][x];
                var down = map.Tiles[y + 1][x];
                var left = map.Tiles[y][x - 1];
                var right = map.Tiles[y][x + 1];

                var verticalDoor = up == TileType.Wall && down == TileType.Wall && left == TileType.Floor && right == TileType.Floor;
                var horizontalDoor = left == TileType.Wall && right == TileType.Wall && up == TileType.Floor && down == TileType.Floor;

                if ((verticalDoor || horizontalDoor) && (x + y) % 7 == 0)
                    map.Doors.Add((x, y));
            }
        }
    }

    private readonly record struct Rect(int X, int Y, int W, int H)
    {
        public (int X, int Y) Center => (X + W / 2, Y + H / 2);

        public bool Intersects(Rect other, int padding)
        {
            var aLeft = X - padding;
            var aRight = X + W + padding;
            var aTop = Y - padding;
            var aBottom = Y + H + padding;

            var bLeft = other.X;
            var bRight = other.X + other.W;
            var bTop = other.Y;
            var bBottom = other.Y + other.H;

            return aLeft < bRight && aRight > bLeft && aTop < bBottom && aBottom > bTop;
        }
    }
}
