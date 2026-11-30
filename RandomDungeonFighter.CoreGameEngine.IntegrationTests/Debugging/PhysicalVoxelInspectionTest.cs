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
    public void OversizedSliceRequestsAreRejectedBeforeAccess()
    {
        var player=new SpatialCoordinate(SegmentAddress.Origin,new LocalPosition(.5f,.5f,.5f));
        Assert.Throws<ArgumentOutOfRangeException>(()=>PhysicalVoxelInspection.Read(player,8,0,100,_=>
            throw new InvalidOperationException("Must not access volumes")));
    }
}
