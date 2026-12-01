using Godot;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.World;

namespace RandomDungeonFighter.Godot.Tests.World;

public sealed class VoxelPatchMesherTest
{
    [Test]
    public void CompletelySolidNeighborhoodProducesNoInteriorFaces()
    {
        var patch = new VoxelPatch(new VoxelAddress(SegmentAddress.Origin,0,0,0));
        var data = VoxelPatchMesher.Build(patch,8,a=>new UniformSegmentVolume(a,8,SegmentTileKind.Rock),_=>Colors.White);
        Assert.That(data.FaceCount, Is.Zero);
    }

    [Test]
    public void AdjacentSolidSegmentSuppressesSharedBoundaryFaces()
    {
        var patch = new VoxelPatch(new VoxelAddress(SegmentAddress.Origin,0,0,0));
        var data = VoxelPatchMesher.Build(patch,8,a=>new UniformSegmentVolume(a,8,
            a == SegmentAddress.Origin || a == new SegmentAddress(1,0,0) ? SegmentTileKind.Rock : SegmentTileKind.Space),
            _=>Colors.White);
        Assert.That(data.FaceCount, Is.EqualTo(5*8*8));
        Assert.That(data.Vertices.Length, Is.EqualTo(data.FaceCount*4));
        Assert.That(data.Normals.Contains(Vector3.Right), Is.False);
        for(var i=0;i<data.Indices.Length;i+=3)
        {
            var a=data.Indices[i]; var b=data.Indices[i+1]; var c=data.Indices[i+2];
            var cross=(data.Vertices[b]-data.Vertices[a]).Cross(data.Vertices[c]-data.Vertices[a]);
            Assert.That(cross.Dot(data.Normals[a]), Is.LessThan(0));
        }
    }

    [Test]
    public void PhysicalFaceFiltersDistinguishFloorInteriorAndExteriorWithoutChangingVoxels()
    {
        var body=new CelestialBodyState();body.SetDug(3,3,3);
        var sphere=new SphereRegionShape(.5,.5,.5,4);
        var patch=new VoxelPatch(new VoxelAddress(SegmentAddress.Origin,0,0,0));
        ISegmentVolume Volume(SegmentAddress address)=>new CelestialSegmentVolume(address,8,sphere,body);
        var floor=VoxelPatchMesher.Build(patch,8,Volume,_=>Colors.Gray,new VoxelFaceVisibility(true,false,false));
        var walls=VoxelPatchMesher.Build(patch,8,Volume,_=>Colors.Gray,new VoxelFaceVisibility(false,true,false));
        var exterior=VoxelPatchMesher.Build(patch,8,Volume,_=>Colors.Gray,new VoxelFaceVisibility(false,false,true));
        Assert.That(floor.FaceCount,Is.EqualTo(1));
        Assert.That(floor.Normals.All(n=>n==Vector3.Up),Is.True);
        Assert.That(walls.FaceCount,Is.EqualTo(5));
        Assert.That(exterior.FaceCount,Is.Zero);
        Assert.That(body.IsDug(3,3,3),Is.True);
    }

    [Test]
    public void ExcavatingSingleInteriorCellCreatesSixFacesWithMaterialColour()
    {
        var body = new CelestialBodyState();
        var sphere = new SphereRegionShape(.5,.5,.5,4);
        var patch = new VoxelPatch(new VoxelAddress(SegmentAddress.Origin,0,0,0));
        body.SetDug(3,3,3);
        body.SetMaterialId(4,3,3,new DefinitionId("ore"));
        var data=VoxelPatchMesher.Build(patch,8,a=>new CelestialSegmentVolume(a,8,sphere,body),
            id=>id==new DefinitionId("ore")?Colors.Red:Colors.Gray);
        Assert.That(data.FaceCount,Is.EqualTo(6));
        Assert.That(data.Colors.Count(c=>c==Colors.Red),Is.EqualTo(4));
    }
    [Test]
    public void UndergroundCutawayRemovesCeilingButRetainsFloorAndWallsAndPhysicalRock()
    {
        var body=new CelestialBodyState();body.SetDug(3,3,3);
        var sphere=new SphereRegionShape(.5,.5,.5,4);
        var patch=new VoxelPatch(new VoxelAddress(SegmentAddress.Origin,0,0,0));
        ISegmentVolume Volume(SegmentAddress address)=>new CelestialSegmentVolume(address,8,sphere,body);
        var full=VoxelPatchMesher.Build(patch,8,Volume,_=>Colors.Gray);
        var cut=VoxelPatchMesher.Build(patch,8,Volume,_=>Colors.Gray,upperLayer:(0L,3));
        Assert.That(full.FaceCount,Is.EqualTo(6));
        Assert.That(cut.FaceCount,Is.EqualTo(5));
        Assert.That(cut.Normals.Contains(Vector3.Down),Is.False);
        Assert.That(cut.Normals.Contains(Vector3.Up),Is.True);
        Assert.That(Volume(SegmentAddress.Origin).GetKind(3,3,4),Is.EqualTo(SegmentTileKind.Rock));
        Assert.That(body.IsDug(3,3,3),Is.True);
    }
}
