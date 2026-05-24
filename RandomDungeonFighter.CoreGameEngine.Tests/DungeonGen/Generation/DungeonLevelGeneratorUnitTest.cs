using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Regions;

namespace RandomDungeonFighter.CoreGameEngine.Tests.DungeonGen.Generation;

[TestFixture]
public sealed class DungeonLevelGeneratorUnitTest
{
    [Test]
    public void Generate_with_fixed_seed_produces_at_least_one_room()
    {
        const int seed = 12345;
        const int segSize = 64;
        var sphere = new SphereRegionShape(0, 0, 0, 18);
        var config = new SessionConfig(
            SegmentSizeTiles: segSize,
            Seed: seed,
            PlayerSpeedTilesPerSecond: 6f,
            RoomCount: 12,
            MinRoomCount: 6,
            MinRoomSize: 5,
            MaxRoomSize: 7,
            DungeonSeed: seed,
            MinDungeonCount: 1,
            MaxDungeonCount: 1,
            AllSegments: true);

        var rng = new Random(seed);
        var digState = new CelestialBodyState();
        var layout = new SphereDungeonLayout();
        var allocation = SegmentAllocation.Compute(sphere, config, segSize, rng);

        var sphereMinAbsZ = (long)Math.Ceiling((sphere.CenterZ - sphere.Radius) * segSize);
        var sphereMaxAbsZ = (long)Math.Floor((sphere.CenterZ + sphere.Radius) * segSize);
        var level0AbsZ = (sphereMinAbsZ + sphereMaxAbsZ) / 2;
        var worldZ = level0AbsZ / (double)segSize;
        var dzC = worldZ - sphere.CenterZ;
        var rSq = sphere.Radius * sphere.Radius - dzC * dzC;
        var xyRadiusTiles = rSq > 0 ? Math.Sqrt(rSq) * segSize : sphere.Radius * segSize;

        var level0 = new SphereDungeonLayout.LevelInfo(0, level0AbsZ, worldZ, xyRadiusTiles, 0);
        layout.Levels.Add(level0);

        var entranceAbsX = (long)Math.Round(sphere.CenterX * segSize);
        var entranceAbsY = (long)Math.Round(sphere.CenterY * segSize);

        var gen = new DungeonLevelGenerator(
            sphere, config, segSize, rng, digState, layout, allocation,
            level0, dungeonIndex: 0, remainingLevels: 0,
            minAbsZ: sphereMinAbsZ, maxAbsZ: sphereMaxAbsZ, zDirection: -1);

        gen.Generate(entranceAbsX, entranceAbsY, CardinalDirection.South);

        Assert.That(layout.Rooms.Count, Is.GreaterThan(0));
        Assert.That(digState.DugCount, Is.GreaterThan(0));
    }

    [TestCase(42)]
    [TestCase(999)]
    [TestCase(42042)]
    public void Generate_multiple_seeds_produce_dug_corridors(int seed)
    {
        const int segSize = 64;
        var sphere = new SphereRegionShape(0, 0, 0, 16);
        var config = new SessionConfig(
            SegmentSizeTiles: segSize,
            Seed: seed,
            PlayerSpeedTilesPerSecond: 6f,
            RoomCount: 8,
            MinRoomCount: 4,
            MinRoomSize: 4,
            MaxRoomSize: 6,
            DungeonSeed: seed,
            MinDungeonCount: 1,
            MaxDungeonCount: 1,
            AllSegments: true);

        var rng = new Random(seed);
        var digState = new CelestialBodyState();
        var layout = new SphereDungeonLayout();
        var allocation = SegmentAllocation.Compute(sphere, config, segSize, rng);
        var sphereMinAbsZ = (long)Math.Ceiling((sphere.CenterZ - sphere.Radius) * segSize);
        var sphereMaxAbsZ = (long)Math.Floor((sphere.CenterZ + sphere.Radius) * segSize);
        var level0AbsZ = (sphereMinAbsZ + sphereMaxAbsZ) / 2;
        var worldZ = level0AbsZ / (double)segSize;
        var dzC = worldZ - sphere.CenterZ;
        var rSq = sphere.Radius * sphere.Radius - dzC * dzC;
        var xyRadiusTiles = rSq > 0 ? Math.Sqrt(rSq) * segSize : sphere.Radius * segSize;
        layout.Levels.Add(new SphereDungeonLayout.LevelInfo(0, level0AbsZ, worldZ, xyRadiusTiles, 0));

        var gen = new DungeonLevelGenerator(
            sphere, config, segSize, rng, digState, layout, allocation,
            layout.Levels[0], dungeonIndex: 0, remainingLevels: 0,
            minAbsZ: sphereMinAbsZ, maxAbsZ: sphereMaxAbsZ, zDirection: -1);

        gen.Generate((long)Math.Round(sphere.CenterX * segSize), (long)Math.Round(sphere.CenterY * segSize),
            CardinalDirection.East);

        Assert.That(digState.DugCount, Is.GreaterThan(10));
        Assert.That(layout.Rooms.Count, Is.GreaterThan(0));
    }
}
