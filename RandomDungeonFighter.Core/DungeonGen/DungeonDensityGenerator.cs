namespace RandomDungeonFighter.Application.DungeonGen;

public sealed class DungeonDensityGenerator
{
    public DungeonDensityMap Generate(int width, int height, int seed, 
        int minRoomRadius = 4,
        int maxRoomRadius = 12,
        int minCorridorRadius = 2,
        int maxCorridorRadius = 6)
    {
        var rng = new Random(seed);
        var map = new DungeonDensityMap(width, height);

        // Start fully solid.
        for (var i = 0; i < map.Density.Length; i++)
            map.Density[i] = 1f;

        // Phase-2: carve a few round rooms, then connect them with curved (piecewise) corridors.
        var roomCount = Math.Clamp((width * height) / 500, 4, 100);
        var rooms = new List<(int X, int Y, int R)>(roomCount);

        for (var i = 0; i < roomCount; i++)
        {
            // Use absolute room sizes
            var r = rng.Next(minRoomRadius, maxRoomRadius + 1);
            var cx = rng.Next(r + 1, Math.Max(r + 2, width - r - 1));
            var cy = rng.Next(r + 1, Math.Max(r + 2, height - r - 1));

            rooms.Add((cx, cy, r));
            CarveCircle(map, cx, cy, r);
        }

        if (rooms.Count >= 2)
        {
            // Connect in a randomized chain to guarantee connectivity.
            for (var i = 1; i < rooms.Count; i++)
            {
                var a = rooms[i - 1];
                var b = rooms[i];
                var corridorRadius = rng.Next(minCorridorRadius, maxCorridorRadius + 1);
                CarveCurvedCorridor(map, a.X, a.Y, b.X, b.Y, radius: corridorRadius, rng);
            }

            // Add a couple extra links for loops.
            var extra = Math.Clamp(rooms.Count / 3, 1, 3);
            for (var k = 0; k < extra; k++)
            {
                var i = rng.Next(rooms.Count);
                var j = rng.Next(rooms.Count);
                if (i == j) continue;
                var a = rooms[i];
                var b = rooms[j];
                var corridorRadius = rng.Next(minCorridorRadius, maxCorridorRadius + 1);
                CarveCurvedCorridor(map, a.X, a.Y, b.X, b.Y, radius: corridorRadius, rng);
            }
        }

        return map;
    }

    public DungeonDensityMap Generate2(int width, int height, int seed, 
        int roomCount = 20,
        int minRoomRadius = 4,
        int maxRoomRadius = 12)
    {
        var rng = new Random(seed);
        var map = new DungeonDensityMap(width, height);

        // Start fully solid.
        for (var i = 0; i < map.Density.Length; i++)
            map.Density[i] = 1f;

        var rooms = new List<(int X, int Y, int R)>(roomCount);
        
        // Calculate optimal room size based on map area and requested room count
        var mapArea = width * height;
        var targetCoverage = 0.4f; // Aim to cover 40% of map with rooms
        var targetRoomArea = (mapArea * targetCoverage) / roomCount;
        var optimalRadius = (int)Math.Sqrt(targetRoomArea / Math.PI);
        
        // Clamp to user's min/max preferences
        var effectiveMinRadius = Math.Max(2, Math.Min(minRoomRadius, optimalRadius));
        var effectiveMaxRadius = Math.Max(effectiveMinRadius + 1, Math.Min(maxRoomRadius, optimalRadius + 4));

        int attempts = 0;
        int maxAttempts = roomCount * 20; // Prevent infinite loops

        while (rooms.Count < roomCount && attempts < maxAttempts)
        {
            attempts++;
            
            var r = rng.Next(effectiveMinRadius, effectiveMaxRadius + 1);
            var cx = rng.Next(r + 2, Math.Max(r + 3, width - r - 2));
            var cy = rng.Next(r + 2, Math.Max(r + 3, height - r - 2));

            // Check if this room overlaps any existing room
            var overlaps = false;
            foreach (var existing in rooms)
            {
                var dx = cx - existing.X;
                var dy = cy - existing.Y;
                var distSq = (dx * dx) + (dy * dy);
                var minDist = r + existing.R + 1; // +1 for spacing
                if (distSq < minDist * minDist)
                {
                    overlaps = true;
                    break;
                }
            }

            if (!overlaps)
            {
                rooms.Add((cx, cy, r));
                CarveCircle(map, cx, cy, r);
            }
        }

        return map;
    }

    private static void CarveCircle(DungeonDensityMap map, int cx, int cy, int radius)
    {
        var r2 = radius * radius;
        var minX = Math.Max(0, cx - radius);
        var maxX = Math.Min(map.Width - 1, cx + radius);
        var minY = Math.Max(0, cy - radius);
        var maxY = Math.Min(map.Height - 1, cy + radius);

        for (var y = minY; y <= maxY; y++)
        {
            var dy = y - cy;
            for (var x = minX; x <= maxX; x++)
            {
                var dx = x - cx;
                if ((dx * dx) + (dy * dy) <= r2)
                    map.At(x, y) = -1f;
            }
        }
    }

    private static void CarveCurvedCorridor(DungeonDensityMap map, int x0, int y0, int x1, int y1, int radius, Random rng)
    {
        // Build a simple 3-point polyline with a randomized control point, then carve a tube along it.
        // This keeps the implementation fast and predictable while producing visible curvature.
        var mx = (x0 + x1) * 0.5;
        var my = (y0 + y1) * 0.5;

        var dx = x1 - x0;
        var dy = y1 - y0;
        var dist = Math.Sqrt((dx * dx) + (dy * dy));
        if (dist < 0.001) return;

        // Perpendicular direction.
        var px = -dy / dist;
        var py = dx / dist;

        var bend = dist * (0.15 + (rng.NextDouble() * 0.20));
        var sign = rng.Next(0, 2) == 0 ? -1.0 : 1.0;
        var cx = mx + (px * bend * sign);
        var cy = my + (py * bend * sign);

        // Clamp control point a bit away from borders.
        cx = Math.Clamp(cx, 2 + radius, map.Width - 3 - radius);
        cy = Math.Clamp(cy, 2 + radius, map.Height - 3 - radius);

        CarveTubePolyline(map, [(x0, y0), ((int)Math.Round(cx), (int)Math.Round(cy)), (x1, y1)], radius);
    }

    private static void CarveTubePolyline(DungeonDensityMap map, ReadOnlySpan<(int X, int Y)> pts, int radius)
    {
        if (pts.Length < 2) return;

        for (var i = 0; i < pts.Length - 1; i++)
        {
            var a = pts[i];
            var b = pts[i + 1];
            CarveTubeSegment(map, a.X, a.Y, b.X, b.Y, radius);
        }
    }

    private static void CarveTubeSegment(DungeonDensityMap map, int x0, int y0, int x1, int y1, int radius)
    {
        var dx = x1 - x0;
        var dy = y1 - y0;
        var steps = Math.Max(Math.Abs(dx), Math.Abs(dy));
        if (steps <= 0)
        {
            CarveCircle(map, x0, y0, radius);
            return;
        }

        for (var s = 0; s <= steps; s++)
        {
            var t = s / (double)steps;
            var x = (int)Math.Round(x0 + (dx * t));
            var y = (int)Math.Round(y0 + (dy * t));
            CarveCircle(map, x, y, radius);
        }
    }
}
