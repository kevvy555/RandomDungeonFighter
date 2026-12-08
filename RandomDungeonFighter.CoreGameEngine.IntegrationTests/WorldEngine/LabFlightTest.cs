using MineIT.WorldGeneration.Coordinates.Geometry;
using NUnit.Framework;
using WorldEngine.Motion;
using WorldEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine;
public sealed class LabFlightTest
{
    [Test]
    public void HyperdriveTapersToOrdinaryApproachAndRespectsPreparation()
    {
        Assert.That(LabFlight.CruiseTimeRate(100,1,true,.3,false),Is.EqualTo(2000));
        Assert.That(LabFlight.CruiseTimeRate(100,4,true,.8,false),Is.InRange(100d,8000d));
        Assert.That(LabFlight.CruiseTimeRate(100,4,true,.95,false),Is.EqualTo(20).Within(1e-8));
        Assert.That(LabFlight.CruiseTimeRate(100,4,true,.95,true),Is.EqualTo(10).Within(1e-8));
        Assert.That(LabFlight.CruiseTimeRate(100,.25,false,.2,false),Is.EqualTo(25));
    }

    [Test]
    public void ManualFlightPreservesPlanetaryFrameAndLandsBeforeDisembark()
    {
        var frames=new ReferenceFrameRegistry();
        frames.Add(new("system",ReferenceFrameKind.StarSystem,null,null));
        frames.Add(new("p",ReferenceFrameKind.CelestialBody,"system",_=>new(MetricPosition.Origin("system"),FrameRotation.Identity,default,default)));
        var start=MetricPosition.FromMetres("p",new(1000,0,0));
        var flight=new LabFlight(frames,"system",start,10);
        flight.Board(start);flight.BeginAtmospheric();
        var next=start.Translate(new(10,100,0));
        flight.MoveAtmospheric(next,1);
        Assert.That(flight.Phase,Is.EqualTo(LabFlightPhase.Atmospheric));
        Assert.That(flight.Motion.Position,Is.EqualTo(next));
        Assert.That(flight.Motion.Velocity,Is.EqualTo(new Vector3D(10,100,0)));
        Assert.Throws<ArgumentException>(()=>flight.MoveAtmospheric(MetricPosition.Origin("system"),1));
        Assert.Throws<InvalidOperationException>(flight.Disembark);
        var pad=start.Translate(new(0,100,0));
        flight.BeginLocalDescent(pad,5);
        flight.AdvanceGuided(5);
        Assert.That(flight.Phase,Is.EqualTo(LabFlightPhase.Boarded));
        Assert.That(flight.Motion.Position,Is.EqualTo(pad));
        flight.Disembark();
        Assert.That(flight.Phase,Is.EqualTo(LabFlightPhase.Landed));
    }

    [Test]
    public void BoardingAscentCruiseAndLandingPreserveFrameIdentity()
    {
        var frames=new ReferenceFrameRegistry();
        frames.Add(new("system",ReferenceFrameKind.StarSystem,null,null));
        foreach(var id in new[]{"a","b"})
        {
            var origin=MetricPosition.FromMetres("system",new(id=="a"?0:1e9,0,0));
            frames.Add(new(id,ReferenceFrameKind.CelestialBody,"system",_=>new(origin,FrameRotation.Identity,default,default)));
        }
        var start=MetricPosition.FromMetres("a",new(1000,0,0));
        var flight=new LabFlight(frames,"system",start,10);
        Assert.Throws<InvalidOperationException>(()=>flight.Board(start.Translate(new(10,0,0))));
        flight.Board(start);flight.Launch();flight.Ascend(3,1100);
        Assert.That(flight.Phase,Is.EqualTo(LabFlightPhase.Space));
        Assert.That(flight.Motion.Position.FrameId,Is.EqualTo("system"));
        var approach=MetricPosition.FromMetres("b",new(1100,0,0));
        flight.BeginCruise(approach,1000);flight.AdvanceCruise(1000);
        Assert.That(flight.Progress,Is.EqualTo(.025).Within(1e-9));
        flight.AdvanceGuided(475);
        Assert.That(flight.Phase,Is.EqualTo(LabFlightPhase.Cruise));
        Assert.That(flight.Progress,Is.EqualTo(.5));
        flight.AdvanceGuided(500);
        Assert.That(flight.Motion.Position.RelativeTo(approach).Length(),Is.LessThan(.001));
        Assert.That(flight.Phase,Is.EqualTo(LabFlightPhase.Approach));
        var landed=MetricPosition.FromMetres("b",new(1002,0,0));
        flight.BeginDescent(landed,10);flight.AdvanceGuided(10);
        Assert.That(flight.Motion.Position,Is.EqualTo(landed));
        Assert.That(flight.Phase,Is.EqualTo(LabFlightPhase.Boarded));
        flight.Disembark();Assert.That(flight.Phase,Is.EqualTo(LabFlightPhase.Landed));
    }
}
