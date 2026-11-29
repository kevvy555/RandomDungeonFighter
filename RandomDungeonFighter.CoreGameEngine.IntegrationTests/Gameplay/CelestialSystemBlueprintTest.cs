using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class CelestialSystemBlueprintTest
{
    [Test]
    public void BlueprintPreservesExistingProductionSeedChainAndBodyPositions()
    {
        var config = new SessionConfig(64,42,6);
        var plan = CelestialSystemBlueprint.Create(config,2,4);
        var rng = new Random(42 ^ 0x3A7F1B2C);
        var expectedSystem = SeedDeriver.DeriveRegionSeed(SeedDeriver.DeriveRegionSeed(42,Guid.Empty),Guid.Empty);
        Assert.That(plan.SolarSystemSeed,Is.EqualTo(expectedSystem));
        Assert.That(plan.Bodies.Count,Is.EqualTo(6));
        for(var i=0;i<6;i++)
        {
            Assert.That(plan.Bodies[i].Shape.Radius,Is.EqualTo(rng.Next(2,5)));
            Assert.That(plan.Bodies[i].DerivedSeed,Is.EqualTo(SeedDeriver.DeriveRegionSeed(expectedSystem,
                new Guid($"00000000-0000-0000-0000-{i:000000000000}"))));
        }
        Assert.That(plan.Bodies[3].Shape.CenterX,Is.EqualTo(-8.5));
        Assert.That(plan.Bodies[5].Shape.CenterZ,Is.EqualTo(16.5));
    }

    [Test]
    public void RegionTreeAndPreviewBlueprintShareShapesAndSeeds()
    {
        var config = new SessionConfig(64,42,6);
        var plan = CelestialSystemBlueprint.Create(config,3,3);
        var galaxy = plan.CreateRegionTree(config);
        var regions = galaxy.Children.Single().Children;
        Assert.That(regions.Select(x=>x.DerivedSeed),Is.EqualTo(plan.Bodies.Select(x=>x.DerivedSeed)));
        Assert.That(regions.Select(x=>x.Name),Is.EqualTo(plan.Bodies.Select(x=>x.Name)));
        Assert.That(regions.Select(x=>x.Shape),Is.EqualTo(plan.Bodies.Select(x=>x.Shape)));
        Assert.That(regions.Select(x=>x.Id).Distinct().Count(),Is.EqualTo(6));
    }
}
