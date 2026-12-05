using MineIT.WorldGeneration.SolarSystem;
using NUnit.Framework;
using WorldEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine;

public sealed class PlanetaryFrameFactoryTest
{
    [Test]
    public void CircularOrbitUsesPhysicalMetresAndReturnsAfterOnePeriod()
    {
        var header=new PlanetHeaderRecord("planet","Planet",1,0,1,0,"Habitable","Rocky",
            "RockyPlanet",6371,24,0,0,0,OrbitalPeriodDays:1);
        var zero=PlanetaryFrameFactory.Pose("star",header,0);
        var quarter=PlanetaryFrameFactory.Pose("star",header,21600);
        var full=PlanetaryFrameFactory.Pose("star",header,86400);
        Assert.That(zero.OriginInParent.ToMetres().X,Is.EqualTo(PlanetaryFrameFactory.AstronomicalUnitMetres).Within(.01));
        Assert.That(quarter.OriginInParent.ToMetres().Z,Is.EqualTo(PlanetaryFrameFactory.AstronomicalUnitMetres).Within(.01));
        Assert.That(full.OriginInParent.RelativeTo(zero.OriginInParent).Length(),Is.LessThan(.01));
        Assert.That(quarter.Rotation.IsOrthonormal,Is.True);
        Assert.That(zero.LinearVelocity.Z,Is.GreaterThan(0));
    }
}
