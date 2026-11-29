using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Spatial;

public sealed class PhysicalPlayerViewTest
{
    [Test]
    public void LegacySegmentUnitsConvertWithoutIncorrectNegativeTruncation()
    {
        var position = SpatialCoordinateMath.FromSegmentUnits(-0.25, 1.5, -1.125, 8);
        Assert.That(position, Is.EqualTo(new SpatialCoordinate(-1, 1, -2, 6, 4, 7)));
    }

    [Test]
    public void LegacyCoordinateConversionRejectsNonFiniteValues()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            SpatialCoordinateMath.FromSegmentUnits(double.NaN, 0, 0, 8));
    }

    [Test]
    public void SpaceSnapshotExposesTruePhysicalPositionAndTileVelocity()
    {
        var config = new SessionConfig(64, 42, 6f, RoomCount: 4, MinLevelCount: 1, MaxLevelCount: 1);
        var session = GameSession.Create(EntityId.New(), config);
        using var multiplayer = new MultiplayerManager();
        var controller = new GameSessionController(session, multiplayer);
        controller.RestoreSnapshot(new ControllerSnapshot
        {
            SpaceMode = true, SurfaceModeChecked = true,
            SpaceX = -0.25, SpaceY = 1.5, SpaceZ = -1.125,
            SpaceVX = 0.25, SpaceVY = -0.5, SpaceVZ = 1
        });

        var view = controller.GetPhysicalPlayerView();
        Assert.That(view.Context, Is.EqualTo(PhysicalMovementContext.Space));
        Assert.That(view.Position, Is.EqualTo(new SpatialCoordinate(-1, 1, -2, 48, 32, 56)));
        Assert.That(view.SpaceVelocityTilesPerSecond, Is.EqualTo((16d, -32d, 64d)));
        controller.SaveSnapshot();
        Assert.That(session.LastControllerSnapshot!.SpaceX, Is.EqualTo(-0.25));
    }
}
