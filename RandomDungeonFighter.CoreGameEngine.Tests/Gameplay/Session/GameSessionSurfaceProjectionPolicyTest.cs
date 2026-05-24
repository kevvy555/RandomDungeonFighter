using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.World.Regions;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Session;

[TestFixture]
public sealed class GameSessionSurfaceProjectionPolicyTest
{
    [Test]
    public void ProjectTile_centre_is_walkable_floor()
    {
        var sphere = new SphereRegionShape(0, 0, 0, 10);
        var ctx = GameSessionSurfaceProjectionPolicy.CreateContext(
            sphere, mapSize: 64, unwrappedPhi: 0, unwrappedTheta: Math.PI / 2,
            sphereTheta: Math.PI / 2, spherePhi: 0);
        var tile = GameSessionSurfaceProjectionPolicy.ProjectTile(ctx, tileX: 32, tileY: 32, digState: null);
        Assert.That(tile.Density, Is.EqualTo(-1f));
        Assert.That(
            tile.TileType,
            Is.AnyOf(
                GameSessionSurfaceProjectionPolicy.TileTypeGrass,
                GameSessionSurfaceProjectionPolicy.TileTypeRock));
    }

    [Test]
    public void ProjectTile_far_from_centre_is_horizon_wall_on_small_sphere()
    {
        var sphere = new SphereRegionShape(0, 0, 0, 0.01);
        var ctx = GameSessionSurfaceProjectionPolicy.CreateContext(
            sphere, 64, 0, Math.PI / 2, Math.PI / 2, 0);
        var tile = GameSessionSurfaceProjectionPolicy.ProjectTile(ctx, 0, 0, null);
        Assert.That(tile.Density, Is.EqualTo(1f));
        Assert.That(tile.TileType, Is.EqualTo(GameSessionSurfaceProjectionPolicy.TileTypeRock));
    }

    [Test]
    public void CreateContext_sets_fractional_offsets_in_range()
    {
        var sphere = new SphereRegionShape(0, 0, 0, 10);
        var ctx = GameSessionSurfaceProjectionPolicy.CreateContext(
            sphere, 64, unwrappedPhi: 0.12, unwrappedTheta: 1.5,
            sphereTheta: 1.5, spherePhi: 0.12);
        Assert.That(ctx.FracPhi, Is.GreaterThanOrEqualTo(0f).And.LessThan(1f));
        Assert.That(ctx.FracTheta, Is.GreaterThanOrEqualTo(0f).And.LessThan(1f));
    }
}
