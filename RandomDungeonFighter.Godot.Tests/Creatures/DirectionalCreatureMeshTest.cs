using Godot;
using RandomDungeonFighter.Godot.GraphicsEngine.Creatures;

namespace RandomDungeonFighter.Godot.Tests.Creatures;

public sealed class DirectionalCreatureMeshTest
{
    [TestCase(0,0,0,1)]
    [TestCase(1,0,0,-1)]
    [TestCase(2,1,0,0)]
    [TestCase(3,-1,0,0)]
    [TestCase(4,0,1,0)]
    [TestCase(5,0,-1,0)]
    public void DirectionalPatchCentersFaceTheExpectedRigAxis(int face,int x,int y,int z)
    {
        var expected=new Vector3(x,y,z);
        var sample=DirectionalCreatureMesh.Sample(face,.5f,.5f,true);
        Assert.That(sample.Normal,Is.EqualTo(expected));
        Assert.That(sample.Position,Is.EqualTo(expected*.5f));
        Assert.That(sample.UV.X,Is.EqualTo((face%3+.5f)/3).Within(.00001f));
        Assert.That(sample.UV.Y,Is.EqualTo((face/3+.5f)/2).Within(.00001f));
    }

    [Test]
    public void RoundedHeadStaysInsideSharedUnitSphereAndAtlasPatch()
    {
        for(var face=0;face<6;face++)
        for(var y=0;y<=12;y++)
        for(var x=0;x<=12;x++)
        {
            var v=DirectionalCreatureMesh.Sample(face,x/12f,y/12f,true);
            Assert.That(v.Position.Length(),Is.EqualTo(.5f).Within(.00001f));
            Assert.That(v.Normal.Length(),Is.EqualTo(1f).Within(.00001f));
            Assert.That(v.UV.X,Is.GreaterThan((face%3)/3f).And.LessThan((face%3+1)/3f));
            Assert.That(v.UV.Y,Is.GreaterThan((face/3)/2f).And.LessThan((face/3+1)/2f));
        }
    }

    [Test]
    public void FrontTextureHasUIncreasingRightAndVIncreasingDown()
    {
        var left=DirectionalCreatureMesh.Sample(0,0,.5f,true);
        var right=DirectionalCreatureMesh.Sample(0,1,.5f,true);
        var top=DirectionalCreatureMesh.Sample(0,.5f,1,true);
        var bottom=DirectionalCreatureMesh.Sample(0,.5f,0,true);
        Assert.That(right.Position.X,Is.GreaterThan(left.Position.X));
        Assert.That(right.UV.X,Is.GreaterThan(left.UV.X));
        Assert.That(top.Position.Y,Is.GreaterThan(bottom.Position.Y));
        Assert.That(top.UV.Y,Is.LessThan(bottom.UV.Y));
    }
}
