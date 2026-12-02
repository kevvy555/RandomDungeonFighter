using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Spatial;

public sealed class PhysicalDetachedPlacementTest
{
    private static DetachedAnatomyShape Branch()
    {
        var root=Guid.NewGuid();
        return new(root,1,new[]{new DetachedPartShape(root,BodyPartType.UpperArm,"mat_meat",
            0,0,0,.2f,.5f,.2f,0,0,0,1),
            new DetachedPartShape(Guid.NewGuid(),BodyPartType.LowerArm,"mat_meat",
            0,-.35f,0,.2f,.4f,.2f,0,0,0,1)});
    }

    [Test]
    public void WholeBranchNearWallIsPlacedInNearbyClearVolume()
    {
        var body=new CelestialBodyState();
        var world=new WorldVolumeQueries(8,a=>new UniformSegmentVolume(a,8,
            a.SegX<0?SegmentTileKind.Rock:SegmentTileKind.Open));
        var branch=Branch();
        var hit=new SpatialCoordinate(0,0,0,.05f,2,2);
        Assert.That(PhysicalDetachedPlacement.IsClear(world,body,hit,branch.GroundExtent()),Is.False);
        Assert.That(PhysicalDetachedPlacement.TryFind(world,body,hit,branch,out var anchor),Is.True);
        Assert.That(PhysicalDetachedPlacement.IsClear(world,body,anchor,branch.GroundExtent()),Is.True);
        Assert.That(PhysicalSight.Difference(anchor,hit,8).Length(),Is.LessThanOrEqualTo(.75f));
    }

    [Test]
    public void ImpossiblePlacementKeepsOriginalAnchorForExplicitLootRecovery()
    {
        var body=new CelestialBodyState();
        var world=new WorldVolumeQueries(8,a=>new UniformSegmentVolume(a,8,SegmentTileKind.Rock));
        var hit=new SpatialCoordinate(0,0,0,2,2,2);
        Assert.That(PhysicalDetachedPlacement.TryFind(world,body,hit,Branch(),out var anchor),Is.False);
        Assert.That(anchor,Is.EqualTo(hit));
    }
}
