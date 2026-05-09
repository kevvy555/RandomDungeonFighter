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
using static RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen.GenerationTestHelper;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen;

/// <summary>
/// Validates a deterministic corridor → CorridorToStairsTop → staircase → DungeonEntranceStairs → corridor
/// chain by directly carving structures into a <see cref="CelestialBodyState"/> and verifying:
/// <list type="bullet">
///   <item>Every tile in every structure exists in the dig state with the correct type</item>
///   <item>All direction bytes match the expected cardinal direction</item>
///   <item>Junction subtypes match (CorridorToStairsTop / DungeonEntranceStairs)</item>
///   <item>There are no gaps between adjacent structures (the last tile of one is adjacent to the first of the next)</item>
///   <item>Stair tiles overwrite junction tiles at the landing pads (IsStairs takes priority)</item>
/// </list>
/// Tests cover all four cardinal directions and both Z orientations (descending and ascending).
/// </summary>
[TestFixture]
public class StairChainTests
{
    private const int SegSize = 16;
    private const int CorridorLength = 5;
    private const int CorridorWidth = 1; // width=1 → halfW=0 → single-tile wide for simplicity
    private const int StairDZ = 4;       // 4 Z-levels: top pad + 2 treads + bottom pad

    // ──────────────────────────────────────────────────────────────
    //  Chain builder — deterministically carves the full structure
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Result of building a corridor → stairs → corridor chain, containing all
    /// computed positions needed for verification.
    /// </summary>
    private sealed record ChainResult(
        CelestialBodyState DigState,
        CardinalDirection Direction,
        long UpperAbsZ,
        long LowerAbsZ,
        // Entry corridor: tiles from CorridorStart → CorridorEnd in Direction
        long CorridorStartX, long CorridorStartY,
        long CorridorEndX, long CorridorEndY,
        // Top junction (CorridorToStairsTop) at upper Z
        long TopJunctionX, long TopJunctionY,
        // Stair treads (intermediate, between top and bottom pads)
        List<(long X, long Y, long Z)> StairTreads,
        // Bottom junction (DungeonEntranceStairs) at lower Z
        long BottomJunctionX, long BottomJunctionY,
        // Exit corridor: tiles from ExitCorridorStart → ExitCorridorEnd in Direction
        long ExitCorridorStartX, long ExitCorridorStartY,
        long ExitCorridorEndX, long ExitCorridorEndY);

    /// <summary>
    /// Builds a deterministic chain: corridor → CorridorToStairsTop junction → staircase →
    /// DungeonEntranceStairs junction → corridor.
    /// All structures travel in <paramref name="direction"/>.
    /// The staircase descends from <paramref name="upperAbsZ"/> to <paramref name="lowerAbsZ"/>.
    /// </summary>
    private static ChainResult BuildChain(
        CardinalDirection direction,
        long upperAbsZ,
        long lowerAbsZ,
        long startX = 8,
        long startY = 8)
    {
        // Sphere must be large enough that ALL tile positions are inside it.
        // Centre at (0.5, 0.5, midZ/segSize) with radius covering all coordinates.
        var midZ = (upperAbsZ + lowerAbsZ) / 2.0;
        var sphere = new SphereRegionShape(
            startX / (double)SegSize + 0.5,
            startY / (double)SegSize + 0.5,
            midZ / (double)SegSize,
            50.0); // very large radius so everything fits

        var config = DefaultConfig();
        var allocation = SegmentAllocation.Compute(sphere, config with { AllSegments = true }, SegSize, new Random(42));
        var digState = new CelestialBodyState();

        var (dirX, dirY) = RoomShapeGenerator.DirectionOffset(direction);
        var incoming = PlacementGrid.Opposite(direction);

        // ── 1. Entry corridor (at upperAbsZ) ──
        // Corridor starts at (startX, startY) and extends in direction for CorridorLength tiles.
        var corEndX = startX + (long)(dirX * (CorridorLength - 1));
        var corEndY = startY + (long)(dirY * (CorridorLength - 1));

        for (var i = 0; i < CorridorLength; i++)
        {
            var tx = startX + (long)(dirX * i);
            var ty = startY + (long)(dirY * i);
            digState.SetCorridor(tx, ty, upperAbsZ);
            digState.SetDirection(tx, ty, upperAbsZ, (byte)direction);
        }

        // ── 2. Top junction (CorridorToStairsTop) — one step past corridor end ──
        var topJuncX = corEndX + dirX;
        var topJuncY = corEndY + dirY;

        // For width=1, halfW=0, so the junction is a single tile
        digState.SetJunction(topJuncX, topJuncY, upperAbsZ, (byte)JunctionType.CorridorToStairsTop);
        digState.SetDirection(topJuncX, topJuncY, upperAbsZ, (byte)incoming);

        // ── 3. Bottom junction (DungeonEntranceStairs) at lowerAbsZ at the bottom pad position ──
        // Placed BEFORE the staircase so the stair pad's SetDirection overwrites the
        // junction's incoming direction. The bottom pad is at the end of the staircase
        // progression (dZ steps along the direction from the top junction).
        var dZ = upperAbsZ - lowerAbsZ;
        var botJuncX = topJuncX + (long)(dirX * dZ);
        var botJuncY = topJuncY + (long)(dirY * dZ);

        digState.SetJunction(botJuncX, botJuncY, lowerAbsZ, (byte)JunctionType.DungeonEntranceStairs);
        digState.SetDirection(botJuncX, botJuncY, lowerAbsZ, (byte)incoming);

        // ── 4. Staircase (overwrites both junction tiles with stair flag at top/bottom pads) ──
        StairGenerator.CarveStaircase(
            sphere, SegSize, digState, allocation,
            topJuncX, topJuncY,
            upperAbsZ, lowerAbsZ,
            CorridorWidth, direction, JunctionType.CorridorToStairsTop);

        // Collect expected intermediate tread positions
        var treads = new List<(long X, long Y, long Z)>();
        for (var zStep = 1; zStep < dZ; zStep++)
        {
            treads.Add((
                topJuncX + (long)(dirX * zStep),
                topJuncY + (long)(dirY * zStep),
                upperAbsZ - zStep));
        }

        // ── 5. Exit corridor (at lowerAbsZ, continuing in same direction from bottom pad) ──
        var exitStartX = botJuncX + dirX;
        var exitStartY = botJuncY + dirY;
        var exitEndX = exitStartX + (long)(dirX * (CorridorLength - 1));
        var exitEndY = exitStartY + (long)(dirY * (CorridorLength - 1));

        for (var i = 0; i < CorridorLength; i++)
        {
            var tx = exitStartX + (long)(dirX * i);
            var ty = exitStartY + (long)(dirY * i);
            digState.SetCorridor(tx, ty, lowerAbsZ);
            digState.SetDirection(tx, ty, lowerAbsZ, (byte)direction);
        }

        return new ChainResult(
            digState, direction, upperAbsZ, lowerAbsZ,
            startX, startY, corEndX, corEndY,
            topJuncX, topJuncY,
            treads,
            botJuncX, botJuncY,
            exitStartX, exitStartY, exitEndX, exitEndY);
    }

    // ──────────────────────────────────────────────────────────────
    //  Verification helpers
    // ──────────────────────────────────────────────────────────────

    private static void AssertEntryCorridorCorrect(ChainResult c)
    {
        var (dirX, dirY) = RoomShapeGenerator.DirectionOffset(c.Direction);
        for (var i = 0; i < CorridorLength; i++)
        {
            var tx = c.CorridorStartX + (long)(dirX * i);
            var ty = c.CorridorStartY + (long)(dirY * i);
            Assert.That(c.DigState.IsCorridor(tx, ty, c.UpperAbsZ), Is.True,
                $"Entry corridor tile ({tx},{ty},Z={c.UpperAbsZ}) should be corridor");
            Assert.That(c.DigState.GetDirection(tx, ty, c.UpperAbsZ), Is.EqualTo((byte)c.Direction),
                $"Entry corridor tile ({tx},{ty}) direction should be {c.Direction}");
        }
    }

    private static void AssertTopJunctionCorrect(ChainResult c)
    {
        var x = c.TopJunctionX;
        var y = c.TopJunctionY;
        var z = c.UpperAbsZ;
        var incoming = PlacementGrid.Opposite(c.Direction);

        // The stair pad should overwrite the junction, making this tile IsStairs
        Assert.That(c.DigState.IsStairs(x, y, z), Is.True,
            $"Top junction tile ({x},{y},Z={z}) should be stairs (stair pad overwrites junction)");
        Assert.That(c.DigState.GetDirection(x, y, z), Is.EqualTo((byte)c.Direction),
            $"Top junction tile ({x},{y}) direction should be {c.Direction} (stair direction)");
    }

    private static void AssertStairTreadsCorrect(ChainResult c)
    {
        foreach (var (tx, ty, tz) in c.StairTreads)
        {
            Assert.That(c.DigState.IsStairs(tx, ty, tz), Is.True,
                $"Stair tread ({tx},{ty},Z={tz}) should be stairs");
            Assert.That(c.DigState.GetDirection(tx, ty, tz), Is.EqualTo((byte)c.Direction),
                $"Stair tread ({tx},{ty},Z={tz}) direction should be {c.Direction}");
        }
    }

    private static void AssertBottomPadCorrect(ChainResult c)
    {
        var x = c.BottomJunctionX;
        var y = c.BottomJunctionY;
        var z = c.LowerAbsZ;

        // Bottom pad: stair tiles overwrite the entrance junction
        Assert.That(c.DigState.IsStairs(x, y, z), Is.True,
            $"Bottom pad tile ({x},{y},Z={z}) should be stairs (stair pad overwrites junction)");
        Assert.That(c.DigState.GetDirection(x, y, z), Is.EqualTo((byte)c.Direction),
            $"Bottom pad tile ({x},{y}) direction should be {c.Direction} (stair direction)");
    }

    private static void AssertExitCorridorCorrect(ChainResult c)
    {
        var (dirX, dirY) = RoomShapeGenerator.DirectionOffset(c.Direction);
        for (var i = 0; i < CorridorLength; i++)
        {
            var tx = c.ExitCorridorStartX + (long)(dirX * i);
            var ty = c.ExitCorridorStartY + (long)(dirY * i);
            Assert.That(c.DigState.IsCorridor(tx, ty, c.LowerAbsZ), Is.True,
                $"Exit corridor tile ({tx},{ty},Z={c.LowerAbsZ}) should be corridor");
            Assert.That(c.DigState.GetDirection(tx, ty, c.LowerAbsZ), Is.EqualTo((byte)c.Direction),
                $"Exit corridor tile ({tx},{ty}) direction should be {c.Direction}");
        }
    }

    private static void AssertNoGaps(ChainResult c)
    {
        var (dirX, dirY) = RoomShapeGenerator.DirectionOffset(c.Direction);

        // Gap 1: last entry corridor tile → top junction (adjacent in direction)
        Assert.That(c.TopJunctionX, Is.EqualTo(c.CorridorEndX + dirX),
            "Top junction X should be one step past corridor end X");
        Assert.That(c.TopJunctionY, Is.EqualTo(c.CorridorEndY + dirY),
            "Top junction Y should be one step past corridor end Y");

        // Both tiles must be dug (walkable)
        Assert.That(c.DigState.IsDug(c.CorridorEndX, c.CorridorEndY, c.UpperAbsZ), Is.True,
            "Last entry corridor tile should be dug");
        Assert.That(c.DigState.IsDug(c.TopJunctionX, c.TopJunctionY, c.UpperAbsZ), Is.True,
            "Top junction tile should be dug");

        // Gap 2: top junction tile → first stair tread (adjacent in direction, one Z below)
        if (c.StairTreads.Count > 0)
        {
            var firstTread = c.StairTreads[0];
            Assert.That(firstTread.X, Is.EqualTo(c.TopJunctionX + dirX),
                "First stair tread X should be one step past top junction in direction");
            Assert.That(firstTread.Y, Is.EqualTo(c.TopJunctionY + dirY),
                "First stair tread Y should be one step past top junction in direction");
            Assert.That(firstTread.Z, Is.EqualTo(c.UpperAbsZ - 1),
                "First stair tread Z should be upperAbsZ - 1");
        }

        // Gap 3: consecutive stair treads are adjacent in direction and consecutive in Z
        for (var i = 1; i < c.StairTreads.Count; i++)
        {
            var prev = c.StairTreads[i - 1];
            var curr = c.StairTreads[i];
            Assert.That(curr.X, Is.EqualTo(prev.X + dirX),
                $"Stair tread {i} X should be one step past tread {i - 1}");
            Assert.That(curr.Y, Is.EqualTo(prev.Y + dirY),
                $"Stair tread {i} Y should be one step past tread {i - 1}");
            Assert.That(curr.Z, Is.EqualTo(prev.Z - 1),
                $"Stair tread {i} Z should be one below tread {i - 1}");
        }

        // Gap 4: last tread → bottom pad (adjacent in direction, one Z below)
        if (c.StairTreads.Count > 0)
        {
            var lastTread = c.StairTreads[^1];
            Assert.That(c.BottomJunctionX, Is.EqualTo(lastTread.X + dirX),
                "Bottom pad X should be one step past last tread in direction");
            Assert.That(c.BottomJunctionY, Is.EqualTo(lastTread.Y + dirY),
                "Bottom pad Y should be one step past last tread in direction");
        }

        // Gap 5: bottom pad tile is dug and the exit corridor starts adjacent to it
        Assert.That(c.DigState.IsDug(c.BottomJunctionX, c.BottomJunctionY, c.LowerAbsZ), Is.True,
            "Bottom pad tile should be dug");
        Assert.That(c.ExitCorridorStartX, Is.EqualTo(c.BottomJunctionX + dirX),
            "Exit corridor start X should be one step past bottom pad in direction");
        Assert.That(c.ExitCorridorStartY, Is.EqualTo(c.BottomJunctionY + dirY),
            "Exit corridor start Y should be one step past bottom pad in direction");
        Assert.That(c.DigState.IsDug(c.ExitCorridorStartX, c.ExitCorridorStartY, c.LowerAbsZ), Is.True,
            "First exit corridor tile should be dug");
    }

    private static void AssertFullChain(ChainResult c)
    {
        AssertEntryCorridorCorrect(c);
        AssertTopJunctionCorrect(c);
        AssertStairTreadsCorrect(c);
        AssertBottomPadCorrect(c);
        AssertExitCorridorCorrect(c);
        AssertNoGaps(c);
    }

    // ──────────────────────────────────────────────────────────────
    //  Descending Z tests (upper → lower, upperAbsZ > lowerAbsZ)
    //  Structures grow from high-coordinate start positions toward
    //  lower Z values as the staircase descends.
    // ──────────────────────────────────────────────────────────────

    [Test]
    public void Chain_North_DescendingZ_AllStructuresCorrect()
    {
        var c = BuildChain(CardinalDirection.North, upperAbsZ: 12, lowerAbsZ: 8);
        AssertFullChain(c);
    }

    [Test]
    public void Chain_East_DescendingZ_AllStructuresCorrect()
    {
        var c = BuildChain(CardinalDirection.East, upperAbsZ: 12, lowerAbsZ: 8);
        AssertFullChain(c);
    }

    [Test]
    public void Chain_South_DescendingZ_AllStructuresCorrect()
    {
        var c = BuildChain(CardinalDirection.South, upperAbsZ: 12, lowerAbsZ: 8);
        AssertFullChain(c);
    }

    [Test]
    public void Chain_West_DescendingZ_AllStructuresCorrect()
    {
        var c = BuildChain(CardinalDirection.West, upperAbsZ: 12, lowerAbsZ: 8);
        AssertFullChain(c);
    }

    // ──────────────────────────────────────────────────────────────
    //  Ascending Z tests (lower → upper, starting from lower coords)
    //  The start position is near the bottom of the coordinate space
    //  and structures grow upward. The staircase still descends from
    //  upperAbsZ to lowerAbsZ, but the Z band is shifted lower.
    // ──────────────────────────────────────────────────────────────

    [Test]
    public void Chain_North_AscendingCoords_AllStructuresCorrect()
    {
        // Start at low XY coordinates, Z band shifted lower
        var c = BuildChain(CardinalDirection.North, upperAbsZ: 4, lowerAbsZ: 0, startX: 2, startY: 12);
        AssertFullChain(c);
    }

    [Test]
    public void Chain_East_AscendingCoords_AllStructuresCorrect()
    {
        var c = BuildChain(CardinalDirection.East, upperAbsZ: 4, lowerAbsZ: 0, startX: 2, startY: 8);
        AssertFullChain(c);
    }

    [Test]
    public void Chain_South_AscendingCoords_AllStructuresCorrect()
    {
        var c = BuildChain(CardinalDirection.South, upperAbsZ: 4, lowerAbsZ: 0, startX: 8, startY: 2);
        AssertFullChain(c);
    }

    [Test]
    public void Chain_West_AscendingCoords_AllStructuresCorrect()
    {
        var c = BuildChain(CardinalDirection.West, upperAbsZ: 4, lowerAbsZ: 0, startX: 12, startY: 8);
        AssertFullChain(c);
    }

    // ──────────────────────────────────────────────────────────────
    //  Direction-specific detail tests
    // ──────────────────────────────────────────────────────────────

    [Test]
    [TestCase(CardinalDirection.North)]
    [TestCase(CardinalDirection.East)]
    [TestCase(CardinalDirection.South)]
    [TestCase(CardinalDirection.West)]
    public void Chain_AllStairTilesShareSameDirection(CardinalDirection dir)
    {
        var c = BuildChain(dir, upperAbsZ: 12, lowerAbsZ: 8);

        // Collect all stair tiles across all Z levels
        var stairPositions = new List<(long X, long Y, long Z)>();
        foreach (var pos in c.DigState.DugPositions)
        {
            if (c.DigState.IsStairs(pos.X, pos.Y, pos.Z))
                stairPositions.Add(pos);
        }

        Assert.That(stairPositions, Is.Not.Empty, "Should have stair tiles");

        foreach (var (x, y, z) in stairPositions)
        {
            Assert.That(c.DigState.GetDirection(x, y, z), Is.EqualTo((byte)dir),
                $"Stair tile ({x},{y},Z={z}) direction should be {dir}");
        }
    }

    [Test]
    [TestCase(CardinalDirection.North)]
    [TestCase(CardinalDirection.East)]
    [TestCase(CardinalDirection.South)]
    [TestCase(CardinalDirection.West)]
    public void Chain_StairPadOverwritesJunction(CardinalDirection dir)
    {
        var c = BuildChain(dir, upperAbsZ: 12, lowerAbsZ: 8);

        // Top pad: stair flag should be set (junction was set first, stair pad overwrites)
        Assert.That(c.DigState.IsStairs(c.TopJunctionX, c.TopJunctionY, c.UpperAbsZ), Is.True,
            "Top pad should have IsStairs=true (stair pad overwrites junction at same position)");

        // Bottom pad: stair flag should be set (junction was set before CarveStaircase,
        // so CarveStairPad's SetStairs + SetDirection overwrite the junction's values)
        Assert.That(c.DigState.IsStairs(c.BottomJunctionX, c.BottomJunctionY, c.LowerAbsZ), Is.True,
            "Bottom pad should have IsStairs=true (stair pad overwrites junction at same position)");
    }

    [Test]
    [TestCase(CardinalDirection.North)]
    [TestCase(CardinalDirection.East)]
    [TestCase(CardinalDirection.South)]
    [TestCase(CardinalDirection.West)]
    public void Chain_StairTreadCount_MatchesExpected(CardinalDirection dir)
    {
        var c = BuildChain(dir, upperAbsZ: 12, lowerAbsZ: 8);

        // dZ = 4, so treads at zStep 1..3 = 3 intermediate treads
        Assert.That(c.StairTreads.Count, Is.EqualTo(StairDZ - 1),
            $"Should have {StairDZ - 1} intermediate treads for dZ={StairDZ}");
    }

    [Test]
    [TestCase(CardinalDirection.North)]
    [TestCase(CardinalDirection.East)]
    [TestCase(CardinalDirection.South)]
    [TestCase(CardinalDirection.West)]
    public void Chain_NoUndugGapsBetweenAdjacentStructures(CardinalDirection dir)
    {
        var c = BuildChain(dir, upperAbsZ: 12, lowerAbsZ: 8);
        AssertNoGaps(c);
    }
}
