using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Terrain.Features.Tectonics;
using MineIT.WorldGeneration.Terrain.Geology;
using NUnit.Framework;
using WorldEngine.Geology;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine.Geology;
public sealed class GeologyContextTest
{
    [Test]
    public void AntipodalDirectionsAreNotTheSameGeologicalRegion()
    {
        Assert.That(GeologyContext.AngularDistance(new(1,0,0),new(-1,0,0)),Is.EqualTo(Math.PI).Within(1e-12));
        Assert.That(GeologyContext.AngularDistance(new(1,0,0),new(1,0,0)),Is.Zero);
    }
    [Test]
    public void NoTectonicsUsesExplicitFallbackWithoutInventingAPlate()
    {
        var context=GeologyContext.Resolve(TectonicPlateLayout.Empty,new(0,0,1),500000,GeologyProvince.SedimentaryBasin);
        Assert.That(context.Crust,Is.Null);
        Assert.That(context.NearestFormation,Is.Null);
        Assert.That(context.BoundaryDistanceMetres,Is.EqualTo(double.PositiveInfinity));
        Assert.That(context.Compression+context.Extension+context.Shear+context.Magmatism,Is.Zero);
        Assert.That(context.SurfaceProvince,Is.EqualTo(GeologyProvince.SedimentaryBasin));
    }
}
