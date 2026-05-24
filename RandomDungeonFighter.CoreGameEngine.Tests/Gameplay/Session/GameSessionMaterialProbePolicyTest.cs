using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Session;

[TestFixture]
public sealed class GameSessionMaterialProbePolicyTest
{
    [Test]
    public void ResolveUndergroundPeekCoords_maps_screen_tile_to_absolute_voxel()
    {
        var seg = new SegmentAddress(1, 0, 0);
        var (absX, absY, absZ) = GameSessionMaterialProbePolicy.ResolveUndergroundPeekCoords(
            seg, screenTileX: 70, screenTileY: 5, segmentSizeTiles: 64, zSliceZ: 0.5);
        Assert.That(absX, Is.EqualTo(134));
        Assert.That(absY, Is.EqualTo(5));
        Assert.That(absZ, Is.EqualTo(32));
    }

    [Test]
    public void PeekMaterialAtTile_surface_uses_surface_dig_grid()
    {
        var sphere = new SphereRegionShape(0, 0, 0, 10);
        var dig = new CelestialBodyState();
        var material = GameSessionMaterialProbePolicy.PeekMaterialAtTile(
            sphere, dig, segmentSizeTiles: 64,
            screenTileX: 32, screenTileY: 32,
            underground: false,
            playerSegment: new SegmentAddress(0, 0, 0),
            zSliceZ: 0,
            unwrappedPhi: 0,
            unwrappedTheta: Math.PI / 2);
        Assert.That(material.Value, Is.Null.Or.Empty);
    }
}
