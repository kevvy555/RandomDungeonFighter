using RandomDungeonFighter.CoreGameEngine.Debugging;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Debugging;

public sealed class PhysicalVoxelInspectionTest
{
    [Test]
    public void MissingResidentVolumesAreUnknownAndNeverAcquired()
    {
        var calls=new HashSet<SegmentAddress>();
        var player=new SpatialCoordinate(SegmentAddress.Origin,new LocalPosition(.5f,.5f,.5f));
        var result=PhysicalVoxelInspection.Read(player,8,0,1,address=>{calls.Add(address);return null;});
        Assert.That(result.Split('\n',StringSplitOptions.RemoveEmptyEntries).Select(s=>s.TrimEnd('\r')),
            Is.EqualTo(new[]{"???","???","???"}));
        Assert.That(calls,Does.Contain(new SegmentAddress(-1,-1,0)));
        Assert.That(calls,Does.Contain(SegmentAddress.Origin));
    }

    [Test]
    public void SliceAcrossSegmentBoundaryReflectsCanonicalKindsWithoutChangingPosition()
    {
        var player=new SpatialCoordinate(0,0,0,.5f,2.5f,.5f);
        var result=PhysicalVoxelInspection.Read(player,8,0,1,address=>new UniformSegmentVolume(address,8,
            address.SegX<0?SegmentTileKind.Rock:SegmentTileKind.Open));
        Assert.That(result.Split('\n',StringSplitOptions.RemoveEmptyEntries).Select(s=>s.TrimEnd('\r')),
            Is.EqualTo(new[]{"#..","#@.","#.."}));
        Assert.That(player,Is.EqualTo(new SpatialCoordinate(0,0,0,.5f,2.5f,.5f)));
    }

    [Test]
    public void ClearanceUsesActualThreeDimensionalRockRatherThanPlanarDistance()
    {
        var body=new CelestialBodyState();body.SetDug(2,2,2);
        var shape=new SphereRegionShape(0,0,0,5);
        var queries=new WorldVolumeQueries(8,a=>new CelestialSegmentVolume(a,8,shape,body));
        var center=VoxelAddress.FromAbsolute(2,2,2,8).Center;
        Assert.That(PhysicalVoxelInspection.ClearanceRadius(queries,center),Is.EqualTo(.5).Within(.004));
        Assert.That(PhysicalVoxelInspection.ClearanceRadius(queries,VoxelAddress.FromAbsolute(2,2,3,8).Center),Is.Zero);
        Assert.That(body.DugCount,Is.EqualTo(1));
    }

    [Test]
    public void OversizedSliceRequestsAreRejectedBeforeAccess()
    {
        var player=new SpatialCoordinate(SegmentAddress.Origin,new LocalPosition(.5f,.5f,.5f));
        Assert.Throws<ArgumentOutOfRangeException>(()=>PhysicalVoxelInspection.Read(player,8,0,100,_=>
            throw new InvalidOperationException("Must not access volumes")));
    }
}
