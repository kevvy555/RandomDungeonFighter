using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class PhysicalDungeonStartTest
{
    [Test]
    public void BothEntryChoicesShareGeneratedGeometryAndOnlyChangeInitialPlacement()
    {
        const int size = 16;
        var config = new SessionConfig(size, 42, 6, RoomCount: 3, MinRoomCount: 1,
            MinDungeonLevels: 1, MaxDungeonLevels: 1, StairChancePercent: 100)
            { UseConnectedPhysicalStairs = true, PhysicalMinPlanetRadius = 3, PhysicalMaxPlanetRadius = 3 };
        var id = EntityId.New();
        var surface = GameSession.CreateOnCelestialBody(id, config, 3, 3);
        var dungeon = GameSession.CreateOnCelestialBody(id, config with { StartInPhysicalDungeon = true }, 3, 3);
        var surfaceBody = surface.Spatial!.FindAllSphereRegions().First().Region.Id;
        var dungeonBody = dungeon.Spatial!.FindAllSphereRegions().First().Region.Id;
        Assert.That(dungeon.IsPhysicalOnly, Is.True);
        Assert.That(dungeon.SegmentContent, Is.Null);
        Assert.That(surface.LastControllerSnapshot, Is.Null);
        Assert.That(dungeon.GetDigState(dungeonBody)!.DugPositions,
            Is.EquivalentTo(surface.GetDigState(surfaceBody)!.DugPositions));

        var initial = dungeon.LastControllerSnapshot!.Physical!;
        Assert.That(initial.BodyId, Is.EqualTo(dungeonBody));
        Assert.That(dungeon.World.Player.Position, Is.EqualTo(initial.Position));
        Assert.That(initial.Context, Is.EqualTo(PhysicalMovementContext.Underground));
        var queries = new WorldVolumeQueries(size, dungeon.CreateVolume);
        var voxel = VoxelAddress.FromPosition(initial.Position, size);
        Assert.That(queries.GetKind(voxel), Is.EqualTo(SegmentTileKind.Open));
        Assert.That(queries.IsSolid(voxel.Offset(0, 0, -1, size)), Is.True);
        Assert.That(PhysicalDungeonLevel.Resolve(dungeon.GetDigState(dungeonBody)!, voxel, size), Is.Not.Null);
        using var network = new MultiplayerManager();
        var controller = new GameSessionController(dungeon, network);
        controller.RestoreSnapshot(dungeon.LastControllerSnapshot);
        controller.EnablePhysicalMovement(queries);
        Assert.That(controller.GetPhysicalPlayerView().Position, Is.EqualTo(initial.Position));
        Assert.That(controller.GetPhysicalPlayerView().Context, Is.EqualTo(PhysicalMovementContext.Underground));
    }

    [Test]
    public void MissingPhysicalDungeonIsRejectedWithoutInventingGeometry()
    {
        var config = new SessionConfig(16, 42, 6, RoomCount: 3, MinRoomCount: 1,
            MinDungeonLevels: 1, MaxDungeonLevels: 1) { UseConnectedPhysicalStairs = true };
        var session = GameSession.CreateOnCelestialBody(EntityId.New(), config, 3, 3);
        var body = session.Spatial!.FindAllSphereRegions().First().Region.Id;
        session.SphereDigStates[body] = new CelestialBodyState();
        Assert.Throws<InvalidOperationException>(() => PhysicalDungeonStart.CreateSnapshot(session, body));
        Assert.That(session.SphereDigStates[body].DugCount, Is.Zero);
        Assert.That(session.LastControllerSnapshot, Is.Null);
    }
}
