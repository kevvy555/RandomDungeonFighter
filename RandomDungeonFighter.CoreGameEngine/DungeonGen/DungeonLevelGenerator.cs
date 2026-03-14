using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RandomDungeonFighter.Application.DungeonGen;

/// <summary>
/// Generates a single dungeon level using a depth-first growth algorithm.
/// Starting from an entrance position, it traces each branch to completion
/// before moving to the next, ensuring natural connectivity. All placed
/// structures are carved into a
/// <see cref="VoxelDigState"/> and recorded in a <see cref="SphereDungeonLayout"/>.
/// </summary>
public sealed class DungeonLevelGenerator
{
    private readonly SphereRegionShape _sphere;
    private readonly SessionConfig _config;
    private readonly int _segSize;
    private readonly Random _rng;
    private readonly CelestialBodyState _digState;
    private readonly SphereDungeonLayout _layout;
    private readonly SegmentAllocation _allocation;
    private readonly PlacementGrid _grid;
    private readonly SphereDungeonLayout.LevelInfo _level;
    private readonly int _dungeonIndex;

    private readonly Stack<GenerationJob> _stack = new();
    private int _roomCount;
    private readonly int _maxRooms;
    private readonly int _minRooms;
    private int _remainingLevels;
    private bool _stairPlaced;
    private readonly long _minAbsZ;
    private readonly long _maxAbsZ;
    private readonly int _zDirection;
    private bool _canGenerateStairs => _remainingLevels > 0 && !_stairPlaced;

    private readonly List<PlacedCorridor> _corridors = [];
    private readonly List<PlacedJunction> _junctions = [];
    private readonly List<PlacedRoom> _rooms = [];
    private readonly List<PlacedDoor> _doors = [];

    // Shapes enabled by config
    private readonly List<DungeonRoomShape> _enabledShapes = [];

    public DungeonLevelGenerator(
        SphereRegionShape sphere, SessionConfig config, int segSize,
        Random rng, CelestialBodyState digState, SphereDungeonLayout layout,
        SegmentAllocation allocation, SphereDungeonLayout.LevelInfo level,
        int dungeonIndex, int remainingLevels, long minAbsZ, long maxAbsZ,
        int zDirection = 0)
    {
        _sphere = sphere;
        _config = config;
        _segSize = segSize;
        _rng = rng;
        _digState = digState;
        _layout = layout;
        _allocation = allocation;
        _level = level;
        _dungeonIndex = dungeonIndex;
        _remainingLevels = remainingLevels;
        _minAbsZ = minAbsZ;
        _maxAbsZ = maxAbsZ;
        _zDirection = zDirection;
        _grid = new PlacementGrid(config.MinimumStructureSpacing);
        _maxRooms = config.RoomCount;
        _minRooms = config.MinRoomCount;

        if (config.EnableCircles) _enabledShapes.Add(DungeonRoomShape.Circle);
        if (config.EnableSquares) _enabledShapes.Add(DungeonRoomShape.Square);
        if (config.EnableRectangles) _enabledShapes.Add(DungeonRoomShape.Rectangle);
        if (config.EnablePolygons) _enabledShapes.Add(DungeonRoomShape.Polygon);
        if (_enabledShapes.Count == 0)
            _enabledShapes.AddRange([DungeonRoomShape.Circle, DungeonRoomShape.Square, DungeonRoomShape.Rectangle]);
    }

    /// <summary>Stairs that were placed during generation and need to be connected to the next level.</summary>
    public List<PlacedStairs> StairsOut { get; } = [];

    /// <summary>
    /// Generates the level starting from the given entrance position and direction.
    /// </summary>
    /// <param name="isSurfaceEntrance">
    /// <c>true</c> for the first level of a dungeon (the one connected to the
    /// planet surface). Child levels reached via staircases pass <c>false</c> so
    /// that their landing junction is marked <see cref="JunctionType.CorridorToStairsBottom"/>
    /// instead of <see cref="JunctionType.DungeonEntranceStairs"/>.
    /// </param>
    public void Generate(long entranceX, long entranceY, CardinalDirection entranceDir, bool isSurfaceEntrance = true)
    {
        // Place entrance junction — try the random size first, then fall back
        // to smaller sizes and nudge inward if the position is near the sphere
        // edge and the footprint doesn't fit.
        var corridorWidth = _rng.Next(
            Math.Max(1, _config.MinCorridorWidth),
            Math.Max(2, _config.MaxCorridorWidth + 1));
        var entranceSize = corridorWidth;

        // Surface entrance uses DungeonEntranceStairs; stair landings on deeper
        // levels use CorridorToStairsBottom so only one entrance exists per dungeon.
        var junctionType = isSurfaceEntrance
            ? JunctionType.DungeonEntranceStairs
            : JunctionType.CorridorToStairsBottom;

        PlacedJunction? entranceJunction = null;
        var ex = entranceX;
        var ey = entranceY;
        // Nudge inward (forward from entrance = opposite of incoming direction)
        var forwardDir = PlacementGrid.Opposite(entranceDir);
        var (stepDx, stepDy) = RoomShapeGenerator.DirectionOffset(forwardDir);

        for (var nudge = 0; nudge < 32 && entranceJunction == null; nudge++)
        {
            // Try decreasing sizes at each nudge position
            for (var sz = entranceSize; sz >= 1 && entranceJunction == null; sz--)
            {
                entranceJunction = TryPlaceJunction(
                    ex, ey, sz,
                    junctionType, entranceDir, -1);
                if (entranceJunction != null)
                    entranceSize = sz;
            }

            if (entranceJunction == null)
            {
                // Step one tile inward (toward sphere center)
                ex += stepDx;
                ey += stepDy;
            }
        }

        if (entranceJunction == null)
            return;

        // Record the confirmed entrance position so EnterUnderground can look it up
        // directly — only for the actual surface entrance (level 0) so that deeper
        // levels don't overwrite it with their stair landing coordinates.
        if (isSurfaceEntrance)
            _digState.SetDungeonEntrance(_dungeonIndex, ex, ey, _level.AbsZ);

        // Enqueue corridor from entrance (use actual placed position)
        var outputs = PlacementGrid.GetJunctionOutputs(junctionType, entranceDir);
        foreach (var outDir in outputs)
        {
            var (ox, oy) = StepFrom(ex, ey, entranceSize, outDir);
            _stack.Push(new GenerationJob(GenerationJobKind.Corridor, _level.Index, _dungeonIndex, ox, oy, outDir, corridorWidth, entranceJunction.Value.Id));
        }

        // Process stack (depth-first: fully trace each branch before the next)
        while (_stack.Count > 0)
        {
            var job = _stack.Pop();

            switch (job.Kind)
            {
                case GenerationJobKind.Corridor:
                    ProcessCorridor(job);
                    break;
                case GenerationJobKind.JunctionOrRoom:
                    ProcessJunctionOrRoom(job);
                    break;
                case GenerationJobKind.RoomFromDoor:
                    ProcessRoomFromDoor(job);
                    break;
                case GenerationJobKind.Stairs:
                    ProcessStairs(job);
                    break;
            }
        }

        // Close any incomplete junctions as dead ends (already handled by queue exhaustion)
        // Ensure minimum rooms met by forcing placement near existing structures
        while (_roomCount < _minRooms)
        {
            if (!ForceRoomPlacement())
                break;
        }

        // If no stair was placed during normal generation, force one on the
        // last room or corridor so the dungeon continues to the next level.
        ForceStairPlacement();
    }

    // ──────────────────────────────────────────────────────────────
    //  Queue processors
    // ──────────────────────────────────────────────────────────────

    private void ProcessCorridor(GenerationJob job)
    {
        var corridorWidth = Math.Max(1, job.CorridorWidth);
        var minLen = Math.Max(1, _config.MinCorridorLength);
        var maxLen = Math.Max(minLen + 1, _config.MaxCorridorLength + 1);
        var desiredLength = _rng.Next(minLen, maxLen);

        // Try placing the corridor, shrinking length on overlap
        PlacedCorridor? placed = null;
        for (var len = desiredLength; len >= 1; len--)
        {
            placed = TryPlaceCorridor(job.AbsX, job.AbsY, len, corridorWidth, job.Direction, job.ParentStructureId, job.GrandparentStructureId);
            if (placed != null) break;
        }

        if (placed == null)
        {
            // Can't place even a 1-tile corridor — place dead end junction
            TryPlaceJunction(job.AbsX, job.AbsY, corridorWidth, JunctionType.DeadEnd, PlacementGrid.Opposite(job.Direction), job.ParentStructureId, job.GrandparentStructureId);
            return;
        }

        var corridor = placed.Value;

        // Place doors along corridor
        PlaceCorridorDoors(corridor);

        // At corridor end: junction or room — unless the stair roll fires
        var (endX, endY) = PlacementGrid.CorridorEnd(corridor.StartAbsX, corridor.StartAbsY, corridor.Length, corridor.Direction);
        var (nextX, nextY) = Step(endX, endY, corridor.Direction);

        if (_canGenerateStairs && _rng.Next(100) < _config.StairChancePercent)
        {
            _stack.Push(new GenerationJob(
                GenerationJobKind.Stairs, _level.Index, _dungeonIndex,
                nextX, nextY, corridor.Direction, corridorWidth, corridor.Id, job.ParentStructureId,
                StairOrigin: JunctionType.CorridorToStairsTop));
        }
        else
        {
            _stack.Push(new GenerationJob(
                GenerationJobKind.JunctionOrRoom, _level.Index, _dungeonIndex,
                nextX, nextY, corridor.Direction, corridorWidth, corridor.Id, job.ParentStructureId));
        }
    }

    private void ProcessJunctionOrRoom(GenerationJob job)
    {
        if (_roomCount >= _maxRooms)
        {
            // Max rooms reached — place dead end
            TryPlaceJunction(job.AbsX, job.AbsY, job.CorridorWidth, JunctionType.DeadEnd, PlacementGrid.Opposite(job.Direction), job.ParentStructureId, job.GrandparentStructureId);
            return;
        }

        // Roll: junction vs room
        var junctionChance = _config.JunctionRoomChancePercent;
        var roll = _rng.Next(100);

        if (roll < junctionChance)
        {
            // Place a junction
            var jType = PickJunctionType();
            var entrySide = PlacementGrid.Opposite(job.Direction);
            var junction = TryPlaceJunction(job.AbsX, job.AbsY, job.CorridorWidth, jType, entrySide, job.ParentStructureId, job.GrandparentStructureId);

            if (junction == null)
            {
                // Fallback: dead end
                TryPlaceJunction(job.AbsX, job.AbsY, job.CorridorWidth, JunctionType.DeadEnd, entrySide, job.ParentStructureId, job.GrandparentStructureId);
                return;
            }

            // Eagerly place output corridors so all junction arms are reserved
            // before any single branch expands depth-first.
            var outputs = PlacementGrid.GetJunctionOutputs(junction.Value.Type, junction.Value.IncomingDirection);
            foreach (var outDir in outputs)
            {
                var (ox, oy) = StepFrom(junction.Value.CenterAbsX, junction.Value.CenterAbsY, junction.Value.Size, outDir);
                ProcessCorridor(new GenerationJob(GenerationJobKind.Corridor, _level.Index, _dungeonIndex, ox, oy, outDir, job.CorridorWidth, junction.Value.Id, job.ParentStructureId));
            }

            }
        else
        {
            // Place a room
            var room = TryPlaceRoom(job.AbsX, job.AbsY, job.ParentStructureId, job.GrandparentStructureId);
            if (room == null)
            {
                TryPlaceJunction(job.AbsX, job.AbsY, job.CorridorWidth, JunctionType.DeadEnd, PlacementGrid.Opposite(job.Direction), job.ParentStructureId, job.GrandparentStructureId);
                return;
            }

            // Stair roll: 50/50 (configurable) chance to place stairs from the room
            if (_canGenerateStairs && _rng.Next(100) < _config.StairChancePercent)
            {
                _stack.Push(new GenerationJob(
                    GenerationJobKind.Stairs, _level.Index, _dungeonIndex,
                    room.Value.CenterAbsX, room.Value.CenterAbsY,
                    job.Direction, job.CorridorWidth, room.Value.Id, job.ParentStructureId,
                    StairOrigin: JunctionType.RoomStairs));
            }
            else
            {
                // Room doors → enqueue RoomFromDoor jobs
                PlaceRoomDoors(room.Value, job.CorridorWidth);
            }
        }
    }

    private void ProcessRoomFromDoor(GenerationJob job)
    {
        // Find the parent door so we can remove it if room placement fails
        PlacedDoor? parentDoor = null;
        foreach (var d in _doors)
        {
            if (d.Id == job.ParentStructureId)
            {
                parentDoor = d;
                break;
            }
        }

        if (_roomCount >= _maxRooms)
        {
            if (parentDoor is not null) RemovePlacedDoor(parentDoor.Value);
            return;
        }

        var room = TryPlaceRoom(job.AbsX, job.AbsY, job.ParentStructureId, job.GrandparentStructureId);
        if (room != null)
        {
            PlaceRoomDoors(room.Value, job.CorridorWidth);
        }
        else
        {
            if (parentDoor is not null) RemovePlacedDoor(parentDoor.Value);
        }
    }

    private void ProcessStairs(GenerationJob job)
    {
        if (!_canGenerateStairs) return;

        // Compute the next level Z dynamically
        var spacing = _config.MaxLevelSpacing > _config.MinLevelSpacing
            ? _rng.Next(Math.Max(1, _config.MinLevelSpacing), _config.MaxLevelSpacing + 1)
            : Math.Max(1, _config.MinLevelSpacing);

        var nextLevelIndex = _level.Index + 1;
        var nextLevel = TryComputeNextLevel(
            _sphere, _segSize, _level.AbsZ, _minAbsZ, _maxAbsZ,
            spacing, _dungeonIndex, nextLevelIndex, _allocation, _zDirection);

        if (nextLevel == null) return;

        _stairPlaced = true;
        var next = nextLevel.Value;

        // Carve the staircase between this level and the next
        var upperZ = Math.Max(_level.AbsZ, next.AbsZ);
        var lowerZ = Math.Min(_level.AbsZ, next.AbsZ);

        StairGenerator.CarveStaircase(
            _sphere, _segSize, _digState, _allocation,
            job.AbsX, job.AbsY,
            upperZ, lowerZ,
            job.CorridorWidth, job.Direction, job.StairOrigin);

        var stairsId = _digState.NextStructureId();
        StairsOut.Add(new PlacedStairs(
            stairsId, _dungeonIndex,
            job.AbsX, job.AbsY,
            upperZ, lowerZ,
            job.CorridorWidth, job.Direction, job.StairOrigin));
        _digState.RegisterStructure(stairsId, new StructureDisplayInfo($"Stairs ({job.StairOrigin})", [
            ("Dungeon Index", $"{_dungeonIndex}"),
            ("Level Index", $"{_level.Index}"),
            ("Origin", $"{job.StairOrigin}"),
            ("Width", $"{job.CorridorWidth}"),
            ("Start", $"({job.AbsX}, {job.AbsY})"),
            ("Upper Z", $"{upperZ}"),
            ("Lower Z", $"{lowerZ}"),
        ]));

        // Register the new level in the layout
        _layout.Levels.Add(next);

        // Recursively generate the next level from the bottom of the staircase
        var (dirX, dirY) = RoomShapeGenerator.DirectionOffset(job.Direction);
        var dZ = upperZ - lowerZ;
        var bottomX = job.AbsX + (long)(dirX * dZ);
        var bottomY = job.AbsY + (long)(dirY * dZ);
        var entranceDir = PlacementGrid.Opposite(job.Direction);
        var childGen = new DungeonLevelGenerator(
            _sphere, _config, _segSize, _rng, _digState, _layout,
            _allocation, next, _dungeonIndex,
            _remainingLevels - 1, _minAbsZ, _maxAbsZ, _zDirection);
        childGen.Generate(bottomX, bottomY, entranceDir, isSurfaceEntrance: false);
    }

    // ──────────────────────────────────────────────────────────────
    //  Structure placement helpers
    // ──────────────────────────────────────────────────────────────

    private PlacedCorridor? TryPlaceCorridor(
        long startX, long startY, int length, int width, CardinalDirection dir, int parentStructureId = -1, int grandparentStructureId = -1)
    {
        var (minX, minY, maxX, maxY) = PlacementGrid.CorridorBounds(startX, startY, length, width, dir);

        // Check sphere bounds and allocation
        if (!IsFootprintValid(minX, minY, maxX, maxY)) return null;
        if (!_grid.CanPlace(minX, minY, maxX, maxY, parentStructureId, grandparentStructureId)) return null;

        var id = _digState.NextStructureId();
        _grid.Occupy(minX, minY, maxX, maxY, id);
        _grid.RegisterParent(id, parentStructureId);
        CarveRect(minX, minY, maxX, maxY, _digState.SetCorridor);

        // Set direction on all corridor tiles
        for (var cy = minY; cy <= maxY; cy++)
        for (var cx = minX; cx <= maxX; cx++)
        {
            _digState.SetDirection(cx, cy, _level.AbsZ, (byte)dir);
            _digState.SetStructureId(cx, cy, _level.AbsZ, id);
        }

        // Center tile: direction arrow marker
        var (corEndX, corEndY) = PlacementGrid.CorridorEnd(startX, startY, length, dir);
        _digState.SetMarker((startX + corEndX) / 2, (startY + corEndY) / 2, _level.AbsZ, 1);

        // Input (start) and output (end) markers
        _digState.SetMarker(startX, startY, _level.AbsZ, 2);
        _digState.SetMarker(corEndX, corEndY, _level.AbsZ, 3);

        var corridor = new PlacedCorridor(id, _level.Index, _dungeonIndex, startX, startY, length, width, dir, CorridorType.Standard);
        _corridors.Add(corridor);
        _layout.Corridors.Add(new SphereDungeonLayout.CorridorInfo(_level.Index, startX, startY, length, width, dir, _dungeonIndex));
        _digState.RegisterStructure(id, new StructureDisplayInfo("Corridor", [
            ("Dungeon Index", $"{_dungeonIndex}"),
            ("Level Index", $"{_level.Index}"),
            ("Direction", $"{dir}"),
            ("Length", $"{length}"),
            ("Width", $"{width}"),
            ("Type", $"{CorridorType.Standard}"),
            ("Start", $"({startX}, {startY})"),
        ]));
        return corridor;
    }

    private PlacedJunction? TryPlaceJunction(
        long centerX, long centerY, int size, JunctionType type, CardinalDirection incoming, int parentStructureId = -1, int grandparentStructureId = -1)
    {
        var half = size / 2;
        var minX = centerX - half;
        var minY = centerY - half;
        var maxX = centerX + half;
        var maxY = centerY + half;

        if (!IsFootprintValid(minX, minY, maxX, maxY)) return null;
        if (!_grid.CanPlace(minX, minY, maxX, maxY, parentStructureId, grandparentStructureId)) return null;

        var id = _digState.NextStructureId();
        _grid.Occupy(minX, minY, maxX, maxY, id);
        _grid.RegisterParent(id, parentStructureId);

        var subtype = (byte)type;
        for (var jy = minY; jy <= maxY; jy++)
        for (var jx = minX; jx <= maxX; jx++)
        {
            // Skip junction/direction on tiles already marked as stairs (e.g. bottom
            // landing pad of a staircase from the previous level) so the stair
            // direction is preserved. IsStairs is checked before IsJunction in
            // rendering, so the junction flag would be hidden anyway.
            if (!_digState.IsStairs(jx, jy, _level.AbsZ))
            {
                _digState.SetJunction(jx, jy, _level.AbsZ, subtype);
                _digState.SetDirection(jx, jy, _level.AbsZ, (byte)incoming);
            }
            _digState.SetStructureId(jx, jy, _level.AbsZ, id);
            AssignMaterial(jx, jy, _level.AbsZ);
        }

        // Center tile: direction arrow marker
        _digState.SetMarker(centerX, centerY, _level.AbsZ, 1);

        // Input marker on the incoming edge
        var (inDx, inDy) = RoomShapeGenerator.DirectionOffset(incoming);
        _digState.SetMarker(centerX + inDx * half, centerY + inDy * half, _level.AbsZ, 2);

        // Output markers on each output edge
        var junctionOutputs = PlacementGrid.GetJunctionOutputs(type, incoming);
        foreach (var outDir in junctionOutputs)
        {
            var (oDx, oDy) = RoomShapeGenerator.DirectionOffset(outDir);
            _digState.SetMarker(centerX + oDx * half, centerY + oDy * half, _level.AbsZ, 3);
        }

        var junction = new PlacedJunction(id, _level.Index, _dungeonIndex, centerX, centerY, size, type, incoming);
        _junctions.Add(junction);

        _layout.Junctions.Add(new SphereDungeonLayout.JunctionInfo(_level.Index, centerX, centerY, size, type, _dungeonIndex));
        _digState.RegisterStructure(id, new StructureDisplayInfo($"Junction ({type})", [
            ("Dungeon Index", $"{_dungeonIndex}"),
            ("Level Index", $"{_level.Index}"),
            ("Type", $"{type}"),
            ("Direction", $"{incoming}"),
        ]));
        return junction;
    }

    private PlacedRoom? TryPlaceRoom(long nearX, long nearY, int parentStructureId = -1, int grandparentStructureId = -1)
    {
        for (var attempt = 0; attempt < _config.MaxPlacementAttempts; attempt++)
        {
            var shape = _enabledShapes[_rng.Next(_enabledShapes.Count)];
            var minRadius = Math.Max(1, _config.MinRoomSize / 2);
            var maxRadius = Math.Max(minRadius + 1, _config.MaxRoomSize / 2 + 1);
            var halfW = _rng.Next(minRadius, maxRadius);
            var halfH = shape == DungeonRoomShape.Rectangle ? _rng.Next(minRadius, maxRadius) : halfW;

            IReadOnlyList<(int DX, int DY)>? polyVerts;
            var footprint = RoomShapeGenerator.Generate(shape, halfW, halfH,
                _config.MinPolygonVertices, _config.MaxPolygonVertices, _rng, out polyVerts);

            if (footprint.Count == 0) continue; // Skip degenerate shapes

            // Position the room so a random footprint tile lands on the anchor,
            // guaranteeing physical connectivity to the corridor network.
            var anchorTile = footprint[_rng.Next(footprint.Count)];
            var cx = nearX - anchorTile.DX;
            var cy = nearY - anchorTile.DY;

            // Compute bounding box of footprint
            long fMinX = long.MaxValue, fMinY = long.MaxValue, fMaxX = long.MinValue, fMaxY = long.MinValue;
            foreach (var (dx, dy) in footprint)
            {
                var ax = cx + dx;
                var ay = cy + dy;
                if (ax < fMinX) fMinX = ax;
                if (ay < fMinY) fMinY = ay;
                if (ax > fMaxX) fMaxX = ax;
                if (ay > fMaxY) fMaxY = ay;
            }

            if (!IsFootprintValid(fMinX, fMinY, fMaxX, fMaxY)) continue;
            if (!_grid.CanPlace(fMinX, fMinY, fMaxX, fMaxY, parentStructureId, grandparentStructureId)) continue;

            // Strict check: no room footprint cell may physically overlap any
            // existing structure, even the parent.  The margin-based CanPlace
            // above ensures spacing is respected; this prevents the room from
            // growing back over the corridor that spawned it.
            var footprintOverlaps = false;
            foreach (var (dx, dy) in footprint)
            {
                if (_grid.IsOccupied(cx + dx, cy + dy))
                {
                    footprintOverlaps = true;
                    break;
                }
            }
            if (footprintOverlaps) continue;

            var id = _digState.NextStructureId();
            var absCells = new List<(long, long)>(footprint.Count);
            foreach (var (dx, dy) in footprint)
                absCells.Add((cx + dx, cy + dy));

            // Occupy the full bounding box so that corridors cannot slip
            // through gaps between footprint cells (e.g. circle corners).
            _grid.Occupy(fMinX, fMinY, fMaxX, fMaxY, id);
            _grid.RegisterParent(id, parentStructureId);
            foreach (var (ax, ay) in absCells)
            {
                _digState.SetRoom(ax, ay, _level.AbsZ);
                _digState.SetStructureId(ax, ay, _level.AbsZ, id);
                AssignMaterial(ax, ay, _level.AbsZ);
            }

            var layoutShape = shape switch
            {
                DungeonRoomShape.Circle => SphereDungeonLayout.RoomShape.Circle,
                DungeonRoomShape.Square => SphereDungeonLayout.RoomShape.Square,
                DungeonRoomShape.Rectangle => SphereDungeonLayout.RoomShape.Rectangle,
                _ => SphereDungeonLayout.RoomShape.Polygon
            };

            var room = new PlacedRoom(id, _level.Index, _dungeonIndex, cx, cy, halfW, halfH, shape, RoomType.Normal, polyVerts, footprint);
            _rooms.Add(room);
            _roomCount++;
            _layout.Rooms.Add(new SphereDungeonLayout.RoomInfo(_level.Index, cx, cy, Math.Max(halfW, halfH), layoutShape, _dungeonIndex));
            _digState.RegisterStructure(id, new StructureDisplayInfo("Room", [
                ("Dungeon Index", $"{_dungeonIndex}"),
                ("Level Index", $"{_level.Index}"),
                ("Width", $"{halfW * 2}"),
                ("Height", $"{halfH * 2}"),
                ("Shape", $"{shape}"),
                ("CenterAbsX", $"{cx}"),
                ("CenterAbsY", $"{cy}"),
            ]));

            return room;
        }

        return null;
    }

    // ──────────────────────────────────────────────────────────────
    //  Door placement
    // ──────────────────────────────────────────────────────────────

    private void PlaceCorridorDoors(PlacedCorridor corridor)
    {
        var minDoors = Math.Max(0, _config.MinDoorsPerCorridor);
        var maxDoors = Math.Max(minDoors, _config.MaxDoorsPerCorridor);
        var doorCount = _rng.Next(minDoors, maxDoors + 1);
        doorCount = Math.Min(doorCount, corridor.Length);

        if (doorCount <= 0) return;

        // Pick random positions along corridor for doors on either wall
        var positions = new List<int>();
        for (var i = 0; i < corridor.Length; i++)
            positions.Add(i);

        Shuffle(positions, _rng);

        var placedCount = 0;
        var doorPositions = new List<long>(); // track absolute positions for spacing

        foreach (var pos in positions)
        {
            if (placedCount >= doorCount) break;
            if (_roomCount >= _maxRooms) break;

            // Pick a wall side (left or right of corridor direction)
            var side = _rng.Next(2) == 0
                ? PlacementGrid.TurnRight(corridor.Direction)
                : PlacementGrid.TurnLeft(corridor.Direction);

            var (dx, dy) = RoomShapeGenerator.DirectionOffset(corridor.Direction);
            var (sx, sy) = RoomShapeGenerator.DirectionOffset(side);
            var halfW = corridor.Width / 2;

            var doorAbsX = corridor.StartAbsX + (long)(dx * pos) + (long)(sx * (halfW + 1));
            var doorAbsY = corridor.StartAbsY + (long)(dy * pos) + (long)(sy * (halfW + 1));

            // Check minimum door spacing
            var tooClose = false;
            foreach (var prev in doorPositions)
            {
                if (Math.Abs(pos - prev) < _config.MinimumDoorSpacing)
                {
                    tooClose = true;
                    break;
                }
            }
            if (tooClose) continue;

            var doorWidth = _rng.Next(
                Math.Max(1, _config.MinDoorWidth),
                Math.Max(2, _config.MaxDoorWidth + 1));
            doorWidth = Math.Min(doorWidth, corridor.Length);

            var door = TryPlaceDoor(doorAbsX, doorAbsY, doorWidth, side, corridor.Id);
            if (door == null) continue;

            // Try to place a room behind the door immediately.
            // If the room fails, remove the door to prevent orphaned doors.
            var (stepX, stepY) = Step(doorAbsX, doorAbsY, side);
            var room = TryPlaceRoom(stepX, stepY, door.Value.Id, corridor.Id);
            if (room != null)
            {
                doorPositions.Add(pos);
                placedCount++;
                PlaceRoomDoors(room.Value, corridor.Width);
            }
            else
            {
                RemovePlacedDoor(door.Value);
            }
        }
    }

    private void PlaceRoomDoors(PlacedRoom room, int corridorWidth)
    {
        if (_roomCount >= _maxRooms) return;

        var minDoors = Math.Max(0, _config.MinDoorsPerRoom);
        var maxDoors = Math.Max(minDoors, _config.MaxDoorsPerRoom);
        var doorCount = _rng.Next(minDoors, maxDoors + 1);

        if (doorCount <= 0) return;

        // Use the stored footprint to get accurate wall tiles (avoids polygon RNG drift)
        var footprint = room.Footprint;

        var faces = new[] { CardinalDirection.North, CardinalDirection.East, CardinalDirection.South, CardinalDirection.West };
        var placedCount = 0;

        for (var attempt = 0; attempt < doorCount * 3 && placedCount < doorCount; attempt++)
        {
            var face = faces[_rng.Next(faces.Length)];
            var wallTiles = RoomShapeGenerator.GetWallTiles(room.CenterAbsX, room.CenterAbsY, footprint, face);
            if (wallTiles.Count == 0) continue;

            var wallIdx = _rng.Next(wallTiles.Count);
            var (doorX, doorY) = wallTiles[wallIdx];
            var (outsideX, outsideY) = Step(doorX, doorY, face);

            var doorWidth = _rng.Next(
                Math.Max(1, _config.MinDoorWidth),
                Math.Max(2, _config.MaxDoorWidth + 1));

            var door = TryPlaceDoor(outsideX, outsideY, doorWidth, face, room.Id);
            if (door != null)
            {
                placedCount++;
                var (stepX, stepY) = Step(outsideX, outsideY, face);
                _stack.Push(new GenerationJob(
                    GenerationJobKind.Corridor,
                    _level.Index, _dungeonIndex,
                    stepX, stepY, face, corridorWidth, door.Value.Id, room.Id));
            }
        }
    }

    private PlacedDoor? TryPlaceDoor(long absX, long absY, int width, CardinalDirection face, int parentStructureId)
    {
        // Door is 1 tile deep, width tiles wide perpendicular to face
        var (perpX, perpY) = face is CardinalDirection.North or CardinalDirection.South
            ? (1, 0) : (0, 1);

        var halfW = width / 2;
        var minX = absX - perpX * halfW;
        var minY = absY - perpY * halfW;
        var maxX = absX + perpX * halfW;
        var maxY = absY + perpY * halfW;

        if (!IsFootprintValid(minX, minY, maxX, maxY)) return null;
        if (!_grid.CanPlace(minX, minY, maxX, maxY, parentStructureId)) return null;

        var id = _digState.NextStructureId();
        _grid.Occupy(minX, minY, maxX, maxY, id);
        _grid.RegisterParent(id, parentStructureId);

        for (var py = minY; py <= maxY; py++)
        for (var px = minX; px <= maxX; px++)
        {
            _digState.SetDoor(px, py, _level.AbsZ);
            _digState.SetStructureId(px, py, _level.AbsZ, id);
            AssignMaterial(px, py, _level.AbsZ);
        }

        var door = new PlacedDoor(id, _level.Index, _dungeonIndex, absX, absY, width, face);
        _doors.Add(door);
        _layout.Doors.Add(new SphereDungeonLayout.DoorInfo(_level.Index, absX, absY, width, face, _dungeonIndex));
        _digState.RegisterStructure(id, new StructureDisplayInfo("Door", [
            ("Dungeon Index", $"{_dungeonIndex}"),
            ("Level Index", $"{_level.Index}"),
            ("Width", $"{width}"),
            ("AbsX", $"{absX}"),
            ("AbsY", $"{absY}"),
        ]));
        return door;
    }

    /// <summary>
    /// Removes a previously placed door: clears its voxels from the dig state,
    /// frees its grid cells, and removes it from the layout and local tracking lists.
    /// Used when a door's target room could not be placed, preventing orphaned doors.
    /// </summary>
    private void RemovePlacedDoor(PlacedDoor door)
    {
        var (perpX, perpY) = door.FaceDirection is CardinalDirection.North or CardinalDirection.South
            ? (1, 0) : (0, 1);
        var halfW = door.Width / 2;
        var minX = door.AbsX - perpX * halfW;
        var minY = door.AbsY - perpY * halfW;
        var maxX = door.AbsX + perpX * halfW;
        var maxY = door.AbsY + perpY * halfW;

        for (var py = minY; py <= maxY; py++)
        for (var px = minX; px <= maxX; px++)
            _digState.UnsetDoor(px, py, _level.AbsZ);

        _grid.Unoccupy(minX, minY, maxX, maxY);
        _doors.Remove(door);
        _layout.Doors.RemoveAll(d => d.AbsX == door.AbsX && d.AbsY == door.AbsY
                                  && d.LevelIndex == door.LevelIndex && d.DungeonIndex == door.DungeonIndex);
    }

    // ──────────────────────────────────────────────────────────────
    //  Junction type selection (weighted percentages)
    // ──────────────────────────────────────────────────────────────

    private JunctionType PickJunctionType()
    {
        var roll = _rng.Next(100);
        var cumulative = 0;

        cumulative += _config.CrossJunctionPercent;
        if (roll < cumulative) return JunctionType.Cross;

        cumulative += _config.TJunctionPercent;
        if (roll < cumulative) return JunctionType.TJunction;

        cumulative += _config.RightTurnPercent;
        if (roll < cumulative) return JunctionType.RightTurn;

        cumulative += _config.LeftTurnPercent;
        if (roll < cumulative) return JunctionType.LeftTurn;

        return JunctionType.DeadEnd;
    }

    // ──────────────────────────────────────────────────────────────
    //  Force room placement (to meet MinRoomCount)
    // ──────────────────────────────────────────────────────────────

    private bool ForceRoomPlacement()
    {
        // Try placing a room near an existing corridor end or junction output
        var candidates = new List<(long X, long Y, int ParentId)>();
        foreach (var c in _corridors)
        {
            var (ex, ey) = PlacementGrid.CorridorEnd(c.StartAbsX, c.StartAbsY, c.Length, c.Direction);
            var (nx, ny) = Step(ex, ey, c.Direction);
            candidates.Add((nx, ny, c.Id));
        }
        foreach (var j in _junctions)
        {
            var outputs = PlacementGrid.GetJunctionOutputs(j.Type, j.IncomingDirection);
            foreach (var outDir in outputs)
            {
                var (ox, oy) = StepFrom(j.CenterAbsX, j.CenterAbsY, j.Size, outDir);
                candidates.Add((ox, oy, j.Id));
            }
        }

        Shuffle(candidates, _rng);

        foreach (var (cx, cy, pid) in candidates)
        {
            var room = TryPlaceRoom(cx, cy, pid);
            if (room != null) return true;
        }

        return false;
    }

    // ──────────────────────────────────────────────────────────────
    //  Force stair placement (when queue exhausts without stairs)
    // ──────────────────────────────────────────────────────────────

    private void ForceStairPlacement()
    {
        if (_stairPlaced || _remainingLevels <= 0) return;

        // Determine anchor: last room or last corridor, whichever was placed later (higher Id)
        long anchorX, anchorY;
        CardinalDirection anchorDir;
        int anchorWidth;
        JunctionType origin;

        var lastRoom = _rooms.Count > 0 ? _rooms[^1] : (PlacedRoom?)null;
        var lastCorridor = _corridors.Count > 0 ? _corridors[^1] : (PlacedCorridor?)null;

        if (lastRoom != null && (lastCorridor == null || lastRoom.Value.Id > lastCorridor.Value.Id))
        {
            var room = lastRoom.Value;
            anchorX = room.CenterAbsX;
            anchorY = room.CenterAbsY;
            anchorDir = (CardinalDirection)_rng.Next(4);
            anchorWidth = Math.Max(1, _config.MinCorridorWidth);
            origin = JunctionType.RoomStairs;
        }
        else if (lastCorridor != null)
        {
            var corridor = lastCorridor.Value;
            var (endX, endY) = PlacementGrid.CorridorEnd(corridor.StartAbsX, corridor.StartAbsY, corridor.Length, corridor.Direction);
            anchorX = endX;
            anchorY = endY;
            anchorDir = corridor.Direction;
            anchorWidth = corridor.Width;
            origin = JunctionType.CorridorToStairsTop;
        }
        else
        {
            return; // No structures placed at all — nothing to attach stairs to
        }

        // Use the same logic as ProcessStairs
        ProcessStairs(new GenerationJob(
            GenerationJobKind.Stairs, _level.Index, _dungeonIndex,
            anchorX, anchorY, anchorDir, anchorWidth, -1, -1,
            StairOrigin: origin));
    }

    // ──────────────────────────────────────────────────────────────
    //  Validation helpers
    // ──────────────────────────────────────────────────────────────

    private bool IsFootprintValid(long minX, long minY, long maxX, long maxY)
    {
        // Check that the footprint is within the sphere cross-section
        var R = _sphere.Radius;
        var worldZ = _level.AbsZ / (double)_segSize;
        var dz = worldZ - _sphere.CenterZ;
        var xyRadiusSq = R * R - dz * dz;
        if (xyRadiusSq <= 0) return false;

        // Check corners
        foreach (var (tx, ty) in new[] { (minX, minY), (maxX, minY), (minX, maxY), (maxX, maxY) })
        {
            var worldX = (tx + 0.5) / _segSize;
            var worldY = (ty + 0.5) / _segSize;
            var dx = worldX - _sphere.CenterX;
            var dy = worldY - _sphere.CenterY;
            if (dx * dx + dy * dy > xyRadiusSq) return false;

            if (!_allocation.IsTileInAllocatedSegment(tx, ty, _level.AbsZ, _segSize))
                return false;
        }

        return true;
    }

    private void CarveRect(long minX, long minY, long maxX, long maxY, Action<long, long, long> setter)
    {
        for (var y = minY; y <= maxY; y++)
        for (var x = minX; x <= maxX; x++)
        {
            setter(x, y, _level.AbsZ);
            AssignMaterial(x, y, _level.AbsZ);
        }
    }

    /// <summary>
    /// Resolves the natural material for the given voxel position using the body's
    /// <see cref="BodyMaterialProfile"/> and assigns it to the dig state.
    /// No-op if no profile is configured.
    /// </summary>
    private void AssignMaterial(long absX, long absY, long absZ)
    {
        var profile = _digState.MaterialProfile;
        if (profile is null) return;
        var materialId = MaterialResolver.Resolve(profile, _sphere, _segSize, absX, absY, absZ);
        _digState.SetMaterialId(absX, absY, absZ, materialId);
    }

    // ──────────────────────────────────────────────────────────────
    //  Next-level computation (dynamic Z allocation)
    // ──────────────────────────────────────────────────────────────

    private const int BoundaryMargin = 4;

    /// <summary>
    /// Computes the next level's Z position by stepping in the given Z direction.
    /// The direction is determined once when the dungeon is created (based on
    /// whether the entrance is above or below the sphere center) and is kept
    /// consistent for all subsequent levels to prevent overlap.
    /// Returns null if the candidate Z is outside the valid range or has an
    /// insufficient cross-section.
    /// </summary>
    internal static SphereDungeonLayout.LevelInfo? TryComputeNextLevel(
        SphereRegionShape sphere, int segSize,
        long currentAbsZ, long minAbsZ, long maxAbsZ,
        int spacing, int dungeonIndex, int levelIndex,
        SegmentAllocation allocation, int zDirection)
    {
        var nextAbsZ = currentAbsZ + (long)zDirection * spacing;

        if (nextAbsZ < minAbsZ || nextAbsZ > maxAbsZ)
            return null;

        var worldZ = nextAbsZ / (double)segSize;
        var dz = worldZ - sphere.CenterZ;
        var xyRadiusSq = sphere.Radius * sphere.Radius - dz * dz;
        if (xyRadiusSq <= 0) return null;

        var xyRadiusTiles = Math.Sqrt(xyRadiusSq) * segSize;
        if (xyRadiusTiles < BoundaryMargin + 4) return null;

        // Verify at least one allocated segment covers this Z
        var segZ = (long)Math.Floor(worldZ);
        var bbox = sphere.BoundingBox;
        for (var sy = bbox.Min.SegY; sy <= bbox.Max.SegY; sy++)
        for (var sx = bbox.Min.SegX; sx <= bbox.Max.SegX; sx++)
        {
            if (allocation.IsSegmentAllocated(new SegmentAddress(sx, sy, segZ)))
                return new SphereDungeonLayout.LevelInfo(levelIndex, nextAbsZ, worldZ, xyRadiusTiles, dungeonIndex);
        }

        return null;
    }

    // ──────────────────────────────────────────────────────────────
    //  Utility
    // ──────────────────────────────────────────────────────────────

    private static (long X, long Y) Step(long x, long y, CardinalDirection dir)
    {
        var (dx, dy) = RoomShapeGenerator.DirectionOffset(dir);
        return (x + dx, y + dy);
    }

    /// <summary>
    /// Steps from the edge of a structure (square with given size) in the given direction.
    /// </summary>
    private static (long X, long Y) StepFrom(long centerX, long centerY, int size, CardinalDirection dir)
    {
        var half = size / 2 + 1;
        var (dx, dy) = RoomShapeGenerator.DirectionOffset(dir);
        return (centerX + dx * half, centerY + dy * half);
    }

    private static void Shuffle<T>(List<T> list, Random rng)
    {
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
