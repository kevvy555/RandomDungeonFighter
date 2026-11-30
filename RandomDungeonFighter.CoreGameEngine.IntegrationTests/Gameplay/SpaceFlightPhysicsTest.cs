using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class SpaceFlightPhysicsTest
{
    [Test]
    public void DiagonalThrustMatchesCardinalAccelerationAndDamping()
    {
        var position=new SpatialCoordinate(0,0,0,4,4,4);
        var initial=new SpaceFlightState(position,(0,0,0));
        var empty=Array.Empty<(Region,SphereRegionShape)>();
        var cardinal=SpaceFlightPhysics.Step(initial,new InputState(true,false,false,false),.1,6,64,empty);
        var diagonal=SpaceFlightPhysics.Step(initial,new InputState(true,false,false,true),.1,6,64,empty);
        var expected=6*Math.Exp(-.05);
        Assert.That(cardinal.Velocity.Y,Is.EqualTo(-expected).Within(1e-9));
        Assert.That(Math.Sqrt(diagonal.Velocity.X*diagonal.Velocity.X+diagonal.Velocity.Y*diagonal.Velocity.Y),
            Is.EqualTo(expected).Within(1e-9));
    }

    [Test]
    public void CoastingPreservesLocalPrecisionAcrossHugeSegmentBoundaries()
    {
        var position=new SpatialCoordinate(9000000000000000,0,0,63.75f,1,2);
        var next=SpaceFlightPhysics.Step(new SpaceFlightState(position,(5,0,0)),
            InputState.None,.1,6,64,Array.Empty<(Region,SphereRegionShape)>());
        Assert.That(next.Position.Segment.SegX,Is.EqualTo(position.Segment.SegX+1));
        Assert.That(SpatialCoordinateMath.RelativeTo(next.Position,position,64).X,
            Is.EqualTo(.5*Math.Exp(-.05)).Within(1e-5));
    }

    [Test]
    public void GravityAndVelocityCapUseExistingSegmentUnitConstants()
    {
        var sphere=new SphereRegionShape(2,0,0,1);
        var region=new Region(Guid.NewGuid(),"Body",RegionType.CelestialBody,sphere.BoundingBox,42,shape:sphere);
        var position=new SpatialCoordinate(0,0,0,0,0,0);
        var next=SpaceFlightPhysics.Step(new SpaceFlightState(position,(0,0,0)),
            InputState.None,1,6,64,new[]{(region,sphere)});
        Assert.That(next.Velocity.X,Is.EqualTo(.1*64/4*Math.Exp(-.5)).Within(1e-9));
        Assert.That(next.Velocity.Y,Is.Zero);
        var capped=SpaceFlightPhysics.Step(new SpaceFlightState(position,(10000,0,0)),
            InputState.None,.1,6,64,Array.Empty<(Region,SphereRegionShape)>());
        Assert.That(capped.Velocity.X,Is.EqualTo(320).Within(1e-9));
    }
    [Test]
    public void FastFlightCannotSkipFirstBodyWhenEndpointLiesBeyondBothBodies()
    {
        var near=new SphereRegionShape(2,0,0,1);
        var far=new SphereRegionShape(6,0,0,1);
        var a=new Region(Guid.NewGuid(),"Near",RegionType.CelestialBody,near.BoundingBox,42,shape:near);
        var b=new Region(Guid.NewGuid(),"Far",RegionType.CelestialBody,far.BoundingBox,42,shape:far);
        var start=SpatialCoordinateMath.FromSegmentUnits(0,0,0,64);
        var end=SpatialCoordinateMath.FromSegmentUnits(10,0,0,64);
        var hit=SpaceFlightPhysics.FindFirstApproach(start,end,64,new[]{(b,far),(a,near)},.3,0);
        Assert.That(hit,Is.Not.Null);
        Assert.That(hit!.Value.Region.Id,Is.EqualTo(a.Id));
        Assert.That(hit.Value.Fraction,Is.EqualTo(.07).Within(1e-9));
    }

    [Test]
    public void GraceExcludesEarlierApproachAndMissesDoNotInventArrival()
    {
        var sphere=new SphereRegionShape(2,0,0,1);
        var region=new Region(Guid.NewGuid(),"Body",RegionType.CelestialBody,sphere.BoundingBox,42,shape:sphere);
        var start=SpatialCoordinateMath.FromSegmentUnits(0,0,0,64);
        var end=SpatialCoordinateMath.FromSegmentUnits(10,0,0,64);
        Assert.That(SpaceFlightPhysics.FindFirstApproach(start,end,64,new[]{(region,sphere)},.3,.4),Is.Null);
        var hit=SpaceFlightPhysics.FindFirstApproach(start,end,64,new[]{(region,sphere)},.3,.2);
        Assert.That(hit!.Value.Fraction,Is.EqualTo(.2));
        var above=SpatialCoordinateMath.FromSegmentUnits(0,2,0,64);
        var aboveEnd=SpatialCoordinateMath.FromSegmentUnits(10,2,0,64);
        Assert.That(SpaceFlightPhysics.FindFirstApproach(above,aboveEnd,64,new[]{(region,sphere)},.3,0),Is.Null);
    }
}
