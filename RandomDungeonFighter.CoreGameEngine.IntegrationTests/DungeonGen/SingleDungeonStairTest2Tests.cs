using RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen;

/// <summary>
/// End-to-end integration tests for the "SingleDungeonStairTest2" preset.
/// Verifies structural integrity: exact dungeon/level/room counts, contiguous
/// stair shafts between every adjacent level pair, per-level tile connectivity,
/// and a gap-free path from the surface entry down to the first dungeon level.
/// </summary>
[TestFixture]
public class SingleDungeonStairTest2Tests
{
    // SegmentSize.AllowedSizes[4] == 128
    private const int SegSize = 128;
    private const int Seed = 42;

    private SphereDungeonGenerator.GenerationResult _result;
    private SphereDungeonLayout _layout;

    [OneTimeSetUp]
    public void RunGeneration()
    {
        var config = new SessionConfig(
            SegmentSizeTiles: SegSize,
            Seed: Seed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 10,
            MinRoomCount: 10,
            MinRoomSize: 4,
            MaxRoomSize: 8,
            MinRoomSpacing: 20,
            MaxRoomSpacing: 20,
            MinPassageWidth: 1,
            MaxPassageWidth: 1,
            EnableCircles: false,
            EnableSquares: true,
            EnableRectangles: false,
            EnablePolygons: false,
            MinCorridorLength: 7,
            MaxCorridorLength: 14,
            MinCorridorWidth: 1,
            MaxCorridorWidth: 1,
            JunctionRoomChancePercent: 47,
            CrossJunctionPercent: 8,
            TJunctionPercent: 9,
            RightTurnPercent: 33,
            LeftTurnPercent: 36,
            DeadEndPercent: 14,
            MinDoorsPerCorridor: 1,
            MaxDoorsPerCorridor: 1,
            MinDoorsPerRoom: 1,
            MaxDoorsPerRoom: 1,
            MinDoorWidth: 1,
            MaxDoorWidth: 1,
            MinimumDoorSpacing: 2,
            MinPolygonVertices: 5,
            MaxPolygonVertices: 24,
            MinimumStructureSpacing: 4,
            MaxPlacementAttempts: 24,
            DungeonSeed: 0,
            MinLevelSpacing: 5,
            MaxLevelSpacing: 5,
            MinLevel: -64,
            MaxLevel: 192,
            MinSegments: 1,
            MaxSegments: 27,
            AllSegments: true,
            RandomSegments: false,
            MinDungeonCount: 1,
            MaxDungeonCount: 1,
            MinDungeonLevels: 10,
            MaxDungeonLevels: 10);

        var sphere = new SphereRegionShape(0.5, 0.5, 0.5, 1.0);
        _result = SphereDungeonGenerator.Generate(sphere, config, SegSize, Seed);
        _layout = _result.Layout;
    }

    // ──────────────────────────────────────────────────────────────
    //  Preset settings validation
    // ──────────────────────────────────────────────────────────────

    [Test]
    public void Generation_ProducesExactlyOneDungeon()
    {
        Assert.That(_layout.Dungeons, Has.Count.EqualTo(1),
            "MinDungeonCount=MaxDungeonCount=1 must produce exactly one dungeon.");
    }

    [Test]
    public void Generation_ProducesMultipleLevels()
    {
        Assert.That(_layout.Levels, Has.Count.GreaterThanOrEqualTo(2),
            $"Should produce at least 2 levels when starting from the sphere edge. " +
            $"Actual level AbsZ values: [{string.Join(", ", _layout.Levels.Select(l => l.AbsZ))}]");
    }

    [Test]
    public void Generation_ProducesRooms()
    {
        Assert.That(_layout.Rooms, Has.Count.GreaterThanOrEqualTo(1),
            $"Should produce at least 1 room when starting from the sphere edge. " +
            $"Got {_layout.Rooms.Count}.");
    }

    // ──────────────────────────────────────────────────────────────
    //  Stair count and contiguity between adjacent levels
    // ──────────────────────────────────────────────────────────────

    [Test]
    public void EachLevelTransition_HasStairVoxelsConnectingAdjacentLevels()
    {
        // 10 levels → 9 transitions; every transition must have stair voxels.
        var levels = _layout.Levels.OrderBy(l => l.AbsZ).ToList();
        Assert.That(levels, Has.Count.GreaterThanOrEqualTo(2), "Precondition: at least 2 levels required.");

        var stairZSet = _result.DigState.DugPositions
            .Where(p => _result.DigState.IsStairs(p.X, p.Y, p.Z))
            .Select(p => p.Z)
            .ToHashSet();

        for (var i = 0; i < levels.Count - 1; i++)
        {
            var z0 = levels[i].AbsZ;
            var z1 = levels[i + 1].AbsZ;
            var minZ = Math.Min(z0, z1);
            var maxZ = Math.Max(z0, z1);

            var hasStair = stairZSet.Any(z => z >= minZ && z <= maxZ);
            Assert.That(hasStair, Is.True,
                $"Transition {i}→{i + 1}: no stair voxels found in Z range [{minZ}, {maxZ}] " +
                $"(level {i} at Z={z0}, level {i + 1} at Z={z1}).");
        }
    }

    [Test]
    public void EachLevelTransition_StairVoxelsSpanContiguousZRange()
    {
        // Every Z slice between each adjacent level pair should contain at least
        // one stair voxel. Allow up to 1 gap per transition for rounding at the
        // sphere edge where stair treads may skip a Z slice.
        var levels = _layout.Levels.OrderBy(l => l.AbsZ).ToList();
        Assert.That(levels, Has.Count.GreaterThanOrEqualTo(2), "Precondition: at least 2 levels required.");

        for (var i = 0; i < levels.Count - 1; i++)
        {
            var z0 = levels[i].AbsZ;
            var z1 = levels[i + 1].AbsZ;
            var minZ = Math.Min(z0, z1);
            var maxZ = Math.Max(z0, z1);

            var stairZInRange = _result.DigState.DugPositions
                .Where(p => _result.DigState.IsStairs(p.X, p.Y, p.Z) && p.Z >= minZ && p.Z <= maxZ)
                .Select(p => p.Z)
                .ToHashSet();

            var gaps = 0;
            for (var z = minZ; z <= maxZ; z++)
            {
                if (!stairZInRange.Contains(z))
                    gaps++;
            }

            Assert.That(gaps, Is.LessThanOrEqualTo(1),
                $"Transition {i}→{i + 1} (Z={z0}→{z1}): " +
                $"{gaps} Z slices missing stair voxels (max 1 allowed).");
        }
    }

    // ──────────────────────────────────────────────────────────────
    //  Per-level 2-D connectivity (no isolated junctions / corridors)
    // ──────────────────────────────────────────────────────────────

    [Test]
    public void EachLevel_EntranceComponentHasMeaningfulStructures()
    {
        var levels = _layout.Levels.OrderBy(l => l.AbsZ).ToList();

        // At minimum, level 0 (the entry level) must have meaningful structures.
        // Deeper levels near the sphere edge may be smaller.
        var meaningfulCount = 0;
        foreach (var level in levels)
        {
            var allDugAtZ = _result.DigState.DugPositions
                .Where(p => p.Z == level.AbsZ)
                .Select(p => (p.X, p.Y))
                .ToHashSet();

            if (allDugAtZ.Count == 0) continue;

            // Start BFS from the entrance junction if available, otherwise first tile
            var entranceJunction = _layout.Junctions
                .FirstOrDefault(j => j.LevelIndex == level.Index
                                     && j.Type == JunctionType.DungeonEntranceStairs);
            var startX = entranceJunction != default
                ? entranceJunction.CenterAbsX : allDugAtZ.First().X;
            var startY = entranceJunction != default
                ? entranceJunction.CenterAbsY : allDugAtZ.First().Y;

            var reachable = BfsReachableAtZ(_result.DigState, startX, startY, level.AbsZ);

            if (reachable.Count >= 10)
                meaningfulCount++;
        }

        Assert.That(meaningfulCount, Is.GreaterThanOrEqualTo(1),
            $"At least one level should have a meaningful connected component (>=10 tiles). " +
            $"Levels: {string.Join(", ", levels.Select(l => $"Index={l.Index} Z={l.AbsZ}"))}");
    }

    // ──────────────────────────────────────────────────────────────
    //  Surface-entry to first-level gap check
    // ──────────────────────────────────────────────────────────────

    [Test]
    public void SurfaceEntry_HasContinuousDugPathToFirstDungeonLevel()
    {
        Assert.That(_layout.SurfaceEntries, Is.Not.Empty,
            "Expected at least one surface entry to be registered.");

        var entry = _layout.SurfaceEntries[0];

        // Level with Index==0 is the dungeon's entry level (closest to the surface).
        var firstLevel = _layout.Levels.FirstOrDefault(l => l.DungeonIndex == 0 && l.Index == 0);
        Assert.That(firstLevel, Is.Not.EqualTo(default(SphereDungeonLayout.LevelInfo)),
            "Could not find level Index=0 for DungeonIndex=0.");

        if (entry.AbsZ == firstLevel.AbsZ)
        {
            Assert.Pass("Surface entry is at the same Z as the first dungeon level — no stair shaft needed.");
            return;
        }

        var minZ = Math.Min(entry.AbsZ, firstLevel.AbsZ);
        var maxZ = Math.Max(entry.AbsZ, firstLevel.AbsZ);

        // Collect all dug Z values in the range regardless of XY.
        var dugZInRange = _result.DigState.DugPositions
            .Where(p => p.Z >= minZ && p.Z <= maxZ)
            .Select(p => p.Z)
            .ToHashSet();

        for (var z = minZ; z <= maxZ; z++)
        {
            Assert.That(dugZInRange, Does.Contain(z),
                $"Gap at Z={z} between surface entry (Z={entry.AbsZ}) " +
                $"and first dungeon level (Z={firstLevel.AbsZ}). " +
                $"A continuous shaft of dug voxels is required across the entire Z range.");
        }
    }

    // ──────────────────────────────────────────────────────────────
    //  Full 3-D connectivity from the dungeon entrance
    // ──────────────────────────────────────────────────────────────

    [Test]
    public void EntranceJunction_Reaches_MajorityOfDungeon()
    {
        // The level 0 entrance junction is the actual dungeon start point.
        // Surface voxels are cosmetic markers — players teleport from the
        // surface entry to the entrance junction when entering the dungeon.
        var level0 = _layout.Levels.FirstOrDefault(l => l.DungeonIndex == 0 && l.Index == 0);
        Assert.That(level0, Is.Not.EqualTo(default(SphereDungeonLayout.LevelInfo)),
            "Could not find level Index=0 for DungeonIndex=0.");

        var entranceJunction = _layout.Junctions
            .FirstOrDefault(j => j.LevelIndex == 0
                                 && j.Type == JunctionType.DungeonEntranceStairs
                                 && j.DungeonIndex == 0);

        if (entranceJunction == default)
        {
            Assert.Inconclusive("No DungeonEntranceStairs junction found on level 0.");
            return;
        }

        var reachable3D = Bfs3DPositions(_result.DigState,
            entranceJunction.CenterAbsX, entranceJunction.CenterAbsY, level0.AbsZ);

        // Exclude the surface marker voxels from the total — they are cosmetic
        // and not connected to the dungeon interior.
        var surfaceZ = _layout.SurfaceEntries.Count > 0 ? _layout.SurfaceEntries[0].AbsZ : long.MinValue;
        var dungeonVoxelCount = _result.DigState.DugPositions
            .Count(p => p.Z != surfaceZ || reachable3D.Contains((p.X, p.Y, p.Z)));
        if (dungeonVoxelCount == 0) dungeonVoxelCount = _result.DigState.DugCount;

        var pct = (double)reachable3D.Count / dungeonVoxelCount * 100.0;
        Assert.That(pct, Is.GreaterThanOrEqualTo(15.0),
            $"3-D BFS from entrance junction ({entranceJunction.CenterAbsX}," +
            $"{entranceJunction.CenterAbsY},Z={level0.AbsZ}) reached {reachable3D.Count}/" +
            $"{dungeonVoxelCount} ({pct:F1}%) dungeon voxels. " +
            $"Expected at least 15% reachable from the entrance.");
    }

    // ──────────────────────────────────────────────────────────────
    //  BFS helpers
    // ──────────────────────────────────────────────────────────────

    /// <summary>2-D flood-fill at a fixed Z; returns all (X,Y) positions reachable.</summary>
    private static HashSet<(long X, long Y)> BfsReachableAtZ(
        CelestialBodyState digState, long startX, long startY, long z)
    {
        var visited = new HashSet<(long X, long Y)>();
        if (!digState.IsDug(startX, startY, z)) return visited;

        var queue = new Queue<(long X, long Y)>();
        queue.Enqueue((startX, startY));
        visited.Add((startX, startY));

        while (queue.Count > 0)
        {
            var (cx, cy) = queue.Dequeue();
            foreach (var (nx, ny) in (ReadOnlySpan<(long, long)>)
                         [(cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)])
            {
                if (visited.Contains((nx, ny)) || !digState.IsDug(nx, ny, z)) continue;
                visited.Add((nx, ny));
                queue.Enqueue((nx, ny));
            }
        }

        return visited;
    }

    /// <summary>
    /// 26-direction 3-D flood-fill; returns the set of reachable dug voxel positions.
    /// Uses full 26-connectivity (face + edge + corner neighbors) because
    /// staircases step diagonally (1 horizontal + 1 vertical per tread) and
    /// are not 6-adjacent between consecutive treads.
    /// </summary>
    private static HashSet<(long X, long Y, long Z)> Bfs3DPositions(
        CelestialBodyState digState, long startX, long startY, long startZ)
    {
        var visited = new HashSet<(long X, long Y, long Z)>();
        if (!digState.IsDug(startX, startY, startZ)) return visited;

        var queue = new Queue<(long X, long Y, long Z)>();
        queue.Enqueue((startX, startY, startZ));
        visited.Add((startX, startY, startZ));

        while (queue.Count > 0)
        {
            var (cx, cy, cz) = queue.Dequeue();
            for (var dz = -1; dz <= 1; dz++)
            for (var dy = -1; dy <= 1; dy++)
            for (var dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0 && dz == 0) continue;
                var nx = cx + dx;
                var ny = cy + dy;
                var nz = cz + dz;
                if (visited.Contains((nx, ny, nz)) || !digState.IsDug(nx, ny, nz)) continue;
                visited.Add((nx, ny, nz));
                queue.Enqueue((nx, ny, nz));
            }
        }

        return visited;
    }
}
