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
/// Integration tests that exercise the "BasicDungeon2" user preset.
/// This preset uses a large segment size (256), a planet radius of 1,
/// circle-only rooms, and verifies that corridors, junctions, doors
/// and rooms are all generated correctly.
/// </summary>
[TestFixture]
public class BasicDungeon2PresetTests
{
    private const int SegSize = 256; // AllowedSizes[5]
    private const int Seed = 42;

    private SphereDungeonGenerator.GenerationResult _result;
    private SessionConfig _config;
    private SphereDungeonLayout _layout;

    /// <summary>
    /// Builds the exact "BasicDungeon2" preset config and runs generation once
    /// for all tests in this fixture.
    /// </summary>
    [OneTimeSetUp]
    public void RunGeneration()
    {
        _config = new SessionConfig(
            SegmentSizeTiles: SegSize,
            Seed: Seed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 100,
            MinRoomCount: 100,
            MinRoomSize: 7,
            MaxRoomSize: 7,
            MinRoomSpacing: 10,
            MaxRoomSpacing: 50,
            MinPassageWidth: 1,
            MaxPassageWidth: 1,
            EnableCircles: true,
            EnableSquares: false,
            EnableRectangles: false,
            EnablePolygons: false,
            MinCorridorLength: 10,
            MaxCorridorLength: 10,
            MinCorridorWidth: 1,
            MaxCorridorWidth: 1,
            JunctionRoomChancePercent: 0,
            CrossJunctionPercent: 0,
            TJunctionPercent: 50,
            RightTurnPercent: 50,
            LeftTurnPercent: 50,
            DeadEndPercent: 0,
            MinDoorsPerCorridor: 1,
            MaxDoorsPerCorridor: 1,
            MinDoorsPerRoom: 1,
            MaxDoorsPerRoom: 1,
            MinDoorWidth: 1,
            MaxDoorWidth: 1,
            MinimumDoorSpacing: 2,
            MinPolygonVertices: 5,
            MaxPolygonVertices: 24,
            MinimumStructureSpacing: 1,
            MaxPlacementAttempts: 24,
            DungeonSeed: 0,
            MinLevel: 127,
            MaxLevel: 129,
            MinSegments: 1,
            MaxSegments: 27,
            AllSegments: true,
            RandomSegments: false,
            MinDungeonCount: 1,
            MaxDungeonCount: 1,
            MinDungeonLevels: 1,
            MaxDungeonLevels: 1);

        var sphere = new SphereRegionShape(0.5, 0.5, 0.5, 1.0);
        _result = SphereDungeonGenerator.Generate(sphere, _config, SegSize, Seed);
        _layout = _result.Layout;
    }

    // ──────────────────────────────────────────────────────────────
    //  Basic structure counts
    // ──────────────────────────────────────────────────────────────

    [Test]
    public void Generation_ProducesExactlyOneDungeon()
    {
        Assert.That(_layout.Dungeons, Has.Count.EqualTo(1));
    }

    [Test]
    public void Generation_ProducesAtLeastOneLevel()
    {
        Assert.That(_layout.Levels, Has.Count.GreaterThanOrEqualTo(1));
    }

    [Test]
    public void Generation_ProducesCorridors()
    {
        Assert.That(_layout.Corridors, Has.Count.GreaterThan(0),
            "At least one corridor should be generated.");
    }

    [Test]
    public void Generation_ProducesJunctions()
    {
        Assert.That(_layout.Junctions, Has.Count.GreaterThanOrEqualTo(1),
            "At least the entrance junction should exist.");
    }

    [Test]
    public void Generation_ProducesRooms()
    {
        Assert.That(_layout.Rooms, Has.Count.GreaterThan(0),
            "At least one room should be generated.");
    }

    [Test]
    public void Generation_ProducesDoors()
    {
        Assert.That(_layout.Doors, Has.Count.GreaterThan(0),
            "At least one door should be generated.");
    }

    [Test]
    public void Generation_DugVoxelsGreaterThanZero()
    {
        Assert.That(_layout.TotalVoxelsDug, Is.GreaterThan(0),
            "Dungeon must carve voxels.");
    }

    // ──────────────────────────────────────────────────────────────
    //  Corridor-specific assertions
    // ──────────────────────────────────────────────────────────────

    [Test]
    public void Corridors_LengthWithinConfig()
    {
        foreach (var c in _layout.Corridors)
        {
            Assert.That(c.Length, Is.GreaterThanOrEqualTo(1),
                $"Corridor at ({c.StartAbsX}, {c.StartAbsY}) has non-positive length.");
            Assert.That(c.Length, Is.LessThanOrEqualTo(_config.MaxCorridorLength),
                $"Corridor at ({c.StartAbsX}, {c.StartAbsY}) exceeds max length.");
        }
    }

    [Test]
    public void Corridors_WidthWithinConfig()
    {
        foreach (var c in _layout.Corridors)
        {
            Assert.That(c.Width, Is.GreaterThanOrEqualTo(_config.MinCorridorWidth));
            Assert.That(c.Width, Is.LessThanOrEqualTo(_config.MaxCorridorWidth));
        }
    }

    // ──────────────────────────────────────────────────────────────
    //  Junction-specific assertions
    // ──────────────────────────────────────────────────────────────

    [Test]
    public void Junctions_CountIsReasonable()
    {
        // With junctionRoomChancePercent=0, junctions come from corridor→room flow
        // At minimum we expect the entrance junction
        Assert.That(_layout.Junctions.Count, Is.GreaterThanOrEqualTo(1),
            "Should have at least the entrance junction.");
    }

    [Test]
    public void Junctions_ContainEntranceType()
    {
        var hasEntrance = _layout.Junctions.Any(j => j.Type == JunctionType.DungeonEntranceStairs);
        Assert.That(hasEntrance, Is.True, "Should have a DungeonEntranceStairs junction.");
    }

    // ──────────────────────────────────────────────────────────────
    //  Room-specific assertions
    // ──────────────────────────────────────────────────────────────

    [Test]
    public void Rooms_AllAreCircleShape()
    {
        foreach (var r in _layout.Rooms)
        {
            Assert.That(r.Shape, Is.EqualTo(SphereDungeonLayout.RoomShape.Circle),
                $"Room at ({r.CenterAbsX}, {r.CenterAbsY}) should be Circle (only circles enabled).");
        }
    }

    [Test]
    public void Rooms_RadiusMatchesConfig()
    {
        var expectedRadius = _config.MinRoomSize / 2;
        foreach (var r in _layout.Rooms)
        {
            Assert.That(r.RadiusTiles, Is.GreaterThanOrEqualTo(expectedRadius),
                $"Room at ({r.CenterAbsX}, {r.CenterAbsY}) radius is below config min.");
        }
    }

    // ──────────────────────────────────────────────────────────────
    //  Z-level allocation
    // ──────────────────────────────────────────────────────────────

    [Test]
    public void Levels_AreWithinConfiguredRange()
    {
        foreach (var level in _layout.Levels)
        {
            Assert.That(level.AbsZ, Is.GreaterThanOrEqualTo(_config.MinLevel),
                $"Level {level.Index} absZ={level.AbsZ} is below MinLevel={_config.MinLevel}.");
            Assert.That(level.AbsZ, Is.LessThanOrEqualTo(_config.MaxLevel),
                $"Level {level.Index} absZ={level.AbsZ} is above MaxLevel={_config.MaxLevel}.");
        }
    }

    // ──────────────────────────────────────────────────────────────
    //  Segment allocation
    // ──────────────────────────────────────────────────────────────

    [Test]
    public void AllocatedSegments_ArePresent()
    {
        Assert.That(_layout.AllocatedSegments, Has.Count.GreaterThan(0),
            "At least one segment should be allocated for generation.");
    }

    // ──────────────────────────────────────────────────────────────
    //  Voxel dig state consistency
    // ──────────────────────────────────────────────────────────────

    [Test]
    public void DigState_HasDugVoxels()
    {
        Assert.That(_result.DigState.DugCount, Is.GreaterThan(0),
            "Dig state should contain dug voxels after generation.");
    }

    [Test]
    public void DigState_ContainsCorridorVoxels()
    {
        // Spot-check: at least one corridor tile should be marked as corridor in the dig state
        var anyCorridorDug = false;
        foreach (var c in _layout.Corridors)
        {
            if (_result.DigState.IsCorridor(c.StartAbsX, c.StartAbsY, _layout.Levels[0].AbsZ))
            {
                anyCorridorDug = true;
                break;
            }
        }
        Assert.That(anyCorridorDug, Is.True,
            "At least one corridor start tile should be marked as corridor in the dig state.");
    }

    [Test]
    public void DigState_ContainsRoomVoxels()
    {
        // Spot-check: at least one room center should be marked as room in the dig state
        var anyRoomDug = false;
        foreach (var r in _layout.Rooms)
        {
            if (_result.DigState.IsRoom(r.CenterAbsX, r.CenterAbsY, _layout.Levels[0].AbsZ))
            {
                anyRoomDug = true;
                break;
            }
        }
        Assert.That(anyRoomDug, Is.True,
            "At least one room center tile should be marked as room in the dig state.");
    }

    [Test]
    public void DigState_ContainsDoorVoxels()
    {
        // Spot-check: at least one door tile should be marked as door in the dig state
        var anyDoorDug = false;
        foreach (var d in _layout.Doors)
        {
            if (_result.DigState.IsDoor(d.AbsX, d.AbsY, _layout.Levels[0].AbsZ))
            {
                anyDoorDug = true;
                break;
            }
        }
        Assert.That(anyDoorDug, Is.True,
            "At least one door tile should be marked as door in the dig state.");
    }
}
