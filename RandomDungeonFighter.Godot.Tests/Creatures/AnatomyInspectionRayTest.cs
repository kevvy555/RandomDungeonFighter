using Godot;
using RandomDungeonFighter.Godot.GraphicsEngine.Creatures;

namespace RandomDungeonFighter.Godot.Tests.Creatures;

public sealed class AnatomyInspectionRayTest
{
    [TestCase(false)]
    [TestCase(true)]
    public void RayUsesWorldDistanceAfterInverseMeshScale(bool rounded)
    {
        var hit=AnatomyInspectionRay.IntersectUnit(new Vector3(0,0,3),new Vector3(0,0,-2),rounded);
        Assert.That(hit,Is.EqualTo(1.25f).Within(.0001f));
        Assert.That(AnatomyInspectionRay.IntersectUnit(new Vector3(1,0,3),Vector3.Forward,rounded),Is.Null);
        Assert.That(AnatomyInspectionRay.IntersectUnit(new Vector3(0,0,3),Vector3.Back,rounded),Is.Null);
    }

    [Test]
    public void RoundedLimbDoesNotSelectEmptyBoxCorner()
    {
        var origin=new Vector3(.49f,.49f,2);
        Assert.That(AnatomyInspectionRay.IntersectUnit(origin,Vector3.Forward,false),Is.Not.Null);
        Assert.That(AnatomyInspectionRay.IntersectUnit(origin,Vector3.Forward,true),Is.Null);
    }
}
