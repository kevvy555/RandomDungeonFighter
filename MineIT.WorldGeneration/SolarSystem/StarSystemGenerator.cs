using MineIT.WorldGeneration.Content;
using MineIT.WorldGeneration.Galaxy;
using MineIT.WorldGeneration.Generation;
using MineIT.WorldGeneration.Generation.Tables;
using MineIT.WorldGeneration.Seeds;
using MineIT.WorldGeneration.Universe;

namespace MineIT.WorldGeneration.SolarSystem;

public sealed record StarSystemCreateOptions
{
    public string? StarSystemId { get; init; }

    public string? StarSystemType { get; init; }

    public string? PrimaryStarType { get; init; }

    public int? PlanetCount { get; init; }
}

public static class StarSystemGenerator
{
    public static StarSystemRecord Create(
        int starSystemSeed,
        UniverseRecord universe,
        GalaxyRecord galaxy,
        GenerationContentCatalog catalog,
        int regionX,
        int regionY,
        int regionZ,
        int systemIndex,
        StarSystemCreateOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(universe);
        ArgumentNullException.ThrowIfNull(galaxy);
        ArgumentNullException.ThrowIfNull(catalog);

        var tables = catalog.SolarSystem;
        var systemAgeBand = RollSystemAgeBand(starSystemSeed, galaxy, tables);
        var systemAgeRange = catalog.Universe.AgeBandRangesGa[systemAgeBand];
        var starSystemAgeGa = Math.Min(
            Math.Clamp(
                DeterministicRng.Uniform(
                    systemAgeRange.Min,
                    systemAgeRange.Max,
                    SeedDerivation.DeriveSubSeed(starSystemSeed, "system-age")),
                0.1,
                universe.UniverseAgeGa),
            13.0);

        var starSystemType = options?.StarSystemType
            ?? RollStarSystemType(starSystemSeed, galaxy, tables);
        var planetCount = options?.PlanetCount
            ?? RollPlanetCount(starSystemSeed, starSystemType, tables);
        var resourceBiasOutcome = DeterministicRng.WeightedPickOutcome(
            tables.ResourceBiasWeights,
            SeedDerivation.DeriveSubSeed(starSystemSeed, "resource-bias"));
        var resourceBiasNorm = tables.ResourceBiasNormByOutcome.TryGetValue(resourceBiasOutcome, out var norm)
            ? norm
            : 0.5;

        var primaryStarType = options?.PrimaryStarType
            ?? RollPrimaryStarType(starSystemSeed, universe, galaxy, starSystemType, tables);
        var luminosity = tables.StarLuminositySolarUnits.TryGetValue(primaryStarType, out var lStar)
            ? lStar
            : 1.0;
        var orbitBounds = OrbitZone.ComputeBounds(luminosity);
        var hasHabitableZone = OrbitZone.HasHabitableZone(orbitBounds);

        var hasAsteroidBelt = string.Equals(starSystemType, "AsteroidRich", StringComparison.OrdinalIgnoreCase)
            || DeterministicRng.HashToUnitInterval(
                SeedDerivation.DeriveSubSeed(starSystemSeed, "asteroid-belt")) < tables.AsteroidBeltChance;

        var systemVolatileBias = ComputeSystemVolatileBias(galaxy, starSystemType, resourceBiasNorm, tables);
        var systemCarbonBias = ComputeSystemCarbonBias(galaxy, starSystemType, resourceBiasNorm, tables);
        var systemSulphurBias = ComputeSystemSulphurBias(galaxy, starSystemType, resourceBiasNorm, tables);

        var starSystemId = options?.StarSystemId
            ?? StarSystemSectorScanner.BuildStarSystemId(galaxy.GalaxyId, regionX, regionY, regionZ, systemIndex);
        var sectorId = StarSystemSectorScanner.BuildSectorId(galaxy.GalaxyId, regionX, regionY, regionZ);

        var generatedName = StarSystemNameGenerator.Generate(
            starSystemSeed,
            tables.SystemNamePrefixes,
            tables.SystemNameMiddles,
            tables.SystemNameSuffixes);

        var layoutInput = new OrbitalLayoutInput(
            StarSystemSeed: starSystemSeed,
            StarSystemId: starSystemId,
            StarSystemName: generatedName.Name,
            StarSystemNameStem: generatedName.NameStem,
            StarSystemType: starSystemType,
            PlanetCount: planetCount,
            LuminositySolarUnits: luminosity,
            OrbitBounds: orbitBounds,
            SystemVolatileBias: systemVolatileBias,
            SystemCarbonBias: systemCarbonBias,
            SystemSulphurBias: systemSulphurBias,
            ForceHabitableSlot: string.Equals(starSystemType, "HabitableRich", StringComparison.OrdinalIgnoreCase),
            Catalog: catalog);

        var planets = OrbitalLayoutGenerator.GeneratePlanets(layoutInput);
        var asteroidBelts = hasAsteroidBelt
            ? OrbitalLayoutGenerator.GenerateAsteroidBelts(
                starSystemSeed,
                orbitBounds,
                planets,
                tables)
            : [];

        return new StarSystemRecord(
            StarSystemId: starSystemId,
            Name: generatedName.Name,
            NameStem: generatedName.NameStem,
            Seed: starSystemSeed,
            GenerationVersion: GenerationVersion.Current,
            GalaxyId: galaxy.GalaxyId,
            SectorId: sectorId,
            RegionX: regionX,
            RegionY: regionY,
            RegionZ: regionZ,
            StarCount: tables.StarCount,
            PrimaryStar: new StarRecord(primaryStarType, luminosity),
            AgeBand: systemAgeBand,
            StarSystemAgeGa: starSystemAgeGa,
            FrostLineAu: orbitBounds.FrostLineAu,
            StarSystemType: starSystemType,
            PlanetCount: planets.Count,
            HasAsteroidBelt: asteroidBelts.Count > 0,
            HasHabitableZone: hasHabitableZone,
            ResourceBiasLabel: resourceBiasOutcome,
            ResourceBias: resourceBiasNorm,
            Planets: planets,
            AsteroidBelts: asteroidBelts);
    }

    private static string RollSystemAgeBand(
        int starSystemSeed,
        GalaxyRecord galaxy,
        SolarSystemGenerationTables tables)
    {
        var baseWeights = tables.SystemAgeBandWeights;
        if (tables.GalaxyAgeBandSystemAgeBias.TryGetValue(galaxy.AgeBand, out var bias))
            baseWeights = WeightTableMath.ApplyModifiers(baseWeights, bias);

        return DeterministicRng.WeightedPickOutcome(
            baseWeights,
            SeedDerivation.DeriveSubSeed(starSystemSeed, "system-age-band"));
    }

    private static string RollStarSystemType(
        int starSystemSeed,
        GalaxyRecord galaxy,
        SolarSystemGenerationTables tables)
    {
        var baseWeights = tables.StarSystemTypeWeights;
        if (tables.GalaxyAgeBandSystemTypeModifiers.TryGetValue(galaxy.AgeBand, out var modifiers))
            baseWeights = WeightTableMath.ApplyModifiers(baseWeights, modifiers);

        var habitableRichMultiplier = Lerp(0.6, 1.4, galaxy.HabitabilityBias);
        baseWeights = WeightTableMath.ScaleOutcome(
            baseWeights,
            "HabitableRich",
            habitableRichMultiplier * (tables.HabitableRichWeightBase / 10d));

        return DeterministicRng.WeightedPickOutcome(
            baseWeights,
            SeedDerivation.DeriveSubSeed(starSystemSeed, "system-type"));
    }

    private static int RollPlanetCount(
        int starSystemSeed,
        string starSystemType,
        SolarSystemGenerationTables tables)
    {
        if (!tables.StarSystemTypePlanetCountRanges.TryGetValue(starSystemType, out var range))
            range = new RollRange(3, 6);

        var roll = DeterministicRng.Uniform(
            range.Min,
            range.Max,
            SeedDerivation.DeriveSubSeed(starSystemSeed, "planet-count"));
        return Math.Max(0, (int)Math.Round(roll));
    }

    private static string RollPrimaryStarType(
        int starSystemSeed,
        UniverseRecord universe,
        GalaxyRecord galaxy,
        string starSystemType,
        SolarSystemGenerationTables tables)
    {
        if (!tables.PrimaryStarTypeWeightsByGalaxyAgeBand.TryGetValue(galaxy.AgeBand, out var baseWeights))
            baseWeights = tables.PrimaryStarTypeWeightsByGalaxyAgeBand.Values.First();

        if (tables.UniverseAgeRangeStarModifiers.TryGetValue(universe.AgeRange, out var universeModifiers))
            baseWeights = WeightTableMath.ApplyModifiers(baseWeights, universeModifiers);

        var systemTypeKey = tables.StarSystemTypeStarModifiers.ContainsKey(starSystemType)
            ? starSystemType
            : "Default";
        if (tables.StarSystemTypeStarModifiers.TryGetValue(systemTypeKey, out var systemTypeModifiers))
            baseWeights = WeightTableMath.ApplyModifiers(baseWeights, systemTypeModifiers);

        return DeterministicRng.WeightedPickOutcome(
            baseWeights,
            SeedDerivation.DeriveSubSeed(starSystemSeed, "primary-star"));
    }

    private static double ComputeSystemVolatileBias(
        GalaxyRecord galaxy,
        string starSystemType,
        double resourceBiasNorm,
        SolarSystemGenerationTables tables)
    {
        var modifier = ResolveModifier(starSystemType, tables.StarSystemTypeVolatileModifiers);
        return (galaxy.VolatileRichness - 0.5) + modifier + ((resourceBiasNorm - 0.5) * 0.1);
    }

    private static double ComputeSystemCarbonBias(
        GalaxyRecord galaxy,
        string starSystemType,
        double resourceBiasNorm,
        SolarSystemGenerationTables tables)
    {
        var modifier = ResolveModifier(starSystemType, tables.StarSystemTypeCarbonModifiers);
        return (galaxy.OrganicRichness - 0.5) + modifier + ((resourceBiasNorm - 0.5) * 0.08);
    }

    private static double ComputeSystemSulphurBias(
        GalaxyRecord galaxy,
        string starSystemType,
        double resourceBiasNorm,
        SolarSystemGenerationTables tables)
    {
        var modifier = ResolveModifier(starSystemType, tables.StarSystemTypeSulphurModifiers);
        return (galaxy.ReactiveRichness - 0.5) + modifier + ((resourceBiasNorm - 0.5) * 0.06);
    }

    private static double ResolveModifier(string key, IReadOnlyDictionary<string, double> modifiers) =>
        modifiers.TryGetValue(key, out var modifier) ? modifier : 0d;

    private static double Lerp(double min, double max, double t) => min + ((max - min) * t);
}
