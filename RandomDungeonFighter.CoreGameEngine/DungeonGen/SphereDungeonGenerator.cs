using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using System;
using System.Collections.Generic;
using System.Linq;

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

    private const double UsableRadiusFraction = 1.0;
    private const int RoomHeightHalf = 2;
    private const int BoundaryMargin = 4;
    private const int MaxPlacementAttempts = 20;
    private const int DungeonIsolationDistance = 10;
    private const int MaxDungeonPlacementRetries = 50;

    private readonly record struct PlacedRoom(
        int LevelIndex,
        long CenterAbsX, long CenterAbsY,
        int HalfW, int HalfH,
        bool IsCircle,
        int DungeonIndex);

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

        // Segment allocation — determine which segments are eligible for dungeon content
        var allocation = SegmentAllocation.Compute(sphere, config, segSize, rng);
        foreach (var seg in allocation.AllocatedSegments)
            layout.AllocatedSegments.Add(seg);

        // Compute the allowed Z-slice range (absolute tile coordinates)
        var sphereMinAbsZ = (long)Math.Ceiling((sphere.CenterZ - R) * segSize);
        var sphereMaxAbsZ = (long)Math.Floor((sphere.CenterZ + R) * segSize);
        var minAbsZ = config.MinLevel != 0 ? Math.Max(config.MinLevel, sphereMinAbsZ) : sphereMinAbsZ;
        var maxAbsZ = config.MaxLevel != 0 ? Math.Min(config.MaxLevel, sphereMaxAbsZ) : sphereMaxAbsZ;

        if (maxAbsZ <= minAbsZ)
            return new GenerationResult(digState, layout);

        // Scale room sizes to fit the sphere
        var sphereRadiusTiles = R * segSize;
        var maxAllowedRadius = Math.Max(3, (int)(sphereRadiusTiles * UsableRadiusFraction * 0.3));
        var effectiveMaxRadius = Math.Min(config.MaxRoomSize / 2, maxAllowedRadius);
        var effectiveMinRadius = Math.Max(2, Math.Min(config.MinRoomSize / 2, effectiveMaxRadius));
        if (effectiveMinRadius > effectiveMaxRadius)
            effectiveMinRadius = effectiveMaxRadius;

        // Determine dungeon count
        var dungeonCount = rng.Next(
            Math.Max(1, config.MinDungeonCount),
            Math.Max(2, config.MaxDungeonCount + 1));

        // Track all placed rooms across all dungeons for isolation checks
        var allPreviousDungeonRooms = new List<List<PlacedRoom>>();

        for (var di = 0; di < dungeonCount; di++)
        {
            // Per-dungeon level count
            var dungeonLevelCount = rng.Next(
                Math.Max(1, config.MinDungeonLevels),
                Math.Max(2, config.MaxDungeonLevels + 1));

            // Phase 1: Allocate levels for this dungeon within the allowed Z range
            var levels = AllocateLevelsForDungeon(
                sphere, segSize, minAbsZ, maxAbsZ, dungeonLevelCount, allocation, di);

            if (levels.Count == 0)
                continue;

            // Phase 2: Place rooms per level (weighted by cross-section area)
            var roomsByLevel = PlaceRooms(
                sphere, config, segSize, rng, levels,
                effectiveMinRadius, effectiveMaxRadius,
                allocation, allPreviousDungeonRooms, di);

            // Ensure every level has at least one room (fallback at cross-section center)
            var centerAbsX = (long)Math.Floor(sphere.CenterX * segSize);
            var centerAbsY = (long)Math.Floor(sphere.CenterY * segSize);
            for (var i = 0; i < levels.Count; i++)
            {
                if (roomsByLevel[i].Count == 0)
                {
                    var fallbackRadius = Math.Min(3, effectiveMinRadius);
                    var fallbackRoom = new PlacedRoom(i, centerAbsX, centerAbsY, fallbackRadius, fallbackRadius, true, di);
                    if (!IsTooCloseToExistingDungeons(fallbackRoom, allPreviousDungeonRooms))
                        roomsByLevel[i].Add(fallbackRoom);
                }
            }

            // Collect all rooms for this dungeon for future isolation checks
            var dungeonAllRooms = new List<PlacedRoom>();
            foreach (var kvp in roomsByLevel)
                dungeonAllRooms.AddRange(kvp.Value);

            if (dungeonAllRooms.Count == 0)
                continue;

            allPreviousDungeonRooms.Add(dungeonAllRooms);

            // Add level and room metadata to layout
            layout.Levels.AddRange(levels);

            // Phase 3: Carve rooms into dig state
            for (var i = 0; i < levels.Count; i++)
                CarveRoomsForLevel(sphere, segSize, digState, levels[i], roomsByLevel[i], layout, allocation, di);

            // Phase 4: Connect rooms with passages per level (MST + extra loops)
            for (var i = 0; i < levels.Count; i++)
                CarvePassagesForLevel(sphere, config, segSize, rng, digState, levels[i], roomsByLevel[i], allocation);

            // Phase 5: Horizontal staircases between adjacent levels
            CarveInterLevelStairs(sphere, config, segSize, rng, digState, levels, roomsByLevel, allocation);

            // Phase 6: Surface entries (staircase from surface + surface grid overlay)
            CarveSurfaceEntries(sphere, config, segSize, rng, digState, levels, roomsByLevel, layout, allocation, di);

            layout.Dungeons.Add(new SphereDungeonLayout.DungeonInfo(di, levels.Count, dungeonAllRooms.Count));
        }

        layout.TotalVoxelsDug = digState.DugCount;
        return new GenerationResult(digState, layout);
    }

    // ──────────────────────────────────────────────────────────────
    //  Dungeon isolation check
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Returns true if the candidate room is too close (less than
    /// <see cref="DungeonIsolationDistance"/> tiles edge-to-edge) to any room
    /// in a previously generated dungeon.
    /// </summary>
    private static bool IsTooCloseToExistingDungeons(
        PlacedRoom candidate,
        List<List<PlacedRoom>> previousDungeonRooms)
    {
        foreach (var dungeonRooms in previousDungeonRooms)
        foreach (var existing in dungeonRooms)
        {
            var dx = candidate.CenterAbsX - existing.CenterAbsX;
            var dy = candidate.CenterAbsY - existing.CenterAbsY;
            var distSq = dx * dx + dy * dy;
            var minDist = Math.Max(candidate.HalfW, candidate.HalfH)
                        + Math.Max(existing.HalfW, existing.HalfH)
                        + DungeonIsolationDistance;
            if (distSq < (long)minDist * minDist)
                return true;
        }

        return false;
    }

    // ──────────────────────────────────────────────────────────────
    //  Phase 1: Level allocation (per-dungeon)
    // ──────────────────────────────────────────────────────────────

    private static List<SphereDungeonLayout.LevelInfo> AllocateLevelsForDungeon(
        SphereRegionShape sphere, int segSize,
        long minAbsZ, long maxAbsZ, int levelCount,
        SegmentAllocation allocation, int dungeonIndex)
    {
        var levels = new List<SphereDungeonLayout.LevelInfo>(levelCount);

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

            // Verify that at least one allocated segment covers this Z
            var segZ = (long)Math.Floor(worldZ);
            var hasAllocatedSegment = false;
            var bbox = sphere.BoundingBox;
            for (var sy = bbox.Min.SegY; sy <= bbox.Max.SegY && !hasAllocatedSegment; sy++)
            for (var sx = bbox.Min.SegX; sx <= bbox.Max.SegX && !hasAllocatedSegment; sx++)
            {
                if (allocation.IsSegmentAllocated(new SegmentAddress(sx, sy, segZ)))
                    hasAllocatedSegment = true;
            }

            if (!hasAllocatedSegment) continue;

            levels.Add(new SphereDungeonLayout.LevelInfo(levels.Count, absZ, worldZ, xyRadiusTiles, dungeonIndex));
        }

        return levels;
    }

    // ──────────────────────────────────────────────────────────────
    //  Phase 2: Room placement
    // ──────────────────────────────────────────────────────────────

    private static Dictionary<int, List<PlacedRoom>> PlaceRooms(
        SphereRegionShape sphere, SessionConfig config, int segSize,
        Random rng, List<SphereDungeonLayout.LevelInfo> levels,
        int minRoomRadius, int maxRoomRadius,
        SegmentAllocation allocation,
        List<List<PlacedRoom>> previousDungeonRooms,
        int dungeonIndex)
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
            var roomsForLevel = Math.Max(1, (int)Math.Round(Math.Max(config.MinRoomCount, config.RoomCount) * weight));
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

                    var candidate = new PlacedRoom(li, roomAbsX, roomAbsY, halfW, halfH, isCircle, dungeonIndex);

                    // Verify room centre is in an allocated segment
                    if (!allocation.IsTileInAllocatedSegment(roomAbsX, roomAbsY, level.AbsZ, segSize))
                        continue;

                    // Check isolation from other dungeons
                    if (IsTooCloseToExistingDungeons(candidate, previousDungeonRooms))
                        continue;

                    // Check overlap and spacing with existing rooms on this level.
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
                        roomsByLevel[li].Add(candidate);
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
        List<PlacedRoom> rooms, SphereDungeonLayout layout,
        SegmentAllocation allocation, int dungeonIndex)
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
                Math.Max(room.HalfW, room.HalfH), shape, dungeonIndex));

            for (var dz = -RoomHeightHalf; dz <= RoomHeightHalf; dz++)
            {
                var absZ = level.AbsZ + dz;
                CarveRoomFootprint(sphere, segSize, digState, room, absZ, allocation);
            }
        }
    }

    private static void CarveRoomFootprint(
        SphereRegionShape sphere, int segSize,
        VoxelDigState digState, PlacedRoom room, long absZ,
        SegmentAllocation allocation)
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

            // Verify inside sphere
            var worldX = (absX + 0.5) / segSize;
            var worldY = (absY + 0.5) / segSize;
            var sdx = worldX - sphere.CenterX;
            var sdy = worldY - sphere.CenterY;
            if (sdx * sdx + sdy * sdy > xyRadiusSq) continue;

            // Verify tile is in an allocated segment
            if (!allocation.IsTileInAllocatedSegment(absX, absY, absZ, segSize)) continue;

            digState.SetDug(absX, absY, absZ);
        }
    }

    // ──────────────────────────────────────────────────────────────
    //  Phase 4: Passage carving (MST + extra loops per level)
    // ──────────────────────────────────────────────────────────────

    private static void CarvePassagesForLevel(
        SphereRegionShape sphere, SessionConfig config, int segSize,
        Random rng, VoxelDigState digState,
        SphereDungeonLayout.LevelInfo level, List<PlacedRoom> rooms,
        SegmentAllocation allocation)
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

            CarvePassage(sphere, config, segSize, rng, digState, level, rooms[bestFrom], rooms[bestTo], allocation);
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
                CarvePassage(sphere, config, segSize, rng, digState, level, rooms[a], rooms[b], allocation);
        }
    }

    private static void CarvePassage(
        SphereRegionShape sphere, SessionConfig config, int segSize,
        Random rng, VoxelDigState digState,
        SphereDungeonLayout.LevelInfo level,
        PlacedRoom roomA, PlacedRoom roomB,
        SegmentAllocation allocation)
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
                CarveHorizontalRun(sphere, segSize, digState, Math.Min(x1, x2), Math.Max(x1, x2), y1, halfWidth, absZ, xyRadiusSq, allocation);
                CarveVerticalRun(sphere, segSize, digState, Math.Min(y1, y2), Math.Max(y1, y2), x2, halfWidth, absZ, xyRadiusSq, allocation);
            }
            else
            {
                CarveVerticalRun(sphere, segSize, digState, Math.Min(y1, y2), Math.Max(y1, y2), x1, halfWidth, absZ, xyRadiusSq, allocation);
                CarveHorizontalRun(sphere, segSize, digState, Math.Min(x1, x2), Math.Max(x1, x2), y2, halfWidth, absZ, xyRadiusSq, allocation);
            }
        }
    }

    private static void CarveHorizontalRun(
        SphereRegionShape sphere, int segSize, VoxelDigState digState,
        long minX, long maxX, long fixedY, int halfWidth, long absZ, double xyRadiusSq,
        SegmentAllocation allocation)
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
            if (!allocation.IsTileInAllocatedSegment(absX, absY, absZ, segSize)) continue;
            digState.SetDug(absX, absY, absZ);
        }
    }

    private static void CarveVerticalRun(
        SphereRegionShape sphere, int segSize, VoxelDigState digState,
        long minY, long maxY, long fixedX, int halfWidth, long absZ, double xyRadiusSq,
        SegmentAllocation allocation)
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
            if (!allocation.IsTileInAllocatedSegment(absX, absY, absZ, segSize)) continue;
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
        Dictionary<int, List<PlacedRoom>> roomsByLevel,
        SegmentAllocation allocation)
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

            var halfWidth = rng.Next(
                config.MinPassageWidth / 2,
                Math.Max(config.MinPassageWidth / 2 + 1, config.MaxPassageWidth / 2 + 1));

            var axisDelta = stairAlongX ? Math.Abs(deltaX) : Math.Abs(deltaY);

            var stairHorizDist = Math.Max((long)dZ, (long)axisDelta);
            var stairStartX = bestUpper.CenterAbsX;
            var stairStartY = bestUpper.CenterAbsY;
            var stairEndX = stairStartX + (long)(stairDirX * stairHorizDist);
            var stairEndY = stairStartY + (long)(stairDirY * stairHorizDist);

            CarveHorizontalStaircase(sphere, segSize, digState,
                stairStartX, stairStartY, upperLevel.AbsZ,
                stairEndX, stairEndY, lowerLevel.AbsZ,
                halfWidth, stairDirX, stairDirY, allocation);

            var interLevelClearMargin = Math.Max(bestUpper.HalfW, Math.Max(bestUpper.HalfH,
                Math.Max(bestLower.HalfW, bestLower.HalfH))) + BoundaryMargin;
            ClearNonStairTilesAlongStaircase(digState,
                stairStartX, stairStartY, upperLevel.AbsZ,
                stairEndX, stairEndY, lowerLevel.AbsZ,
                halfWidth, stairDirX, stairDirY, interLevelClearMargin);

            CarveLShapedPassage(sphere, segSize, digState,
                stairEndX, stairEndY,
                bestLower.CenterAbsX, bestLower.CenterAbsY,
                lowerLevel.AbsZ, halfWidth, rng.Next(2) == 0, false, allocation);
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
        bool heightPadded, SegmentAllocation allocation)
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
                CarveHorizontalRun(sphere, segSize, digState, Math.Min(x1, x2), Math.Max(x1, x2), y1, halfWidth, absZ, xyRadiusSq, allocation);
                CarveVerticalRun(sphere, segSize, digState, Math.Min(y1, y2), Math.Max(y1, y2), x2, halfWidth, absZ, xyRadiusSq, allocation);
            }
            else
            {
                CarveVerticalRun(sphere, segSize, digState, Math.Min(y1, y2), Math.Max(y1, y2), x1, halfWidth, absZ, xyRadiusSq, allocation);
                CarveHorizontalRun(sphere, segSize, digState, Math.Min(x1, x2), Math.Max(x1, x2), y2, halfWidth, absZ, xyRadiusSq, allocation);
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
        int halfWidth, double dirX, double dirY,
        SegmentAllocation allocation)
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
                    if (!allocation.IsTileInAllocatedSegment(absX, absY, absZ, segSize)) continue;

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
        SphereDungeonLayout layout,
        SegmentAllocation allocation, int dungeonIndex)
    {
        if (levels.Count == 0) return;

        var R = sphere.Radius;
        var tileUnit = 1.0 / segSize;
        var angStep = tileUnit / R;

        const double entryNx = 1.0;
        const double entryNy = 0.0;
        const double entryNz = 0.0;
        var surfaceX = sphere.CenterX + R * entryNx;
        var surfaceY = sphere.CenterY + R * entryNy;
        var surfaceZ = sphere.CenterZ + R * entryNz;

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

            var surfaceAbsX = (long)Math.Floor(surfaceX * segSize);
            var surfaceAbsY = (long)Math.Floor(surfaceY * segSize);
            var surfaceAbsZ = (long)Math.Round(surfaceZ * segSize);
            var roomAbsZ = level.AbsZ;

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

            var entryHalfWidth = rng.Next(
                config.MinPassageWidth / 2,
                Math.Max(config.MinPassageWidth / 2 + 1, config.MaxPassageWidth / 2 + 1));

            var entryDZ = entryUpperZ - entryLowerZ;
            if (entryDZ > 0)
            {
                var eDeltaX = lowerEndX - upperStartX;
                var eDeltaY = lowerEndY - upperStartY;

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

                var eStairStartX = upperStartX;
                var eStairStartY = upperStartY;
                var eStairEndX = eStairStartX + (long)(eDirX * entryStairHorizDist);
                var eStairEndY = eStairStartY + (long)(eDirY * entryStairHorizDist);

                CarveHorizontalStaircase(sphere, segSize, digState,
                    eStairStartX, eStairStartY, entryUpperZ,
                    eStairEndX, eStairEndY, entryLowerZ,
                    entryHalfWidth, eDirX, eDirY, allocation);

                var entryClearMargin = Math.Max(room.HalfW, room.HalfH) + BoundaryMargin;
                ClearNonStairTilesAlongStaircase(digState,
                    eStairStartX, eStairStartY, entryUpperZ,
                    eStairEndX, eStairEndY, entryLowerZ,
                    entryHalfWidth, eDirX, eDirY, entryClearMargin);

                CarveLShapedPassage(sphere, segSize, digState,
                    eStairEndX, eStairEndY,
                    room.CenterAbsX, room.CenterAbsY,
                    level.AbsZ, entryHalfWidth, true, false, allocation);
            }

            layout.SurfaceEntries.Add(new SphereDungeonLayout.EntryInfo(
                (long)Math.Floor(surfaceX * segSize),
                (long)Math.Floor(surfaceY * segSize),
                (long)Math.Round(surfaceZ * segSize),
                dungeonIndex));
        }
    }
}
