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
        int maxRoomRadius = 12,
        bool enableCircles = true,
        bool enableSquares = true,
        bool enableRectangles = true,
        bool enablePolygons = true,
        int minPassageWidth = 2,
        int maxPassageWidth = 6)
    {
        var rng = new Random(seed);
        var map = new DungeonDensityMap(width, height);

        // Start fully solid.
        for (var i = 0; i < map.Density.Length; i++)
            map.Density[i] = 1f;

        // Build list of enabled room shapes
        var enabledShapes = new List<RoomShape>();
        if (enableCircles) enabledShapes.Add(RoomShape.Circle);
        if (enableSquares) enabledShapes.Add(RoomShape.Square);
        if (enableRectangles) enabledShapes.Add(RoomShape.Rectangle);
        if (enablePolygons) enabledShapes.Add(RoomShape.Polygon);

        // Fallback to all shapes if none are enabled
        if (enabledShapes.Count == 0)
        {
            enabledShapes.Add(RoomShape.Circle);
            enabledShapes.Add(RoomShape.Square);
            enabledShapes.Add(RoomShape.Rectangle);
            enabledShapes.Add(RoomShape.Polygon);
        }

        var rooms = new List<(int X, int Y, int W, int H, RoomShape Shape)>(roomCount);
        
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
            
            // Randomly choose from enabled room shapes
            var shape = enabledShapes[rng.Next(enabledShapes.Count)];
            
            int w, h, cx, cy;
            
            switch (shape)
            {
                case RoomShape.Circle:
                    var r = rng.Next(effectiveMinRadius, effectiveMaxRadius + 1);
                    cx = rng.Next(r + 2, Math.Max(r + 3, width - r - 2));
                    cy = rng.Next(r + 2, Math.Max(r + 3, height - r - 2));
                    w = r * 2;
                    h = r * 2;
                    break;
                    
                case RoomShape.Square:
                    var size = rng.Next(effectiveMinRadius, effectiveMaxRadius + 1) * 2;
                    w = size;
                    h = size;
                    cx = rng.Next(size / 2 + 2, Math.Max(size / 2 + 3, width - size / 2 - 2));
                    cy = rng.Next(size / 2 + 2, Math.Max(size / 2 + 3, height - size / 2 - 2));
                    break;
                    
                case RoomShape.Rectangle:
                    var w1 = rng.Next(effectiveMinRadius, effectiveMaxRadius + 1) * 2;
                    var h1 = rng.Next(effectiveMinRadius, effectiveMaxRadius + 1) * 2;
                    w = w1;
                    h = h1;
                    cx = rng.Next(w / 2 + 2, Math.Max(w / 2 + 3, width - w / 2 - 2));
                    cy = rng.Next(h / 2 + 2, Math.Max(h / 2 + 3, height - h / 2 - 2));
                    break;
                    
                case RoomShape.Polygon:
                default:
                    var polyRadius = rng.Next(effectiveMinRadius, effectiveMaxRadius + 1);
                    w = polyRadius * 2;
                    h = polyRadius * 2;
                    cx = rng.Next(polyRadius + 2, Math.Max(polyRadius + 3, width - polyRadius - 2));
                    cy = rng.Next(polyRadius + 2, Math.Max(polyRadius + 3, height - polyRadius - 2));
                    break;
            }

            // Check if this room overlaps any existing room
            var overlaps = false;
            foreach (var existing in rooms)
            {
                if (RoomsOverlap(cx, cy, w, h, existing.X, existing.Y, existing.W, existing.H))
                {
                    overlaps = true;
                    break;
                }
            }

            if (!overlaps)
            {
                rooms.Add((cx, cy, w, h, shape));
                
                switch (shape)
                {
                    case RoomShape.Circle:
                        CarveCircle(map, cx, cy, w / 2);
                        break;
                    case RoomShape.Square:
                    case RoomShape.Rectangle:
                        CarveRectangle(map, cx, cy, w, h);
                        break;
                    case RoomShape.Polygon:
                        CarvePolygon(map, cx, cy, w / 2, rng);
                        break;
                }
            }
        }

        // Connect rooms with passages
        if (rooms.Count >= 2)
        {
            ConnectRooms(map, rooms, rng, minPassageWidth, maxPassageWidth);
        }

        return map;
    }

    private enum RoomShape
    {
        Circle = 0,
        Square = 1,
        Rectangle = 2,
        Polygon = 3
    }

    private static bool RoomsOverlap(int x1, int y1, int w1, int h1, int x2, int y2, int w2, int h2)
    {
        // Calculate bounding boxes with 1 tile spacing
        var left1 = x1 - w1 / 2 - 1;
        var right1 = x1 + w1 / 2 + 1;
        var top1 = y1 - h1 / 2 - 1;
        var bottom1 = y1 + h1 / 2 + 1;

        var left2 = x2 - w2 / 2 - 1;
        var right2 = x2 + w2 / 2 + 1;
        var top2 = y2 - h2 / 2 - 1;
        var bottom2 = y2 + h2 / 2 + 1;

        // Check for overlap
        return !(right1 < left2 || left1 > right2 || bottom1 < top2 || top1 > bottom2);
    }

    private static void CarveRectangle(DungeonDensityMap map, int cx, int cy, int width, int height)
    {
        var halfW = width / 2;
        var halfH = height / 2;
        
        var minX = Math.Max(0, cx - halfW);
        var maxX = Math.Min(map.Width - 1, cx + halfW);
        var minY = Math.Max(0, cy - halfH);
        var maxY = Math.Min(map.Height - 1, cy + halfH);

        for (var y = minY; y <= maxY; y++)
        {
            for (var x = minX; x <= maxX; x++)
            {
                map.At(x, y) = -1f;
            }
        }
    }

    private static void CarvePolygon(DungeonDensityMap map, int cx, int cy, int radius, Random rng)
    {
        // Generate a random convex polygon with 5-8 sides
        var sides = rng.Next(5, 9);
        var vertices = new List<(int X, int Y)>(sides);
        
        // Random starting angle
        var startAngle = rng.NextDouble() * 2 * Math.PI;
        
        for (var i = 0; i < sides; i++)
        {
            var angle = startAngle + (i * 2 * Math.PI / sides);
            
            // Add some randomness to the radius for each vertex (80%-100% of max radius)
            var vertexRadius = radius * (0.8 + (rng.NextDouble() * 0.2));
            
            var x = (int)Math.Round(cx + (vertexRadius * Math.Cos(angle)));
            var y = (int)Math.Round(cy + (vertexRadius * Math.Sin(angle)));
            
            vertices.Add((x, y));
        }
        
        // Fill the polygon using scanline algorithm
        FillPolygon(map, vertices);
    }

    private static void FillPolygon(DungeonDensityMap map, List<(int X, int Y)> vertices)
    {
        if (vertices.Count < 3)
            return;

        // Find bounding box
        var minY = int.MaxValue;
        var maxY = int.MinValue;
        
        foreach (var (_, y) in vertices)
        {
            minY = Math.Min(minY, y);
            maxY = Math.Max(maxY, y);
        }

        minY = Math.Max(0, minY);
        maxY = Math.Min(map.Height - 1, maxY);

        // Scanline fill
        for (var y = minY; y <= maxY; y++)
        {
            var intersections = new List<int>();
            
            // Find all edge intersections for this scanline
            for (var i = 0; i < vertices.Count; i++)
            {
                var v1 = vertices[i];
                var v2 = vertices[(i + 1) % vertices.Count];
                
                var y1 = v1.Y;
                var y2 = v2.Y;
                
                // Check if edge crosses this scanline
                if ((y1 <= y && y < y2) || (y2 <= y && y < y1))
                {
                    var x1 = v1.X;
                    var x2 = v2.X;
                    
                    // Calculate x intersection
                    var t = (y - y1) / (double)(y2 - y1);
                    var x = (int)Math.Round(x1 + (t * (x2 - x1)));
                    
                    intersections.Add(x);
                }
            }
            
            // Sort intersections and fill between pairs
            intersections.Sort();
            
            for (var i = 0; i < intersections.Count - 1; i += 2)
            {
                var x1 = Math.Max(0, intersections[i]);
                var x2 = Math.Min(map.Width - 1, intersections[i + 1]);
                
                for (var x = x1; x <= x2; x++)
                {
                    map.At(x, y) = -1f;
                }
            }
        }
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

    private static void ConnectRooms(DungeonDensityMap map, List<(int X, int Y, int W, int H, RoomShape Shape)> rooms, Random rng, int minPassageWidth, int maxPassageWidth)
    {
        if (rooms.Count < 2)
            return;

        // Create a minimum spanning tree to ensure all rooms are connected
        var connected = new HashSet<int> { 0 }; // Start with first room
        var unconnected = new HashSet<int>();
        for (var i = 1; i < rooms.Count; i++)
            unconnected.Add(i);

        // Connect all rooms with minimum spanning tree approach
        while (unconnected.Count > 0)
        {
            int bestFrom = -1, bestTo = -1;
            double bestDist = double.MaxValue;

            // Find shortest connection between connected and unconnected rooms
            foreach (var from in connected)
            {
                foreach (var to in unconnected)
                {
                    var dist = GetRoomDistance(rooms[from], rooms[to]);
                    if (dist < bestDist)
                    {
                        bestDist = dist;
                        bestFrom = from;
                        bestTo = to;
                    }
                }
            }

            if (bestFrom >= 0 && bestTo >= 0)
            {
                // Create passage between these rooms
                CreatePassage(map, rooms[bestFrom], rooms[bestTo], rng, minPassageWidth, maxPassageWidth);
                connected.Add(bestTo);
                unconnected.Remove(bestTo);
            }
        }

        // Add some extra random connections for loops (10-20% of room count)
        var extraConnections = Math.Max(1, rooms.Count / 8);
        for (var i = 0; i < extraConnections; i++)
        {
            var from = rng.Next(rooms.Count);
            var to = rng.Next(rooms.Count);
            if (from != to)
            {
                CreatePassage(map, rooms[from], rooms[to], rng, minPassageWidth, maxPassageWidth);
            }
        }
    }

    private static double GetRoomDistance((int X, int Y, int W, int H, RoomShape Shape) room1, (int X, int Y, int W, int H, RoomShape Shape) room2)
    {
        var dx = room1.X - room2.X;
        var dy = room1.Y - room2.Y;
        return Math.Sqrt((dx * dx) + (dy * dy));
    }

    private static void CreatePassage(DungeonDensityMap map, (int X, int Y, int W, int H, RoomShape Shape) room1, (int X, int Y, int W, int H, RoomShape Shape) room2, Random rng, int minPassageWidth, int maxPassageWidth)
    {
        // Calculate passage width (capped at 50% of smallest room dimension)
        var minDim1 = Math.Min(room1.W, room1.H);
        var minDim2 = Math.Min(room2.W, room2.H);
        var maxAllowedWidth = Math.Min(minDim1, minDim2) / 2;
        var effectiveMaxWidth = Math.Min(maxPassageWidth, maxAllowedWidth);
        var effectiveMinWidth = Math.Min(minPassageWidth, effectiveMaxWidth);
        var passageWidth = rng.Next(effectiveMinWidth, effectiveMaxWidth + 1);

        // Create straight passage from room1 center to room2 center
        CarveStraightPassage(map, room1.X, room1.Y, room2.X, room2.Y, passageWidth);
    }

    private static void CarveStraightPassage(DungeonDensityMap map, int x1, int y1, int x2, int y2, int width)
    {
        var halfWidth = width / 2;

        // Use L-shaped passage (horizontal then vertical or vice versa)
        var useHorizontalFirst = Random.Shared.Next(2) == 0;

        if (useHorizontalFirst)
        {
            // Horizontal segment from x1 to x2 at y1
            var minX = Math.Min(x1, x2);
            var maxX = Math.Max(x1, x2);
            for (var x = minX; x <= maxX; x++)
            {
                for (var dy = -halfWidth; dy <= halfWidth; dy++)
                {
                    var y = y1 + dy;
                    if (y >= 0 && y < map.Height)
                        map.At(x, y) = -1f;
                }
            }

            // Vertical segment from y1 to y2 at x2
            var minY = Math.Min(y1, y2);
            var maxY = Math.Max(y1, y2);
            for (var y = minY; y <= maxY; y++)
            {
                for (var dx = -halfWidth; dx <= halfWidth; dx++)
                {
                    var x = x2 + dx;
                    if (x >= 0 && x < map.Width)
                        map.At(x, y) = -1f;
                }
            }
        }
        else
        {
            // Vertical segment from y1 to y2 at x1
            var minY = Math.Min(y1, y2);
            var maxY = Math.Max(y1, y2);
            for (var y = minY; y <= maxY; y++)
            {
                for (var dx = -halfWidth; dx <= halfWidth; dx++)
                {
                    var x = x1 + dx;
                    if (x >= 0 && x < map.Width)
                        map.At(x, y) = -1f;
                }
            }

            // Horizontal segment from x1 to x2 at y2
            var minX = Math.Min(x1, x2);
            var maxX = Math.Max(x1, x2);
            for (var x = minX; x <= maxX; x++)
            {
                for (var dy = -halfWidth; dy <= halfWidth; dy++)
                {
                    var y = y2 + dy;
                    if (y >= 0 && y < map.Height)
                        map.At(x, y) = -1f;
                }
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
