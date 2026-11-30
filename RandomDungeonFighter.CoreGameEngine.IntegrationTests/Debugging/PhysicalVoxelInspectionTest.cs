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
    public void CellDetailsReadActualAnnotationsAndPartialDamageWithoutAcquiringVolumes()
    {
        const int size=8;
        var body=new CelestialBodyState();
        body.SetStairs(-1,1,2);body.SetStructureId(-1,1,2,12);body.SetDirection(-1,1,2,1);
        body.SetMarker(-1,1,2,2);body.Geometry.SetPartialDamage(-1,1,3,new VoxelDamageState(4,10));
        var shape=new SphereRegionShape(0,0,0,4);
        ISegmentVolume Volume(SegmentAddress a)=>new CelestialSegmentVolume(a,size,shape,body);
        var stairs=VoxelAddress.FromAbsolute(-1,1,2,size);
        var rock=stairs.Offset(0,0,1,size);
        var cell=PhysicalVoxelInspection.ReadCell(stairs,size,Volume,body)!;
        Assert.That(cell.Type,Is.EqualTo(VoxelTileType.Stairs));
        Assert.That(cell.StructureId,Is.EqualTo(12));Assert.That(cell.Direction,Is.EqualTo(1));
        Assert.That(cell.Marker,Is.EqualTo(2));Assert.That(cell.PartialDamage,Is.Null);
        Assert.That(PhysicalVoxelInspection.ReadCell(rock,size,Volume,body)!.PartialDamage,
            Is.EqualTo(new VoxelDamageState(4,10)));
        Assert.That(PhysicalVoxelInspection.ReadCell(rock,size,_=>null,body),Is.Null);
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
