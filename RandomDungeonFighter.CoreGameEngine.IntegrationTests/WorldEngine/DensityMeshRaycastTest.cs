using MineIT.WorldGeneration.Coordinates.Geometry;
using WorldEngine.Terrain;
using NUnit.Framework;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine;

public sealed class DensityMeshRaycastTest
{
    [Test]
    public void ReturnsClosestTriangleAndCommittedRevision()
    {
        var mesh=new DensityMesh([new(-1,0,-1),new(-1,0,1),new(1,0,0),
            new(-1,-1,-1),new(-1,-1,1),new(1,-1,0)],[],[0,1,2,3,4,5],7);
        var hit=DensityMeshRaycast.Cast(mesh,new(0,3,0),new(0,-2,0),5);
        Assert.That(hit.HasValue,Is.True);
        Assert.That(hit!.Value.Distance,Is.EqualTo(3).Within(1e-9));
        Assert.That(hit.Value.Normal.Y,Is.GreaterThan(.99));
        Assert.That(hit.Value.Revision,Is.EqualTo(7));
        Assert.That(DensityMeshRaycast.Cast(mesh,new(0,3,0),new(0,-1,0),2),Is.Null);
    }
}
