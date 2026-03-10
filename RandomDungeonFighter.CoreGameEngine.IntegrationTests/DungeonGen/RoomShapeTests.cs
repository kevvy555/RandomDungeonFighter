using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using static RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen.GenerationTestHelper;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen;

/// <summary>
/// Validates that enabling/disabling room shapes affects the generated room shape distribution.
/// </summary>
[TestFixture]
public class RoomShapeTests
{
    [Test]
    public void Generate_OnlyCirclesEnabled_ProducesOnlyCircleRooms()
    {
        var config = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 15,
            MinRoomCount: 3,
            MinRoomSize: 4,
            MaxRoomSize: 10,
            EnableCircles: true,
            EnableSquares: false,
            EnableRectangles: false,
            EnablePolygons: false,
            MinCorridorLength: 3,
            MaxCorridorLength: 15,
            MinCorridorWidth: 2,
            MaxCorridorWidth: 4,
            MinDungeonLevels: 2,
            MaxDungeonLevels: 3);

        var result = RunGeneration(config: config);

        foreach (var room in result.Layout.Rooms)
        {
            Assert.That(room.Shape, Is.EqualTo(SphereDungeonLayout.RoomShape.Circle),
                $"Room at ({room.CenterAbsX},{room.CenterAbsY}) should be Circle but was {room.Shape}.");
        }
    }

    [Test]
    public void Generate_OnlySquaresEnabled_ProducesOnlySquareRooms()
    {
        var config = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 15,
            MinRoomCount: 3,
            MinRoomSize: 4,
            MaxRoomSize: 10,
            EnableCircles: false,
            EnableSquares: true,
            EnableRectangles: false,
            EnablePolygons: false,
            MinCorridorLength: 3,
            MaxCorridorLength: 15,
            MinCorridorWidth: 2,
            MaxCorridorWidth: 4,
            MinDungeonLevels: 2,
            MaxDungeonLevels: 3);

        var result = RunGeneration(config: config);

        foreach (var room in result.Layout.Rooms)
        {
            Assert.That(room.Shape, Is.EqualTo(SphereDungeonLayout.RoomShape.Square),
                $"Room at ({room.CenterAbsX},{room.CenterAbsY}) should be Square but was {room.Shape}.");
        }
    }

    [Test]
    public void Generate_OnlyRectanglesEnabled_ProducesOnlyRectangleRooms()
    {
        var config = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 15,
            MinRoomCount: 3,
            MinRoomSize: 4,
            MaxRoomSize: 10,
            EnableCircles: false,
            EnableSquares: false,
            EnableRectangles: true,
            EnablePolygons: false,
            MinCorridorLength: 3,
            MaxCorridorLength: 15,
            MinCorridorWidth: 2,
            MaxCorridorWidth: 4,
            MinDungeonLevels: 2,
            MaxDungeonLevels: 3);

        var result = RunGeneration(config: config);

        foreach (var room in result.Layout.Rooms)
        {
            Assert.That(room.Shape, Is.EqualTo(SphereDungeonLayout.RoomShape.Rectangle),
                $"Room at ({room.CenterAbsX},{room.CenterAbsY}) should be Rectangle but was {room.Shape}.");
        }
    }

    [Test]
    public void Generate_OnlyPolygonsEnabled_ProducesOnlyPolygonRooms()
    {
        var config = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 15,
            MinRoomCount: 3,
            MinRoomSize: 4,
            MaxRoomSize: 10,
            EnableCircles: false,
            EnableSquares: false,
            EnableRectangles: false,
            EnablePolygons: true,
            MinCorridorLength: 3,
            MaxCorridorLength: 15,
            MinCorridorWidth: 2,
            MaxCorridorWidth: 4,
            MinPolygonVertices: 5,
            MaxPolygonVertices: 8,
            MinDungeonLevels: 2,
            MaxDungeonLevels: 3);

        var result = RunGeneration(config: config);

        foreach (var room in result.Layout.Rooms)
        {
            Assert.That(room.Shape, Is.EqualTo(SphereDungeonLayout.RoomShape.Polygon),
                $"Room at ({room.CenterAbsX},{room.CenterAbsY}) should be Polygon but was {room.Shape}.");
        }
    }

    [Test]
    public void Generate_AllShapesEnabled_ProducesMultipleShapeTypes()
    {
        var config = DefaultConfig(roomCount: 30, minRoomCount: 10);
        var result = RunGeneration(config: config);

        if (result.Layout.Rooms.Count < 4)
        {
            Assert.Inconclusive("Not enough rooms generated to reliably test shape diversity.");
            return;
        }

        var shapes = result.Layout.Rooms.Select(r => r.Shape).Distinct().ToList();

        Assert.That(shapes.Count, Is.GreaterThan(1),
            $"With all shapes enabled and {result.Layout.Rooms.Count} rooms, " +
            $"expected multiple shape types but got only: {string.Join(", ", shapes)}");
    }
}
