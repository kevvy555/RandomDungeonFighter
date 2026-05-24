using Microsoft.Xna.Framework;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.GraphicsEngine.Scenes;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Handlers;

[TestFixture]
public sealed class DoorInteractionHandlerTest
{
    private static DoorInteractionHandler CreateHandler() =>
        new(
            sessionController: null!,
            characterService: null!,
            definitionStore: null,
            floatingTextMgr: null!,
            miningHandler: null,
            soundService: null,
            getTileSize: () => 32f,
            getCameraPx: () => Vector2.Zero,
            getUseGameGraphics: () => false,
            getPx: () => null,
            getDoorTex: () => null);

    private static DoorInstance CreateDoor(
        long absX,
        long absY,
        CardinalDirection face,
        int width = 1,
        DoorSwingDirection swing = DoorSwingDirection.Left) =>
        new(EntityId.New())
        {
            Position = new SpatialCoordinate(new SegmentAddress(absX, absY, 0), LocalPosition.Zero),
            Width = width,
            FaceDirection = face,
            SwingDirection = swing,
        };

    [Test]
    public void GetDoorHingeScreen_NorthFacingDoor_UsesTileSizeAndOrigin()
    {
        var handler = CreateHandler();
        var door = CreateDoor(10, 5, CardinalDirection.North);
        var origin = new Vector2(100f, 200f);
        const float tileSize = 32f;

        var hinge = handler.GetDoorHingeScreen(door, origin, segOffsetX: 8, segOffsetY: 0, tileSize);

        Assert.Multiple(() =>
        {
            Assert.That(hinge.X, Is.GreaterThan(origin.X));
            Assert.That(hinge.Y, Is.GreaterThan(origin.Y));
        });
    }

    [Test]
    public void GetDoorHingeScreen_EastFacingDoor_MatchesCalculatorGeometry()
    {
        var handler = CreateHandler();
        var door = CreateDoor(4, 12, CardinalDirection.East, width: 2, swing: DoorSwingDirection.Right);
        var origin = Vector2.Zero;

        var hinge = handler.GetDoorHingeScreen(door, origin, segOffsetX: 0, segOffsetY: 10, tileSize: 16f);
        var (hx, hy) = DoorSwingCalculator.GetHingePosition(door);
        var (fnxi, fnyi) = DoorSwingCalculator.GetFaceNormal(door.FaceDirection);
        var fnx = (float)fnxi;
        var fny = (float)fnyi;
        var localX = (float)(hx) + (MathF.Abs(fnx) - fnx) * 0.5f + MathF.Max(0, fny);
        var localY = (float)(hy - 10) + (MathF.Abs(fny) - fny) * 0.5f + MathF.Max(0, -fnx);

        Assert.That(hinge.X, Is.EqualTo(localX * 16f).Within(1e-3f));
        Assert.That(hinge.Y, Is.EqualTo(localY * 16f).Within(1e-3f));
    }
}
