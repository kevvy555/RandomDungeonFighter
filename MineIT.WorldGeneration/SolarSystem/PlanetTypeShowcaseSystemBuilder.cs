using MineIT.WorldGeneration.Content;
using MineIT.WorldGeneration.Generation.Tables;
using MineIT.WorldGeneration.Planet.Types;
using MineIT.WorldGeneration.Seeds;

namespace MineIT.WorldGeneration.SolarSystem;

public static class PlanetTypeShowcaseSystemBuilder
{
    private const string RockyBodyKind = "RockyPlanet";
    private const string ShowcaseStarType = "YellowStar";
    private const double InnerFloorScale = 0.45;
    private const double OuterCapScale = 1.8;
    private const double MinPlanetSeparationAu = 0.05;

    public static StarSystemRecord Build(StarSystemRecord baseSystem, GenerationContentCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(baseSystem);
        ArgumentNullException.ThrowIfNull(catalog);

        var orderedTypes = OrderPlanetTypes(catalog);
        var tables = catalog.SolarSystem;
        var showcaseStar = ResolveShowcasePrimaryStar(tables);
        var luminosity = showcaseStar.LuminositySolarUnits;
        var orbitBounds = OrbitZone.ComputeBounds(luminosity);
        var innerFloorAu = Math.Max(0.05, orbitBounds.InnerAu * InnerFloorScale);
        var outerCapAu = Math.Min(
            tables.OuterOrbitCapAu,
            Math.Max(orbitBounds.FrostLineAu * 1.5, orbitBounds.OuterAu * OuterCapScale));
        var slots = BuildLogSpacedSlots(
            innerFloorAu,
            outerCapAu,
            PlanetTypeShowcaseIds.PlanetCount,
            MinPlanetSeparationAu);

        var planets = new List<PlanetHeaderRecord>(PlanetTypeShowcaseIds.PlanetCount);
        for (var orbitIndex = 0; orbitIndex < orderedTypes.Count; orbitIndex++)
        {
            var planetType = orderedTypes[orbitIndex];
            var orbitDistanceAu = slots[orbitIndex];
            planets.Add(CreatePlanetHeader(
                baseSystem,
                catalog,
                planetType,
                orbitIndex,
                orbitDistanceAu,
                orbitBounds,
                luminosity,
                tables));
        }

        EnforceMinimumSeparation(planets, baseSystem, orbitBounds, luminosity, tables);

        return baseSystem with
        {
            PrimaryStar = showcaseStar,
            FrostLineAu = orbitBounds.FrostLineAu,
            StarSystemType = PlanetTypeShowcaseIds.ShowcaseSystemType,
            PlanetCount = planets.Count,
            HasHabitableZone = OrbitZone.HasHabitableZone(orbitBounds),
            Planets = planets,
            AsteroidBelts = [],
            HasAsteroidBelt = false,
        };
    }

    public static PlanetHeaderRecord? FindPlanet(StarSystemRecord system, PlanetType planetType)
    {
        var expectedId = PlanetTypeShowcaseIds.BuildPlanetId(system.StarSystemId, planetType);
        return system.Planets.FirstOrDefault(planet =>
            string.Equals(planet.PlanetId, expectedId, StringComparison.Ordinal));
    }

    private static IReadOnlyList<PlanetType> OrderPlanetTypes(GenerationContentCatalog catalog)
    {
        var centroids = catalog.PlanetTypeCentroids;
        return Enum.GetValues<PlanetType>()
            .OrderByDescending(type => GetCentroidValue(centroids, type, "BaseTemperatureC"))
            .ThenByDescending(type => GetCentroidValue(centroids, type, "Volcanism"))
            .ThenByDescending(type => GetCentroidValue(centroids, type, "LiquidAmount"))
            .ThenBy(type => type.ToString(), StringComparer.Ordinal)
            .ToList();
    }

    private static double GetCentroidValue(
        PlanetTypeCentroids centroids,
        PlanetType planetType,
        string key)
    {
        if (!centroids.CentroidsByPlanetType.TryGetValue(planetType.ToString(), out var centroid)
            || !centroid.TryGetValue(key, out var value))
        {
            return 0d;
        }

        return value;
    }

    private static PlanetHeaderRecord CreatePlanetHeader(
        StarSystemRecord baseSystem,
        GenerationContentCatalog catalog,
        PlanetType planetType,
        int orbitIndex,
        double orbitDistanceAu,
        OrbitZoneBounds orbitBounds,
        double luminositySolarUnits,
        SolarSystemGenerationTables tables)
    {
        var planetSeed = SeedDerivation.DeriveSubSeed(
            baseSystem.Seed,
            $"showcase-{PlanetTypeCatalog.ToId(planetType)}");
        var orbitSeed = SeedDerivation.DeriveSubSeed(baseSystem.Seed, $"showcase-orbit-{orbitIndex}");
        var orbitZone = OrbitZone.Classify(orbitDistanceAu, orbitBounds);
        var planetTypeHint = AssignPlanetTypeHint(orbitDistanceAu, orbitIndex, orbitBounds);
        var radiusKm = PlanetTypeShowcaseCentroidOverridesBuilder.ResolveRadiusKm(planetType, catalog);
        var eccentricity = DeterministicRng.Uniform(
            tables.DefaultEccentricityRange.Min,
            tables.DefaultEccentricityRange.Max,
            SeedDerivation.DeriveSubSeed(orbitSeed, "eccentricity"));
        var orbitalPhaseRadians = DeterministicRng.Uniform(
            0,
            Math.PI * 2d,
            SeedDerivation.DeriveSubSeed(orbitSeed, "orbital-phase"));
        var staticMapAngleDegrees = DeterministicRng.Uniform(
            0,
            360,
            SeedDerivation.DeriveSubSeed(orbitSeed, "static-map-angle"));
        var orbitalPeriodDays = OrbitZone.OrbitalPeriodDays(orbitDistanceAu, luminositySolarUnits);
        var perihelionAu = orbitDistanceAu * (1d - eccentricity);
        var aphelionAu = orbitDistanceAu * (1d + eccentricity);
        var rotationHours = ComputeRotationHours(
            radiusKm,
            orbitDistanceAu,
            luminositySolarUnits,
            orbitalPeriodDays,
            orbitZone,
            planetSeed,
            tables);

        return new PlanetHeaderRecord(
            PlanetId: PlanetTypeShowcaseIds.BuildPlanetId(baseSystem.StarSystemId, planetType),
            DisplayName: PlanetTypeCatalog.GetDisplayName(planetType),
            PlanetSeed: planetSeed,
            OrbitIndex: orbitIndex,
            OrbitDistanceAU: orbitDistanceAu,
            Eccentricity: eccentricity,
            OrbitZone: orbitZone,
            PlanetTypeHint: planetTypeHint,
            BodyKind: RockyBodyKind,
            RadiusKm: radiusKm,
            RotationHours: rotationHours,
            PlanetVolatileBias: ComputePlanetVolatileBias(baseSystem, orbitZone, planetTypeHint, tables),
            PlanetCarbonBias: ComputePlanetCarbonBias(baseSystem, orbitZone, planetTypeHint, tables),
            PlanetSulphurBias: ComputePlanetSulphurBias(baseSystem, orbitZone, planetTypeHint, tables),
            SizeClassHint: ResolveSizeClassHint(radiusKm),
            OrbitalPhaseRadians: orbitalPhaseRadians,
            StaticMapAngleDegrees: staticMapAngleDegrees,
            OrbitalPeriodDays: orbitalPeriodDays,
            PerihelionAU: perihelionAu,
            AphelionAU: aphelionAu);
    }

    private static void EnforceMinimumSeparation(
        IList<PlanetHeaderRecord> planets,
        StarSystemRecord baseSystem,
        OrbitZoneBounds orbitBounds,
        double luminositySolarUnits,
        SolarSystemGenerationTables tables)
    {
        for (var i = 1; i < planets.Count; i++)
        {
            var previous = planets[i - 1];
            var current = planets[i];
            if (current.OrbitDistanceAU - previous.OrbitDistanceAU >= MinPlanetSeparationAu)
                continue;

            var adjustedDistance = previous.OrbitDistanceAU + MinPlanetSeparationAu;
            planets[i] = ApplyOrbitDistance(
                current,
                adjustedDistance,
                i,
                orbitBounds,
                luminositySolarUnits,
                baseSystem,
                tables);
        }
    }

    private static PlanetHeaderRecord ApplyOrbitDistance(
        PlanetHeaderRecord header,
        double orbitDistanceAu,
        int orbitIndex,
        OrbitZoneBounds orbitBounds,
        double luminositySolarUnits,
        StarSystemRecord baseSystem,
        SolarSystemGenerationTables tables)
    {
        var orbitZone = OrbitZone.Classify(orbitDistanceAu, orbitBounds);
        var planetTypeHint = AssignPlanetTypeHint(orbitDistanceAu, orbitIndex, orbitBounds);
        return header with
        {
            OrbitDistanceAU = orbitDistanceAu,
            OrbitZone = orbitZone,
            PlanetTypeHint = planetTypeHint,
            OrbitalPeriodDays = OrbitZone.OrbitalPeriodDays(orbitDistanceAu, luminositySolarUnits),
            PerihelionAU = orbitDistanceAu * (1d - header.Eccentricity),
            AphelionAU = orbitDistanceAu * (1d + header.Eccentricity),
            PlanetVolatileBias = ComputePlanetVolatileBias(baseSystem, orbitZone, planetTypeHint, tables),
            PlanetCarbonBias = ComputePlanetCarbonBias(baseSystem, orbitZone, planetTypeHint, tables),
            PlanetSulphurBias = ComputePlanetSulphurBias(baseSystem, orbitZone, planetTypeHint, tables),
        };
    }

    private static StarRecord ResolveShowcasePrimaryStar(SolarSystemGenerationTables tables)
    {
        var luminosity = tables.StarLuminositySolarUnits.TryGetValue(ShowcaseStarType, out var value)
            ? value
            : 1.0;
        return new StarRecord(ShowcaseStarType, luminosity);
    }

    private static List<double> BuildLogSpacedSlots(
        double innerFloorAu,
        double outerCapAu,
        int planetCount,
        double minSeparationAu)
    {
        if (planetCount == 1)
            return [Math.Sqrt(innerFloorAu * outerCapAu)];

        var minimumSpanAu = innerFloorAu + ((planetCount - 1) * minSeparationAu);
        var effectiveOuterAu = Math.Max(outerCapAu, minimumSpanAu);
        var slots = new List<double>(planetCount);
        var logInner = Math.Log10(innerFloorAu);
        var logOuter = Math.Log10(Math.Max(innerFloorAu + 0.01, effectiveOuterAu));
        for (var i = 0; i < planetCount; i++)
        {
            var t = i / (double)(planetCount - 1);
            slots.Add(Math.Pow(10, logInner + ((logOuter - logInner) * t)));
        }

        return slots;
    }

    private static string AssignPlanetTypeHint(double orbitDistanceAu, int orbitIndex, OrbitZoneBounds bounds)
    {
        if (orbitDistanceAu < bounds.InnerAu)
            return "Hot";

        if (orbitDistanceAu <= bounds.OuterAu)
            return orbitIndex % 2 == 0 ? "PotentiallyHabitable" : "Rocky";

        if (orbitDistanceAu < bounds.FrostLineAu)
            return "Rocky";

        return "Icy";
    }

    private static double ComputeRotationHours(
        double radiusKm,
        double orbitDistanceAu,
        double luminositySolarUnits,
        double orbitalPeriodDays,
        string orbitZone,
        int planetSeed,
        SolarSystemGenerationTables tables)
    {
        var orbitalPeriodHours = orbitalPeriodDays * 24d;
        var tidalLockScore = (radiusKm / 6371d) * Math.Pow(1d / Math.Max(orbitDistanceAu, 0.01d), 6d) * Math.Sqrt(luminositySolarUnits);
        if (tidalLockScore > 1.0)
            return orbitalPeriodHours;

        var spinRatio = DeterministicRng.Uniform(
            tables.RotationSpinRatioRange.Min,
            tables.RotationSpinRatioRange.Max,
            SeedDerivation.DeriveSubSeed(planetSeed, "spin-ratio"));
        spinRatio *= orbitZone switch
        {
            "Inner" => 1.2,
            "Frozen" => 0.8,
            _ => 1.0,
        };

        return Math.Clamp(
            spinRatio * orbitalPeriodHours,
            tables.RotationHoursRange.Min,
            tables.RotationHoursRange.Max);
    }

    private static double ComputePlanetVolatileBias(
        StarSystemRecord system,
        string orbitZone,
        string planetTypeHint,
        SolarSystemGenerationTables tables)
    {
        var value = system.ResourceBias - 0.5
            + ResolveModifier(orbitZone, tables.OrbitZoneVolatileModifiers)
            + ResolveModifier(planetTypeHint, tables.PlanetTypeHintVolatileModifiers);
        return ClampBias(value);
    }

    private static double ComputePlanetCarbonBias(
        StarSystemRecord system,
        string orbitZone,
        string planetTypeHint,
        SolarSystemGenerationTables tables)
    {
        var value = system.ResourceBias - 0.5
            + ResolveModifier(orbitZone, tables.OrbitZoneCarbonModifiers)
            + ResolveModifier(planetTypeHint, tables.PlanetTypeHintCarbonModifiers);
        return ClampBias(value);
    }

    private static double ComputePlanetSulphurBias(
        StarSystemRecord system,
        string orbitZone,
        string planetTypeHint,
        SolarSystemGenerationTables tables)
    {
        var value = system.ResourceBias - 0.5
            + ResolveModifier(orbitZone, tables.OrbitZoneSulphurModifiers)
            + ResolveModifier(planetTypeHint, tables.PlanetTypeHintSulphurModifiers);
        return ClampBias(value);
    }

    private static string ResolveSizeClassHint(double radiusKm) =>
        radiusKm switch
        {
            < 1500 => "Tiny",
            < 4000 => "Small",
            < 8000 => "Medium",
            < 12000 => "Large",
            _ => "Giant",
        };

    private static double ResolveModifier(string key, IReadOnlyDictionary<string, double> modifiers) =>
        modifiers.TryGetValue(key, out var modifier) ? modifier : 0d;

    private static double ClampBias(double value) => Math.Clamp(value, -0.25, 0.25);
}
