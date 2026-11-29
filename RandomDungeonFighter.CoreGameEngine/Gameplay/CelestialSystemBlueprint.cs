using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>The existing six-body system definition, shared by preview and production generation.</summary>
public sealed record CelestialSystemBlueprint(int GalaxySeed, int SolarSystemSeed,
    IReadOnlyList<CelestialBodyBlueprint> Bodies, RegionBounds Bounds)
{
    public static CelestialSystemBlueprint Create(SessionConfig config,int minRadius,int maxRadius)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (minRadius <= 0 || maxRadius <= 0) throw new ArgumentOutOfRangeException(nameof(minRadius));
        var rng = new Random(config.Seed ^ 0x3A7F1B2C);
        var galaxySeed = SeedDeriver.DeriveRegionSeed(config.Seed,Guid.Empty);
        var systemSeed = SeedDeriver.DeriveRegionSeed(galaxySeed,Guid.Empty);
        int Radius() => minRadius >= maxRadius ? minRadius : rng.Next(minRadius,checked(maxRadius+1));
        var positions = new (string Name,double X,double Y,double Z)[]
        {
            (config.CelestialBodyName,.5,.5,.5),
            ("Nearby Moon",10.5,.5,.5),
            ("Gas Giant",.5,14.5,.5),
            ("Ice World",-8.5,-5.5,8.5),
            ("Mining Asteroid",5.5,3.5,-6.5),
            ("Distant Star",22.5,.5,16.5)
        };
        var bodies = new List<CelestialBodyBlueprint>();
        for (var i=0;i<positions.Length;i++)
        {
            var (name,x,y,z)=positions[i];
            var seedId = new Guid($"00000000-0000-0000-0000-{i:000000000000}");
            bodies.Add(new(name,new SphereRegionShape(x,y,z,Radius()),
                SeedDeriver.DeriveRegionSeed(systemSeed,seedId)));
        }
        var bounds = bodies.Select(body=>body.Shape.BoundingBox).Aggregate(RegionBounds.Union);
        return new(galaxySeed,systemSeed,bodies.AsReadOnly(),bounds);
    }

    public Region CreateRegionTree(SessionConfig config)
    {
        // Preserve legacy persisted identities: each new session owns its region IDs.
        var galaxy = new Region(Guid.NewGuid(),config.GalaxyName,RegionType.Galaxy,Bounds,GalaxySeed);
        var system = new Region(Guid.NewGuid(),config.SolarSystemName,RegionType.SolarSystem,Bounds,SolarSystemSeed,galaxy);
        foreach (var body in Bodies)
            _ = new Region(Guid.NewGuid(),body.Name,RegionType.CelestialBody,body.Shape.BoundingBox,
                body.DerivedSeed,system,body.Shape);
        return galaxy;
    }
}

public sealed record CelestialBodyBlueprint(string Name,SphereRegionShape Shape,int DerivedSeed);
