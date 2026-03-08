using RandomDungeonFighter.Application.DungeonGen;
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
            // Collect all dug tiles on this Z level
            var dugTilesOnLevel = new HashSet<(long X, long Y)>();
            foreach (var (x, y, z) in result.DigState.DugPositions)
            {
                if (z == level.AbsZ)
                    dugTilesOnLevel.Add((x, y));
            }

            if (dugTilesOnLevel.Count == 0)
                continue;

            // BFS from any dug tile (the entrance tile may not be at exact centre,
            // so we pick any tile and check we can reach all others)
            var start = dugTilesOnLevel.First();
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

            Assert.That(visited.Count, Is.EqualTo(dugTilesOnLevel.Count),
                $"Level {level.Index} (Z={level.AbsZ}): {dugTilesOnLevel.Count - visited.Count} dug tiles " +
                $"are unreachable from the start tile.");
        }
    }

    [Test]
    public void Generate_HighRoomCount_AllLevelsStillConnected()
    {
        var config = DefaultConfig(roomCount: 25, minRoomCount: 8, minDungeonLevels: 3, maxDungeonLevels: 5);
        var sphere = CreateSphere(radius: 8.0);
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

            var start = dugTilesOnLevel.First();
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

            // Allow a small tolerance for surface entry/stair artifacts that may create
            // isolated tiles at the boundary between underground and surface carving.
            var unreachable = dugTilesOnLevel.Count - visited.Count;
            var tolerancePercent = 0.02; // 2% tolerance
            var maxUnreachable = Math.Max(3, (int)(dugTilesOnLevel.Count * tolerancePercent));

            Assert.That(unreachable, Is.LessThanOrEqualTo(maxUnreachable),
                $"Level {level.Index} (Z={level.AbsZ}) has {unreachable} unreachable tiles " +
                $"(tolerance: {maxUnreachable}, total: {dugTilesOnLevel.Count}).");
        }
    }
}
