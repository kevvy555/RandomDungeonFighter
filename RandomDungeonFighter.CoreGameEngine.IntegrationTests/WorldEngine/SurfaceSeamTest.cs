using MineIT.WorldGeneration.Coordinates.Geometry;
using WorldEngine.Terrain;
using NUnit.Framework;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine;

public sealed class SurfaceSeamTest
{
    private static BoundaryEdge[] Square(double y)=>[
        new(new(-1,y,-1),new(1,y,-1)),new(new(1,y,-1),new(1,y,1)),
        new(new(1,y,1),new(-1,y,1)),new(new(-1,y,1),new(-1,y,-1))];

    [Test]
    public void ConnectsBothContoursWithoutChangingTheirHeights()
    {
        var result=SurfaceSeam.Build(-1,1,-1,1,Square(2),Square(0),5);
        Assert.That(result.Indices.Length,Is.EqualTo(24));
        Assert.That(result.Vertices.All(p=>p.Y is 0 or 2),Is.True);
        Assert.That(result.Revision,Is.EqualTo(5));
    }

    [Test]
    public void RejectsMissingAndMultivaluedContours()
    {
        Assert.Throws<InvalidOperationException>(()=>SurfaceSeam.Build(-1,1,-1,1,Square(2),[],0));
        Assert.Throws<InvalidOperationException>(()=>SurfaceSeam.Build(-1,1,-1,1,
            Square(2),Square(0).Concat(Square(-1)).ToArray(),0));
    }
}
