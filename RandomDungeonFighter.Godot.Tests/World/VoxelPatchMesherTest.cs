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
    [Test]
    public void TextureLayersUseExposedFaceSemanticsAndCompleteQuadUvs()
    {
        var body=new CelestialBodyState();body.SetDug(3,3,3);
        var sphere=new SphereRegionShape(.5,.5,.5,4);
        var patch=new VoxelPatch(new VoxelAddress(SegmentAddress.Origin,0,0,0));
        var data=VoxelPatchMesher.Build(patch,8,a=>new CelestialSegmentVolume(a,8,sphere,body),
            _=>Colors.White,textureLayer:(cell,material,kind,floor,structure)=>floor?7:2);
        Assert.That(data.FaceCount,Is.EqualTo(6));
        Assert.That(data.UVs.Length,Is.EqualTo(data.Vertices.Length));
        Assert.That(data.TextureLayers.Length,Is.EqualTo(data.Vertices.Length));
        for(var i=0;i<data.Vertices.Length;i+=4)
        {
            Assert.That(data.UVs.Skip(i).Take(4).Distinct().Count(),Is.EqualTo(4));
            Assert.That(data.TextureLayers.Skip(i).Take(4).All(l=>l.X==(data.Normals[i]==Vector3.Up?7:2)),Is.True);
        }
    }

    [Test]
    public void RoomZeroAndUnannotatedRoomsHaveStableSeededStylesAcrossPatches()
    {
        const int size=8;
        var body=new CelestialBodyState();
        var sphere=new SphereRegionShape(.5,.5,.5,4);
        for(int x=6;x<=9;x++)
        {
            body.SetRoom(x,3,3);
            body.SetStructureId(x,3,3,0);
        }
        var layers=new List<int>();
        foreach(var segment in new[]{SegmentAddress.Origin,new SegmentAddress(1,0,0)})
        {
            var data=VoxelPatchMesher.Build(new VoxelPatch(new VoxelAddress(segment,0,0,0)),size,
                a=>new CelestialSegmentVolume(a,size,sphere,body),_=>Colors.White,
                new VoxelFaceVisibility(true,false,false),textureLayer:(cell,material,kind,floor,structure)=>
                {
                    Assert.That(kind,Is.EqualTo(VoxelTileType.Room));
                    Assert.That(structure,Is.Zero);
                    return LegacyWorldTextures.StructureVariant(42,structure,16)+1;
                });
            layers.AddRange(data.TextureLayers.Select(l=>(int)l.X));
        }
        Assert.That(layers.Count,Is.EqualTo(16));
        Assert.That(layers.Distinct().Count(),Is.EqualTo(1));
        Assert.That(Enumerable.Range(0,32).Select(seed=>LegacyWorldTextures.StructureVariant(seed,0,16)).Distinct().Count(),Is.GreaterThan(1));
        Assert.That(LegacyWorldTextures.StructureVariant(42,-1,16),Is.EqualTo(LegacyWorldTextures.StructureVariant(42,-7,16)));
    }

    [Test]
    public void TextureVariationHashIsStableAndIncludesSegmentCoordinates()
    {
        var cell=new VoxelAddress(SegmentAddress.Origin,3,3,3);
        Assert.That(LegacyWorldTextures.StableHash(cell),Is.EqualTo(LegacyWorldTextures.StableHash(cell)));
        Assert.That(LegacyWorldTextures.StableHash(cell),Is.Not.EqualTo(LegacyWorldTextures.StableHash(new VoxelAddress(new SegmentAddress(1,0,0),3,3,3))));
    }
}
