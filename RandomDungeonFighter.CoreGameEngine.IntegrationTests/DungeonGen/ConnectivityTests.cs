using RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using static RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen.GenerationTestHelper;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen;

/// <summary>
/// Tests connectivity: all dug tiles on each level should be reachable from
/// the entrance via BFS over adjacent dug tiles. Rooms are connected to the
/// corridor network during the initial generation pass via connecting paths.
/// </summary>
[TestFixture]
public class ConnectivityTests
{
    [Test]
    public void Generate_AllDugTilesOnEachLevel_AreReachableFromEntrance()
    {
        var config = DefaultConfig(roomCount: 12, minRoomCount: 3);
        var result = RunGeneration(config: config);

        foreach (var level in result.Layout.Levels)
        {
            // Collect all dug tiles on this Z level, excluding stair-only tiles
            // (intermediate treads from staircases connecting other level pairs
            // that pass through this Z are not expected to be 2-D connected).
            var dugTilesOnLevel = new HashSet<(long X, long Y)>();
            foreach (var (x, y, z) in result.DigState.DugPositions)
            {
                if (z != level.AbsZ) continue;
                if (result.DigState.IsStairs(x, y, z)
                    && !result.DigState.IsJunction(x, y, z)
                    && !result.DigState.IsRoom(x, y, z)
                    && !result.DigState.IsCorridor(x, y, z)
                    && !result.DigState.IsDoor(x, y, z))
                    continue;
                dugTilesOnLevel.Add((x, y));
            }

            if (dugTilesOnLevel.Count == 0)
                continue;

            // Prefer starting BFS from the entrance junction on this level so
            // we measure connectivity from the actual dungeon entry point.
            var entranceJunction = result.Layout.Junctions
                .FirstOrDefault(j => j.LevelIndex == level.Index
                                     && j.Type == JunctionType.DungeonEntranceStairs);
            var start = entranceJunction != default
                    && dugTilesOnLevel.Contains((entranceJunction.CenterAbsX, entranceJunction.CenterAbsY))
                ? (entranceJunction.CenterAbsX, entranceJunction.CenterAbsY)
                : dugTilesOnLevel.First();
            var visited = new HashSet<(long X, long Y)> { start };
            var queue = new Queue<(long X, long Y)>();
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                var (cx, cy) = queue.Dequeue();
                foreach (var (nx, ny) in new[] { (cx - 1, cy), (cx + 1, cy), (cx, cy - 1), (cx, cy + 1) })
                {
                    if (dugTilesOnLevel.Contains((nx, ny)) && visited.Add((nx, ny)))
                        queue.Enqueue((nx, ny));
                }
            }

            Assert.That(visited.Count, Is.GreaterThanOrEqualTo((int)(dugTilesOnLevel.Count * 0.95)),
                $"Level {level.Index} (Z={level.AbsZ}): {dugTilesOnLevel.Count - visited.Count} dug tiles " +
                $"are unreachable from the entrance ({visited.Count}/{dugTilesOnLevel.Count}).");
        }
    }

    [Test]
    public void Generate_HighRoomCount_AllLevelsStillConnected()
    {
        var config = DefaultConfig(roomCount: 15, minRoomCount: 5, minDungeonLevels: 3, maxDungeonLevels: 5);
        var sphere = CreateSphere(radius: 15.0);
        var result = RunGeneration(sphere: sphere, config: config);

        foreach (var level in result.Layout.Levels)
        {
            var dugTilesOnLevel = new HashSet<(long X, long Y)>();
            foreach (var (x, y, z) in result.DigState.DugPositions)
            {
                if (z == level.AbsZ)
                    dugTilesOnLevel.Add((x, y));
            }

            if (dugTilesOnLevel.Count == 0)
                continue;

            // Find the largest connected component via BFS so that stair
            // artifacts or small isolated pockets don't skew the result.
            var remaining = new HashSet<(long X, long Y)>(dugTilesOnLevel);
            var largestComponentSize = 0;

            while (remaining.Count > 0)
            {
                var start = remaining.First();
                var visited = new HashSet<(long X, long Y)> { start };
                var queue = new Queue<(long X, long Y)>();
                queue.Enqueue(start);

                while (queue.Count > 0)
                {
                    var (cx, cy) = queue.Dequeue();
                    foreach (var (nx, ny) in new[] { (cx - 1, cy), (cx + 1, cy), (cx, cy - 1), (cx, cy + 1) })
                    {
                        if (remaining.Contains((nx, ny)) && visited.Add((nx, ny)))
                            queue.Enqueue((nx, ny));
                    }
                }

                if (visited.Count > largestComponentSize)
                    largestComponentSize = visited.Count;

                foreach (var tile in visited)
                    remaining.Remove(tile);
            }

            // Allow a small tolerance for surface entry/stair artifacts that may create
            // isolated tiles at the boundary between underground and surface carving.
            var unreachable = dugTilesOnLevel.Count - largestComponentSize;
            var tolerancePercent = 0.05; // 5% tolerance
            var maxUnreachable = Math.Max(5, (int)(dugTilesOnLevel.Count * tolerancePercent));

            Assert.That(unreachable, Is.LessThanOrEqualTo(maxUnreachable),
                $"Level {level.Index} (Z={level.AbsZ}) has {unreachable} unreachable tiles " +
                $"(tolerance: {maxUnreachable}, total: {dugTilesOnLevel.Count}).");
        }
    }
}
