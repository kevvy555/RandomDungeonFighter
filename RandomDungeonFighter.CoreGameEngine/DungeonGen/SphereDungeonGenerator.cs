using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using System;
using System.Collections.Generic;

namespace RandomDungeonFighter.Application.DungeonGen;

/// <summary>
/// Generates dungeon structures inside celestial body spheres by pre-populating
/// a <see cref="VoxelDigState"/> with rooms, passages, staircases, and surface entries.
/// The existing underground rendering pipeline (<c>ApplyZSliceToMap</c>) then displays
/// these pre-carved structures automatically — dug voxels appear as walkable floor,
/// undug voxels remain solid rock.
/// </summary>
public static class SphereDungeonGenerator
{
    public readonly record struct GenerationResult(VoxelDigState DigState, SphereDungeonLayout Layout);

    private const double UsableRadiusFraction = 0.75;
    private const int RoomHeightHalf = 2;
    private const int BoundaryMargin = 4;
    private const int MaxPlacementAttempts = 20;

    private readonly record struct PlacedRoom(
        int LevelIndex,
        long CenterAbsX, long CenterAbsY,
        int HalfW, int HalfH,
        bool IsCircle);

    public static GenerationResult Generate(
        SphereRegionShape sphere,
        SessionConfig config,
        int segSize,
        int seed)
    {
        var rng = new Random(seed);
        var digState = new VoxelDigState();
        var layout = new SphereDungeonLayout();
        var R = sphere.Radius;
        var usableR = R * UsableRadiusFraction;

        // Phase 1: Allocate levels (horizontal Z slices within the sphere)
        var levelCount = rng.Next(
            Math.Max(1, config.MinLevelCount),
            Math.Max(2, config.MaxLevelCount + 1));
        var levels = AllocateLevels(sphere, segSize, usableR, levelCount);
        layout.Levels.AddRange(levels);

        if (levels.Count == 0)
            return new GenerationResult(digState, layout);

        // Scale room sizes to fit the sphere
        var sphereRadiusTiles = R * segSize;
        var maxAllowedRadius = Math.Max(3, (int)(sphereRadiusTiles * UsableRadiusFraction * 0.3));
        var effectiveMaxRadius = Math.Min(config.MaxRoomSize / 2, maxAllowedRadius);
        var effectiveMinRadius = Math.Max(2, Math.Min(config.MinRoomSize / 2, effectiveMaxRadius));
        if (effectiveMinRadius > effectiveMaxRadius)
            effectiveMinRadius = effectiveMaxRadius;

        // Phase 2: Place rooms per level (weighted by cross-section area)
        var roomsByLevel = PlaceRooms(
            sphere, config, segSize, rng, levels,
            effectiveMinRadius, effectiveMaxRadius);

        // Ensure every level has at least one room (fallback at cross-section center)
        var centerAbsX = (long)Math.Floor(sphere.CenterX * segSize);
        var centerAbsY = (long)Math.Floor(sphere.CenterY * segSize);
        for (var i = 0; i < levels.Count; i++)
        {
            if (roomsByLevel[i].Count == 0)
            {
                var fallbackRadius = Math.Min(3, effectiveMinRadius);
                roomsByLevel[i].Add(new PlacedRoom(i, centerAbsX, centerAbsY, fallbackRadius, fallbackRadius, true));
            }
        }

        // Phase 3: Carve rooms into dig state
        for (var i = 0; i < levels.Count; i++)
            CarveRoomsForLevel(sphere, segSize, digState, levels[i], roomsByLevel[i], layout);

        // Phase 4: Connect rooms with passages per level (MST + extra loops)
        for (var i = 0; i < levels.Count; i++)
            CarvePassagesForLevel(sphere, config, segSize, rng, digState, levels[i], roomsByLevel[i]);

        // Phase 5: Horizontal staircases between adjacent levels
        CarveInterLevelStairs(sphere, config, segSize, rng, digState, levels, roomsByLevel);

        // Phase 6: Surface entries (staircase from surface + surface grid overlay)
        CarveSurfaceEntries(sphere, config, segSize, rng, digState, levels, roomsByLevel, layout);

        layout.TotalVoxelsDug = digState.DugCount;
        return new GenerationResult(digState, layout);
    }

    // ──────────────────────────────────────────────────────────────
    //  Phase 1: Level allocation
    // ──────────────────────────────────────────────────────────────

    private static List<SphereDungeonLayout.LevelInfo> AllocateLevels(
        SphereRegionShape sphere, int segSize, double usableR, int levelCount)
    {
        var levels = new List<SphereDungeonLayout.LevelInfo>(levelCount);

        var minWorldZ = sphere.CenterZ - usableR;
        var maxWorldZ = sphere.CenterZ + usableR;
        var minAbsZ = (long)Math.Ceiling(minWorldZ * segSize);
        var maxAbsZ = (long)Math.Floor(maxWorldZ * segSize);

        var availableRange = maxAbsZ - minAbsZ;
        if (availableRange < 1) return levels;

        var minLevelSpacing = RoomHeightHalf * 2 + 2;
        var effectiveLevelCount = Math.Min(levelCount, Math.Max(1, (int)(availableRange / minLevelSpacing)));

        var spacing = availableRange / (double)(effectiveLevelCount + 1);

        for (var i = 0; i < effectiveLevelCount; i++)
        {
            var absZ = minAbsZ + (long)Math.Round(spacing * (i + 1));
            var worldZ = absZ / (double)segSize;
            var dz = worldZ - sphere.CenterZ;
            var xyRadiusSq = sphere.Radius * sphere.Radius - dz * dz;
            if (xyRadiusSq <= 0) continue;

            var xyRadiusTiles = Math.Sqrt(xyRadiusSq) * segSize;
            if (xyRadiusTiles < BoundaryMargin + 4) continue;

            levels.Add(new SphereDungeonLayout.LevelInfo(levels.Count, absZ, worldZ, xyRadiusTiles));
        }

        return levels;
    }

    // ──────────────────────────────────────────────────────────────
    //  Phase 2: Room placement
    // ──────────────────────────────────────────────────────────────

    private static Dictionary<int, List<PlacedRoom>> PlaceRooms(
        SphereRegionShape sphere, SessionConfig config, int segSize,
        Random rng, List<SphereDungeonLayout.LevelInfo> levels,
        int minRoomRadius, int maxRoomRadius)
    {
        var roomsByLevel = new Dictionary<int, List<PlacedRoom>>();
        for (var i = 0; i < levels.Count; i++)
            roomsByLevel[i] = [];

        if (levels.Count == 0) return roomsByLevel;

        // Distribute rooms weighted by cross-section area
        var totalArea = 0.0;
        foreach (var level in levels)
            totalArea += level.CrossSectionRadiusTiles * level.CrossSectionRadiusTiles;

        // Build list of enabled room shapes (0=circle, 1=square, 2=rectangle)
        var shapes = new List<int>();
        if (config.EnableCircles) shapes.Add(0);
        if (config.EnableSquares) shapes.Add(1);
        if (config.EnableRectangles) shapes.Add(2);
        if (shapes.Count == 0) shapes.AddRange([0, 1, 2]);

        var centerAbsX = (long)Math.Floor(sphere.CenterX * segSize);
        var centerAbsY = (long)Math.Floor(sphere.CenterY * segSize);

        for (var li = 0; li < levels.Count; li++)
        {
            var level = levels[li];
            var weight = level.CrossSectionRadiusTiles * level.CrossSectionRadiusTiles / totalArea;
            var roomsForLevel = Math.Max(1, (int)Math.Round(config.RoomCount * weight));
            var availableRadius = level.CrossSectionRadiusTiles - BoundaryMargin;
            if (availableRadius < minRoomRadius + 2) continue;

            for (var r = 0; r < roomsForLevel; r++)
            {
                var placed = false;
                for (var attempt = 0; attempt < MaxPlacementAttempts && !placed; attempt++)
                {
                    var shapeType = shapes[rng.Next(shapes.Count)];
                    int halfW, halfH;
                    bool isCircle;

                    var radius = rng.Next(minRoomRadius, maxRoomRadius + 1);
                    radius = Math.Min(radius, (int)availableRadius - 2);
                    if (radius < 2) break;

                    switch (shapeType)
                    {
                        case 1: // square
                            halfW = halfH = radius;
                            isCircle = false;
                            break;
                        case 2: // rectangle
                            halfW = rng.Next(minRoomRadius, maxRoomRadius + 1);
                            halfH = rng.Next(minRoomRadius, maxRoomRadius + 1);
                            halfW = Math.Min(halfW, (int)availableRadius - 2);
                            halfH = Math.Min(halfH, (int)availableRadius - 2);
                            if (halfW < 2 || halfH < 2) continue;
                            isCircle = false;
                            break;
                        default: // circle
                            halfW = halfH = radius;
                            isCircle = true;
                            break;
                    }

                    // Random position within the cross-section using polar coordinates
                    var maxOffset = (int)(availableRadius - Math.Max(halfW, halfH));
                    if (maxOffset < 1) continue;

                    var angle = rng.NextDouble() * 2 * Math.PI;
                    var dist = Math.Sqrt(rng.NextDouble()) * maxOffset;
                    var roomAbsX = centerAbsX + (long)(dist * Math.Cos(angle));
                    var roomAbsY = centerAbsY + (long)(dist * Math.Sin(angle));

                    // Check overlap and spacing with existing rooms on this level.
                    // tooFar starts true when rooms already exist, cleared when any neighbor
                    // is within MaxRoomSpacing so all placed rooms stay reachable.
                    var overlaps = false;
                    var tooFar = roomsByLevel[li].Count > 0;
                    foreach (var existing in roomsByLevel[li])
                    {
                        var ndx = roomAbsX - existing.CenterAbsX;
                        var ndy = roomAbsY - existing.CenterAbsY;
                        var distSq = ndx * ndx + ndy * ndy;
                        var minDist = Math.Max(halfW, halfH) + Math.Max(existing.HalfW, existing.HalfH) + config.MinRoomSpacing;
                        var maxDist = Math.Max(halfW, halfH) + Math.Max(existing.HalfW, existing.HalfH) + config.MaxRoomSpacing;
                        if (distSq < (long)minDist * minDist)
                        {
                            overlaps = true;
                            break;
                        }
                        if (distSq <= (long)maxDist * maxDist)
                            tooFar = false;
                    }

                    if (!overlaps && !tooFar)
                    {
                        roomsByLevel[li].Add(new PlacedRoom(li, roomAbsX, roomAbsY, halfW, halfH, isCircle));
                        placed = true;
                    }
                }
            }
        }

        return roomsByLevel;
    }

    // ──────────────────────────────────────────────────────────────
    //  Phase 3: Room carving
    // ──────────────────────────────────────────────────────────────

    private static void CarveRoomsForLevel(
        SphereRegionShape sphere, int segSize,
        VoxelDigState digState, SphereDungeonLayout.LevelInfo level,
        List<PlacedRoom> rooms, SphereDungeonLayout layout)
    {
        foreach (var room in rooms)
        {
            var shape = room.IsCircle
                ? SphereDungeonLayout.RoomShape.Circle
                : (room.HalfW == room.HalfH
                    ? SphereDungeonLayout.RoomShape.Square
                    : SphereDungeonLayout.RoomShape.Rectangle);

            layout.Rooms.Add(new SphereDungeonLayout.RoomInfo(
                room.LevelIndex, room.CenterAbsX, room.CenterAbsY,
                Math.Max(room.HalfW, room.HalfH), shape));

            for (var dz = -RoomHeightHalf; dz <= RoomHeightHalf; dz++)
            {
                var absZ = level.AbsZ + dz;
                CarveRoomFootprint(sphere, segSize, digState, room, absZ);
            }
        }
    }

    private static void CarveRoomFootprint(
        SphereRegionShape sphere, int segSize,
        VoxelDigState digState, PlacedRoom room, long absZ)
    {
        var R = sphere.Radius;
        var worldZ = absZ / (double)segSize;
        var dz = worldZ - sphere.CenterZ;
        var xyRadiusSq = R * R - dz * dz;
        if (xyRadiusSq <= 0) return;

        for (var dy = -room.HalfH; dy <= room.HalfH; dy++)
        for (var dx = -room.HalfW; dx <= room.HalfW; dx++)
        {
            if (room.IsCircle && dx * dx + dy * dy > room.HalfW * room.HalfW)
                continue;

            var absX = room.CenterAbsX + dx;
            var absY = room.CenterAbsY + dy;

            // Verify inside sphere (same convention as ApplyZSliceToMap)
            var worldX = (absX + 0.5) / segSize;
            var worldY = (absY + 0.5) / segSize;
            var sdx = worldX - sphere.CenterX;
            var sdy = worldY - sphere.CenterY;
            if (sdx * sdx + sdy * sdy > xyRadiusSq) continue;

            digState.SetDug(absX, absY, absZ);
        }
    }

    // ──────────────────────────────────────────────────────────────
    //  Phase 4: Passage carving (MST + extra loops per level)
    // ──────────────────────────────────────────────────────────────

    private static void CarvePassagesForLevel(
        SphereRegionShape sphere, SessionConfig config, int segSize,
        Random rng, VoxelDigState digState,
        SphereDungeonLayout.LevelInfo level, List<PlacedRoom> rooms)
    {
        if (rooms.Count < 2) return;

        // MST via Prim's algorithm
        var connected = new HashSet<int> { 0 };
        var unconnected = new HashSet<int>();
        for (var i = 1; i < rooms.Count; i++)
            unconnected.Add(i);

        while (unconnected.Count > 0)
        {
            int bestFrom = -1, bestTo = -1;
            var bestDist = double.MaxValue;

            foreach (var from in connected)
            foreach (var to in unconnected)
            {
                var dx = rooms[from].CenterAbsX - rooms[to].CenterAbsX;
                var dy = rooms[from].CenterAbsY - rooms[to].CenterAbsY;
                var dist = Math.Sqrt(dx * dx + dy * dy);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    bestFrom = from;
                    bestTo = to;
                }
            }

            if (bestFrom < 0 || bestTo < 0) break;

            CarvePassage(sphere, config, segSize, rng, digState, level, rooms[bestFrom], rooms[bestTo]);
            connected.Add(bestTo);
            unconnected.Remove(bestTo);
        }

        // Extra random connections for loops
        var extra = Math.Max(1, rooms.Count / 5);
        for (var i = 0; i < extra; i++)
        {
            var a = rng.Next(rooms.Count);
            var b = rng.Next(rooms.Count);
            if (a != b)
                CarvePassage(sphere, config, segSize, rng, digState, level, rooms[a], rooms[b]);
        }
    }

    private static void CarvePassage(
        SphereRegionShape sphere, SessionConfig config, int segSize,
        Random rng, VoxelDigState digState,
        SphereDungeonLayout.LevelInfo level,
        PlacedRoom roomA, PlacedRoom roomB)
    {
        var halfWidth = rng.Next(
            config.MinPassageWidth / 2,
            Math.Max(config.MinPassageWidth / 2 + 1, config.MaxPassageWidth / 2 + 1));

        var x1 = roomA.CenterAbsX;
        var y1 = roomA.CenterAbsY;
        var x2 = roomB.CenterAbsX;
        var y2 = roomB.CenterAbsY;

        var horizontalFirst = rng.Next(2) == 0;

        // Carve at level Z ± 1 for a bit of height
        for (var dz = -1; dz <= 1; dz++)
        {
            var absZ = level.AbsZ + dz;
            var R = sphere.Radius;
            var worldZ = absZ / (double)segSize;
            var dzSphere = worldZ - sphere.CenterZ;
            var xyRadiusSq = R * R - dzSphere * dzSphere;
            if (xyRadiusSq <= 0) continue;

            if (horizontalFirst)
            {
                CarveHorizontalRun(sphere, segSize, digState, Math.Min(x1, x2), Math.Max(x1, x2), y1, halfWidth, absZ, xyRadiusSq);
                CarveVerticalRun(sphere, segSize, digState, Math.Min(y1, y2), Math.Max(y1, y2), x2, halfWidth, absZ, xyRadiusSq);
            }
            else
            {
                CarveVerticalRun(sphere, segSize, digState, Math.Min(y1, y2), Math.Max(y1, y2), x1, halfWidth, absZ, xyRadiusSq);
                CarveHorizontalRun(sphere, segSize, digState, Math.Min(x1, x2), Math.Max(x1, x2), y2, halfWidth, absZ, xyRadiusSq);
            }
        }
    }

    private static void CarveHorizontalRun(
        SphereRegionShape sphere, int segSize, VoxelDigState digState,
        long minX, long maxX, long fixedY, int halfWidth, long absZ, double xyRadiusSq)
    {
        for (var x = minX; x <= maxX; x++)
        for (var w = -halfWidth; w <= halfWidth; w++)
        {
            var absX = x;
            var absY = fixedY + w;
            var worldX = (absX + 0.5) / segSize;
            var worldY = (absY + 0.5) / segSize;
            var dx = worldX - sphere.CenterX;
            var dy = worldY - sphere.CenterY;
            if (dx * dx + dy * dy > xyRadiusSq) continue;
            digState.SetDug(absX, absY, absZ);
        }
    }

    private static void CarveVerticalRun(
        SphereRegionShape sphere, int segSize, VoxelDigState digState,
        long minY, long maxY, long fixedX, int halfWidth, long absZ, double xyRadiusSq)
    {
        for (var y = minY; y <= maxY; y++)
        for (var w = -halfWidth; w <= halfWidth; w++)
        {
            var absX = fixedX + w;
            var absY = y;
            var worldX = (absX + 0.5) / segSize;
            var worldY = (absY + 0.5) / segSize;
            var dx = worldX - sphere.CenterX;
            var dy = worldY - sphere.CenterY;
            if (dx * dx + dy * dy > xyRadiusSq) continue;
            digState.SetDug(absX, absY, absZ);
        }
    }

    // ──────────────────────────────────────────────────────────────
    //  Phase 5: Horizontal staircases between adjacent levels
    // ──────────────────────────────────────────────────────────────

    private static void CarveInterLevelStairs(
        SphereRegionShape sphere, SessionConfig config, int segSize,
        Random rng, VoxelDigState digState,
        List<SphereDungeonLayout.LevelInfo> levels,
        Dictionary<int, List<PlacedRoom>> roomsByLevel)
    {
        for (var li = 0; li < levels.Count - 1; li++)
        {
            var lowerLevel = levels[li];
            var upperLevel = levels[li + 1];
            var lowerRooms = roomsByLevel[li];
            var upperRooms = roomsByLevel[li + 1];

            if (lowerRooms.Count == 0 || upperRooms.Count == 0) continue;

            // Find closest pair of rooms between the two levels
            PlacedRoom bestUpper = default, bestLower = default;
            var bestDist = double.MaxValue;

            foreach (var upper in upperRooms)
            foreach (var lower in lowerRooms)
            {
                var dx = (double)(upper.CenterAbsX - lower.CenterAbsX);
                var dy = (double)(upper.CenterAbsY - lower.CenterAbsY);
                var dist = Math.Sqrt(dx * dx + dy * dy);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    bestUpper = upper;
                    bestLower = lower;
                }
            }

            var deltaX = bestLower.CenterAbsX - bestUpper.CenterAbsX;
            var deltaY = bestLower.CenterAbsY - bestUpper.CenterAbsY;
            var dZ = upperLevel.AbsZ - lowerLevel.AbsZ;
            if (dZ <= 0) continue;

            // Stairs always run along a single cardinal axis (the one with the
            // larger room-to-room delta) so they appear perfectly straight.
            var stairAlongX = Math.Abs(deltaX) >= Math.Abs(deltaY);
            double stairDirX, stairDirY;
            if (stairAlongX)
            {
                stairDirX = deltaX >= 0 ? 1.0 : -1.0;
                stairDirY = 0.0;
                if (deltaX == 0) stairDirX = rng.Next(2) == 0 ? 1.0 : -1.0;
            }
            else
            {
                stairDirX = 0.0;
                stairDirY = deltaY >= 0 ? 1.0 : -1.0;
                if (deltaY == 0) stairDirY = rng.Next(2) == 0 ? 1.0 : -1.0;
            }

            // Passage half-width (matches same-level passage sizing)
            var halfWidth = rng.Next(
                config.MinPassageWidth / 2,
                Math.Max(config.MinPassageWidth / 2 + 1, config.MaxPassageWidth / 2 + 1));

            // Distance along the stair axis between the two rooms
            var axisDelta = stairAlongX ? Math.Abs(deltaX) : Math.Abs(deltaY);

            // Staircase starts directly at the upper room — no pre-passage so no
            // extra floor tiles appear at stair Z levels. Horizontal distance covers
            // the full axis delta or at least one tile per Z step.
            var stairHorizDist = Math.Max((long)dZ, (long)axisDelta);
            var stairStartX = bestUpper.CenterAbsX;
            var stairStartY = bestUpper.CenterAbsY;
            var stairEndX = stairStartX + (long)(stairDirX * stairHorizDist);
            var stairEndY = stairStartY + (long)(stairDirY * stairHorizDist);

            // Staircase: axis-aligned, descending one Z per tread
            CarveHorizontalStaircase(sphere, segSize, digState,
                stairStartX, stairStartY, upperLevel.AbsZ,
                stairEndX, stairEndY, lowerLevel.AbsZ,
                halfWidth, stairDirX, stairDirY);

            // Clear all non-stair dug tiles in a strip around the staircase
            var interLevelClearMargin = Math.Max(bestUpper.HalfW, Math.Max(bestUpper.HalfH,
                Math.Max(bestLower.HalfW, bestLower.HalfH))) + BoundaryMargin;
            ClearNonStairTilesAlongStaircase(digState,
                stairStartX, stairStartY, upperLevel.AbsZ,
                stairEndX, stairEndY, lowerLevel.AbsZ,
                halfWidth, stairDirX, stairDirY, interLevelClearMargin);

            // Post-passage: L-shaped from stair end to lower room at lower Z only
            // (no height padding prevents floor tiles appearing at stair tread Z levels).
            CarveLShapedPassage(sphere, segSize, digState,
                stairEndX, stairEndY,
                bestLower.CenterAbsX, bestLower.CenterAbsY,
                lowerLevel.AbsZ, halfWidth, rng.Next(2) == 0, false);
        }
    }

    /// <summary>
    /// Carves an L-shaped passage (two axis-aligned runs with a 90° corner) from
    /// (x1,y1) to (x2,y2) at a fixed Z level.
    /// When <paramref name="heightPadded"/> is true (default) the passage is carved
    /// at Z ± 1 to match room and corridor height. Pass false for stair connections
    /// where the extra Z layers would create floor tiles at adjacent stair tread levels.
    /// </summary>
    private static void CarveLShapedPassage(
        SphereRegionShape sphere, int segSize, VoxelDigState digState,
        long x1, long y1, long x2, long y2,
        long levelAbsZ, int halfWidth, bool horizontalFirst,
        bool heightPadded = true)
    {
        var R = sphere.Radius;
        var dzMin = heightPadded ? -1 : 0;
        var dzMax = heightPadded ? 1 : 0;
        for (var dz = dzMin; dz <= dzMax; dz++)
        {
            var absZ = levelAbsZ + dz;
            var worldZ = absZ / (double)segSize;
            var dzSphere = worldZ - sphere.CenterZ;
            var xyRadiusSq = R * R - dzSphere * dzSphere;
            if (xyRadiusSq <= 0) continue;

            if (horizontalFirst)
            {
                CarveHorizontalRun(sphere, segSize, digState, Math.Min(x1, x2), Math.Max(x1, x2), y1, halfWidth, absZ, xyRadiusSq);
                CarveVerticalRun(sphere, segSize, digState, Math.Min(y1, y2), Math.Max(y1, y2), x2, halfWidth, absZ, xyRadiusSq);
            }
            else
            {
                CarveVerticalRun(sphere, segSize, digState, Math.Min(y1, y2), Math.Max(y1, y2), x1, halfWidth, absZ, xyRadiusSq);
                CarveHorizontalRun(sphere, segSize, digState, Math.Min(x1, x2), Math.Max(x1, x2), y2, halfWidth, absZ, xyRadiusSq);
            }
        }
    }

    /// <summary>
    /// Carves a straight staircase that descends one Z level at a time along
    /// a single cardinal axis (dirX/dirY must be axis-aligned: one component ±1,
    /// the other 0). Each Z level gets a tread (horizontal strip of stair tiles)
    /// whose length is proportional to the total horizontal distance divided by
    /// the Z span.
    /// </summary>
    private static void CarveHorizontalStaircase(
        SphereRegionShape sphere, int segSize, VoxelDigState digState,
        long startAbsX, long startAbsY, long upperAbsZ,
        long endAbsX, long endAbsY, long lowerAbsZ,
        int halfWidth, double dirX, double dirY)
    {
        var R = sphere.Radius;
        var perpX = -dirY;
        var perpY = dirX;

        var dZ = upperAbsZ - lowerAbsZ;
        if (dZ <= 0) return;

        var totalDx = (double)(endAbsX - startAbsX);
        var totalDy = (double)(endAbsY - startAbsY);
        var totalHorizDist = Math.Sqrt(totalDx * totalDx + totalDy * totalDy);
        if (totalHorizDist < 1) totalHorizDist = 1;

        // Fixed integer tread length so every tread has the same tile width.
        var stepTiles = Math.Max(1, (int)Math.Ceiling(totalHorizDist / dZ));

        for (var zStep = 0; zStep < dZ; zStep++)
        {
            var absZ = upperAbsZ - zStep;

            var iStart = zStep * stepTiles;
            var iEnd   = iStart + stepTiles - 1;

            var worldZ = absZ / (double)segSize;
            var dzSphere = worldZ - sphere.CenterZ;
            var xyRadiusSq = R * R - dzSphere * dzSphere;
            if (xyRadiusSq <= 0) continue;

            for (var d = iStart; d <= iEnd; d++)
            {
                var t = (double)d / totalHorizDist;
                var cx = startAbsX + (long)Math.Round(totalDx * t);
                var cy = startAbsY + (long)Math.Round(totalDy * t);

                for (var w = -halfWidth; w <= halfWidth; w++)
                {
                    var absX = cx + (long)Math.Round(perpX * w);
                    var absY = cy + (long)Math.Round(perpY * w);

                    var worldX = (absX + 0.5) / segSize;
                    var worldY = (absY + 0.5) / segSize;
                    var sdx = worldX - sphere.CenterX;
                    var sdy = worldY - sphere.CenterY;
                    if (sdx * sdx + sdy * sdy > xyRadiusSq) continue;

                    digState.SetStairs(absX, absY, absZ);
                }
            }
        }
    }

    /// <summary>
    /// Removes all non-stair dug tiles in a generous strip around the staircase at
    /// every tread Z level. This ensures no room floor or passage tiles appear
    /// alongside the stairs — only the staircase itself is visible at those Z levels.
    /// </summary>
    private static void ClearNonStairTilesAlongStaircase(
        VoxelDigState digState,
        long startAbsX, long startAbsY, long upperAbsZ,
        long endAbsX, long endAbsY, long lowerAbsZ,
        int halfWidth, double dirX, double dirY, int clearMargin)
    {
        var dZ = upperAbsZ - lowerAbsZ;
        if (dZ <= 0) return;

        var totalDx = (double)(endAbsX - startAbsX);
        var totalDy = (double)(endAbsY - startAbsY);
        var totalHorizDist = Math.Sqrt(totalDx * totalDx + totalDy * totalDy);
        if (totalHorizDist < 1) totalHorizDist = 1;

        var stepTiles = Math.Max(1, (int)Math.Ceiling(totalHorizDist / dZ));
        var perpX = -dirY;
        var perpY = dirX;
        var clearHalfWidth = halfWidth + clearMargin;

        for (var zStep = 0; zStep < dZ; zStep++)
        {
            var absZ = upperAbsZ - zStep;
            var iStart = zStep * stepTiles;
            var iEnd = iStart + stepTiles - 1;

            for (var d = iStart; d <= iEnd; d++)
            {
                var t = (double)d / totalHorizDist;
                var cx = startAbsX + (long)Math.Round(totalDx * t);
                var cy = startAbsY + (long)Math.Round(totalDy * t);

                for (var w = -clearHalfWidth; w <= clearHalfWidth; w++)
                {
                    var absX = cx + (long)Math.Round(perpX * w);
                    var absY = cy + (long)Math.Round(perpY * w);

                    if (!digState.IsStairs(absX, absY, absZ))
                        digState.UndoDug(absX, absY, absZ);
                }
            }
        }
    }

    // ──────────────────────────────────────────────────────────────
    //  Phase 6: Surface entries
    // ──────────────────────────────────────────────────────────────

    private static void CarveSurfaceEntries(
        SphereRegionShape sphere, SessionConfig config, int segSize,
        Random rng, VoxelDigState digState,
        List<SphereDungeonLayout.LevelInfo> levels,
        Dictionary<int, List<PlacedRoom>> roomsByLevel,
        SphereDungeonLayout layout)
    {
        if (levels.Count == 0) return;

        var R = sphere.Radius;
        var tileUnit = 1.0 / segSize;
        var angStep = tileUnit / R;

        // The player always spawns at theta=PI/2, phi=0 (equatorial, facing +X direction),
        // matching InitializeSurfaceMode which sets _sphereTheta=PI/2, _spherePhi=0.
        // Placing the single entry here means the gold marker appears directly at the
        // player's starting tile (center of the surface map) — no searching required.
        const double entryNx = 1.0; // sin(PI/2)*cos(0)
        const double entryNy = 0.0;
        const double entryNz = 0.0; // cos(PI/2)
        var surfaceX = sphere.CenterX + R * entryNx;
        var surfaceY = sphere.CenterY + R * entryNy;
        var surfaceZ = sphere.CenterZ + R * entryNz;

        // Find the dungeon level closest to the entry Z so the staircase connects
        // to the nearest level (the first one the player reaches when entering).
        var closestLevelIdx = 0;
        var closestZDist = double.MaxValue;
        for (var li = 0; li < levels.Count; li++)
        {
            var zDist = Math.Abs(levels[li].WorldZ - surfaceZ);
            if (zDist < closestZDist)
            {
                closestZDist = zDist;
                closestLevelIdx = li;
            }
        }

        // Pick the room on that level most aligned with the entry direction
        PlacedRoom bestRoom = default;
        var bestLevel = levels[closestLevelIdx];
        var bestDot = double.MinValue;
        var found = false;

        foreach (var room in roomsByLevel[closestLevelIdx])
        {
            var wx = (room.CenterAbsX + 0.5) / segSize;
            var wy = (room.CenterAbsY + 0.5) / segSize;
            var dx = wx - sphere.CenterX;
            var dy = wy - sphere.CenterY;
            var dz = bestLevel.WorldZ - sphere.CenterZ;
            var dist = Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (dist < 1e-10) continue;
            var dot = (dx * entryNx + dy * entryNy + dz * entryNz) / dist;
            if (dot > bestDot)
            {
                bestDot = dot;
                bestRoom = room;
                found = true;
            }
        }

        if (!found) return;

        // theta = acos(entryNz=0) = PI/2, phi = atan2(0,1) = 0
        // These match playerGridPhi=0 and playerGridTheta=floor((PI/2)/angStep) exactly.
        var theta = Math.PI / 2.0;
        var phi = 0.0;
        var gridPhiCenter = (long)Math.Floor(phi / angStep);
        var gridThetaCenter = (long)Math.Floor(theta / angStep);

        {
            var (room, level) = (bestRoom, bestLevel);

            for (var gdy = 0; gdy <= 1; gdy++)
            for (var gdx = 0; gdx <= 1; gdx++)
            {
                var gPhi = gridPhiCenter + gdx;
                var gTheta = gridThetaCenter + gdy;

                // Compute 3D voxel for this grid cell (same as TryDigSurfaceTile)
                var tilePhi = (gPhi + 0.5) * angStep;
                var tileTheta = (gTheta + 0.5) * angStep;
                var sinTT = Math.Sin(tileTheta);
                var sx = sinTT * Math.Cos(tilePhi);
                var sy = sinTT * Math.Sin(tilePhi);
                var sz = Math.Cos(tileTheta);

                var voxWorldX = sphere.CenterX + R * sx - sx * tileUnit;
                var voxWorldY = sphere.CenterY + R * sy - sy * tileUnit;
                var voxWorldZ = sphere.CenterZ + R * sz - sz * tileUnit;

                var segX = (long)Math.Floor(voxWorldX);
                var segY = (long)Math.Floor(voxWorldY);
                var tileX = (int)((voxWorldX - segX) * segSize);
                var tileY = (int)((voxWorldY - segY) * segSize);
                var absX = segX * segSize + tileX;
                var absY = segY * segSize + tileY;
                var absZ = (long)Math.Round(voxWorldZ * segSize);

                digState.SetSurfaceDug(gPhi, gTheta, absX, absY, absZ);
            }

            // Carve axis-aligned staircase from surface inward to the target room.
            // Stairs run along a single cardinal axis; L-shaped passages handle
            // the 90° connection to the room if needed.
            var surfaceAbsX = (long)Math.Floor(surfaceX * segSize);
            var surfaceAbsY = (long)Math.Floor(surfaceY * segSize);
            var surfaceAbsZ = (long)Math.Round(surfaceZ * segSize);
            var roomAbsZ = level.AbsZ;

            // Determine upper/lower Z endpoints
            long entryUpperZ, entryLowerZ;
            long upperStartX, upperStartY, lowerEndX, lowerEndY;
            if (surfaceAbsZ >= roomAbsZ)
            {
                entryUpperZ = surfaceAbsZ;
                entryLowerZ = roomAbsZ;
                upperStartX = surfaceAbsX;
                upperStartY = surfaceAbsY;
                lowerEndX = room.CenterAbsX;
                lowerEndY = room.CenterAbsY;
            }
            else
            {
                entryUpperZ = roomAbsZ;
                entryLowerZ = surfaceAbsZ;
                upperStartX = room.CenterAbsX;
                upperStartY = room.CenterAbsY;
                lowerEndX = surfaceAbsX;
                lowerEndY = surfaceAbsY;
            }

            // Passage half-width for the entry staircase
            var entryHalfWidth = rng.Next(
                config.MinPassageWidth / 2,
                Math.Max(config.MinPassageWidth / 2 + 1, config.MaxPassageWidth / 2 + 1));

            var entryDZ = entryUpperZ - entryLowerZ;
            if (entryDZ > 0)
            {
                var eDeltaX = lowerEndX - upperStartX;
                var eDeltaY = lowerEndY - upperStartY;

                // Pick cardinal axis for the staircase
                var entryAlongX = Math.Abs(eDeltaX) >= Math.Abs(eDeltaY);
                double eDirX, eDirY;
                if (entryAlongX)
                {
                    eDirX = eDeltaX >= 0 ? 1.0 : -1.0;
                    eDirY = 0.0;
                    if (eDeltaX == 0) eDirX = -1.0;
                }
                else
                {
                    eDirX = 0.0;
                    eDirY = eDeltaY >= 0 ? 1.0 : -1.0;
                    if (eDeltaY == 0) eDirY = 1.0;
                }

                var entryAxisDelta = entryAlongX ? Math.Abs(eDeltaX) : Math.Abs(eDeltaY);
                var entryStairHorizDist = (long)Math.Max(entryDZ, entryAxisDelta);

                // Staircase starts directly at the upper point — no pre-passage.
                var eStairStartX = upperStartX;
                var eStairStartY = upperStartY;
                var eStairEndX = eStairStartX + (long)(eDirX * entryStairHorizDist);
                var eStairEndY = eStairStartY + (long)(eDirY * entryStairHorizDist);

                CarveHorizontalStaircase(sphere, segSize, digState,
                    eStairStartX, eStairStartY, entryUpperZ,
                    eStairEndX, eStairEndY, entryLowerZ,
                    entryHalfWidth, eDirX, eDirY);

                // Clear all non-stair dug tiles in a generous strip around the staircase
                // so only stair tiles are visible at tread Z levels (no room floor or passage tiles).
                var entryClearMargin = Math.Max(room.HalfW, room.HalfH) + BoundaryMargin;
                ClearNonStairTilesAlongStaircase(digState,
                    eStairStartX, eStairStartY, entryUpperZ,
                    eStairEndX, eStairEndY, entryLowerZ,
                    entryHalfWidth, eDirX, eDirY, entryClearMargin);

                // Connecting passage at the room's main Z level (flat, no height padding)
                // so the staircase endpoint reaches the room even with a perpendicular offset.
                CarveLShapedPassage(sphere, segSize, digState,
                    eStairEndX, eStairEndY,
                    room.CenterAbsX, room.CenterAbsY,
                    level.AbsZ, entryHalfWidth, true, false);
            }
            else
            {
                // Same Z level — staircase connects directly, no flat passage.
            }

            layout.SurfaceEntries.Add(new SphereDungeonLayout.EntryInfo(
                (long)Math.Floor(surfaceX * segSize),
                (long)Math.Floor(surfaceY * segSize),
                (long)Math.Round(surfaceZ * segSize)));
        }
    }
}
