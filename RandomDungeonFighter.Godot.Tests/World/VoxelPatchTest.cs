using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.World;

namespace RandomDungeonFighter.Godot.Tests.World;

public sealed class VoxelPatchTest
{
    [Test]
    public void BoundaryEditInvalidatesAdjacentPatchAcrossSegment()
    {
        var voxel = new VoxelAddress(new SegmentAddress(-1,0,0),63,10,10);
        var patches = VoxelPatch.Affected(voxel,64);
        Assert.That(patches.Count,Is.EqualTo(2));
        Assert.That(patches,Does.Contain(new VoxelPatch(new VoxelAddress(SegmentAddress.Origin,0,8,8))));
    }

    [Test]
    public void PatchWindowIsBoundedAndCenterFirst()
    {
        var position=new SpatialCoordinate(-1,1,2,63.5f,1,1);
        var patches=VoxelPatch.Around(position,64,2);
        Assert.That(patches.Count,Is.EqualTo(125));
        Assert.That(patches.Distinct().Count(),Is.EqualTo(125));
        Assert.That(patches[0],Is.EqualTo(new VoxelPatch(new VoxelAddress(position.Segment,56,0,0))));
    }
}
