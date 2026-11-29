using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Spatial;

public sealed class VoxelRaycastTest
{
    [Test]
    public void FirstSolidCrossesNegativeBoundaryAndHonorsDistance()
    {
        var world=new WorldVolumeQueries(8,a=>new UniformSegmentVolume(a,8,
            a.SegX<0?SegmentTileKind.Rock:SegmentTileKind.Space));
        var start=new SpatialCoordinate(0,0,0,1.5f,1.5f,1.5f);
        Assert.That(VoxelRaycast.FirstSolid(world,start,-Vector3.UnitX,1),Is.Null);
        var hit=VoxelRaycast.FirstSolid(world,start,-Vector3.UnitX,2);
        Assert.That(hit!.Value.Cell,Is.EqualTo(VoxelAddress.FromAbsolute(-1,1,1,8)));
        Assert.That(hit.Value.Distance,Is.EqualTo(1.5));
    }
}
