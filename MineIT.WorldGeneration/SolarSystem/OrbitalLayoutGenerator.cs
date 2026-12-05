using MineIT.WorldGeneration.Content;
using MineIT.WorldGeneration.Generation.Tables;
using MineIT.WorldGeneration.Seeds;

namespace MineIT.WorldGeneration.SolarSystem;

public sealed record OrbitalLayoutInput(
    int StarSystemSeed,
    string StarSystemId,
    string StarSystemName,
    string StarSystemNameStem,
    string StarSystemType,
    int PlanetCount,
    double LuminositySolarUnits,
    OrbitZoneBounds OrbitBounds,
    double SystemVolatileBias,
    double SystemCarbonBias,
    double SystemSulphurBias,
    bool ForceHabitableSlot,
    GenerationContentCatalog Catalog);

public static class OrbitalLayoutGenerator
{
    private const string RockyBodyKind = "RockyPlanet";
    private const double DefaultInnerFloorScale = 0.45;
    private const double DefaultOuterCapScale = 1.8;
    private const double MinInnerGapAu = 0.3;
    private const double MinOuterGapAu = 1.0;
    private const double MinPlanetSeparationAu = 0.05;

    public static IReadOnlyList<PlanetHeaderRecord> GeneratePlanets(OrbitalLayoutInput input)
    {
        if (input.PlanetCount <= 0)
            return [];

        var tables = input.Catalog.SolarSystem;
        var innerFloorScale = ResolveScale(input.StarSystemType, tables.InnerFloorScaleBySystemType, DefaultInnerFloorScale);
        var outerCapScale = ResolveScale(input.StarSystemType, tables.OuterCapScaleBySystemType, DefaultOuterCapScale);
        var innerFloorAu = Math.Max(0.05, input.OrbitBounds.InnerAu * innerFloorScale);
        var outerCapAu = Math.Min(
            tables.OuterOrbitCapAu,
            Math.Max(input.OrbitBounds.FrostLineAu * 1.5, input.OrbitBounds.OuterAu * outerCapScale));

        var slots = BuildLogSpacedSlots(innerFloorAu, outerCapAu, input.PlanetCount);
        if (input.ForceHabitableSlot && input.OrbitBounds.OuterAu > input.OrbitBounds.InnerAu)
            ForceAtLeastOneHabitableSlot(slots, input.OrbitBounds, input.StarSystemSeed);

        var useHighEccentricity = tables.HighEccentricitySystemTypes.Any(type =>
            string.Equals(type, input.StarSystemType, StringComparison.OrdinalIgnoreCase));
        var eccentricityRange = useHighEccentricity
            ? tables.HighEccentricityRange
            : tables.DefaultEccentricityRange;

        var planets = new List<PlanetHeaderRecord>(input.PlanetCount);
        for (var orbitIndex = 0; orbitIndex < input.PlanetCount; orbitIndex++)
        {
            var orbitDistanceAu = slots[orbitIndex];
            var orbitSeed = SeedDerivation.DeriveSubSeed(input.StarSystemSeed, $"orbit-{orbitIndex}");
            var planetSeed = SeedDerivation.DerivePlanetSeed(input.StarSystemSeed, orbitIndex);
            var orbitZone = OrbitZone.Classify(orbitDistanceAu, input.OrbitBounds);
            var planetTypeHint = AssignPlanetTypeHint(orbitDistanceAu, orbitIndex, input.OrbitBounds);
            var radiusRange = ResolveRadiusRange(planetTypeHint, tables.RadiusKmRangesByPlanetTypeHint);
            var radiusKm = DeterministicRng.Uniform(
                radiusRange.Min,
                radiusRange.Max,
                SeedDerivation.DeriveSubSeed(planetSeed, "radius"));
            var eccentricity = DeterministicRng.Uniform(
                eccentricityRange.Min,
                eccentricityRange.Max,
                SeedDerivation.DeriveSubSeed(orbitSeed, "eccentricity"));
            var orbitalPhaseRadians = DeterministicRng.Uniform(
                0,
                Math.PI * 2d,
                SeedDerivation.DeriveSubSeed(orbitSeed, "orbital-phase"));
            var staticMapAngleDegrees = DeterministicRng.Uniform(
                0,
                360,
                SeedDerivation.DeriveSubSeed(orbitSeed, "static-map-angle"));
            var orbitalPeriodDays = OrbitZone.OrbitalPeriodDays(orbitDistanceAu, input.LuminositySolarUnits);
            var perihelionAu = orbitDistanceAu * (1d - eccentricity);
            var aphelionAu = orbitDistanceAu * (1d + eccentricity);
            var rotationHours = ComputeRotationHours(
                radiusKm,
                orbitDistanceAu,
                input.LuminositySolarUnits,
                orbitalPeriodDays,
                orbitZone,
                planetSeed,
                tables);

            planets.Add(new PlanetHeaderRecord(
                PlanetId: $"{input.StarSystemId}-planet-{orbitIndex}",
                DisplayName: StarSystemPlanetNameGenerator.FormatPlanetDisplayName(input.StarSystemNameStem, orbitIndex),
                PlanetSeed: planetSeed,
                OrbitIndex: orbitIndex,
                OrbitDistanceAU: orbitDistanceAu,
                Eccentricity: eccentricity,
                OrbitZone: orbitZone,
                PlanetTypeHint: planetTypeHint,
                BodyKind: RockyBodyKind,
                RadiusKm: radiusKm,
                RotationHours: rotationHours,
                PlanetVolatileBias: ComputePlanetVolatileBias(
                    input.SystemVolatileBias,
                    orbitZone,
                    planetTypeHint,
                    tables),
                PlanetCarbonBias: ComputePlanetCarbonBias(
                    input.SystemCarbonBias,
                    orbitZone,
                    planetTypeHint,
                    tables),
                PlanetSulphurBias: ComputePlanetSulphurBias(
                    input.SystemSulphurBias,
                    orbitZone,
                    planetTypeHint,
                    tables),
                SizeClassHint: ResolveSizeClassHint(radiusKm),
                OrbitalPhaseRadians: orbitalPhaseRadians,
                StaticMapAngleDegrees: staticMapAngleDegrees,
                OrbitalPeriodDays: orbitalPeriodDays,
                PerihelionAU: perihelionAu,
                AphelionAU: aphelionAu,
                AxialTiltDegrees: 0));
        }

        EnforceMinimumSeparation(planets);
        return planets;
    }

    public static IReadOnlyList<AsteroidBeltRecord> GenerateAsteroidBelts(
        int starSystemSeed,
        OrbitZoneBounds orbitBounds,
        IReadOnlyList<PlanetHeaderRecord> planets,
        SolarSystemGenerationTables tables)
    {
        var beltCountOutcome = DeterministicRng.WeightedPickOutcome(
            tables.AsteroidBeltCountWeights,
            SeedDerivation.DeriveSubSeed(starSystemSeed, "asteroid-belt-count"));
        var beltCount = int.Parse(beltCountOutcome);
        if (beltCount <= 0)
            return [];

        var belts = new List<AsteroidBeltRecord>(beltCount);
        var frostInner = orbitBounds.FrostLineAu * 0.9;
        var frostOuter = orbitBounds.FrostLineAu * 1.4;

        for (var beltIndex = 0; beltIndex < beltCount; beltIndex++)
        {
            var inner = beltIndex == 0
                ? Math.Max(0.5, orbitBounds.InnerAu * 1.2)
                : frostInner;
            var outer = beltIndex == 0
                ? Math.Max(inner + 0.2, orbitBounds.InnerAu * 2.0)
                : frostOuter;
            belts.Add(new AsteroidBeltRecord(beltIndex, inner, outer));
        }

        return belts;
    }

    private static List<double> BuildLogSpacedSlots(double innerFloorAu, double outerCapAu, int planetCount)
    {
        if (planetCount == 1)
            return [Math.Sqrt(innerFloorAu * outerCapAu)];

        var slots = new List<double>(planetCount);
        var logInner = Math.Log10(innerFloorAu);
        var logOuter = Math.Log10(Math.Max(innerFloorAu + 0.01, outerCapAu));
        for (var i = 0; i < planetCount; i++)
        {
            var t = planetCount == 1 ? 0.5 : i / (double)(planetCount - 1);
            slots.Add(Math.Pow(10, logInner + ((logOuter - logInner) * t)));
        }

        return slots;
    }

    private static void ForceAtLeastOneHabitableSlot(
        IList<double> slots,
        OrbitZoneBounds bounds,
        int starSystemSeed)
    {
        if (slots.Any(slot => OrbitZone.Classify(slot, bounds) == "Habitable"))
            return;

        var targetAu = Math.Sqrt(bounds.InnerAu * bounds.OuterAu);
        var replaceIndex = (int)Math.Floor(
            DeterministicRng.HashToUnitInterval(
                SeedDerivation.DeriveSubSeed(starSystemSeed, "habitable-slot-index")) * slots.Count);
        replaceIndex = Math.Min(replaceIndex, slots.Count - 1);
        slots[replaceIndex] = targetAu;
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

    private static RollRange ResolveRadiusRange(
        string planetTypeHint,
        IReadOnlyDictionary<string, RollRange> rangesByHint)
    {
        if (rangesByHint.TryGetValue(planetTypeHint, out var range))
            return range;

        return rangesByHint.TryGetValue("Unknown", out var fallback)
            ? fallback
            : new RollRange(500, 12000);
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
        double systemVolatileBias,
        string orbitZone,
        string planetTypeHint,
        SolarSystemGenerationTables tables)
    {
        var value = systemVolatileBias
            + ResolveModifier(orbitZone, tables.OrbitZoneVolatileModifiers)
            + ResolveModifier(planetTypeHint, tables.PlanetTypeHintVolatileModifiers);
        return ClampBias(value);
    }

    private static double ComputePlanetCarbonBias(
        double systemCarbonBias,
        string orbitZone,
        string planetTypeHint,
        SolarSystemGenerationTables tables)
    {
        var value = systemCarbonBias
            + ResolveModifier(orbitZone, tables.OrbitZoneCarbonModifiers)
            + ResolveModifier(planetTypeHint, tables.PlanetTypeHintCarbonModifiers);
        return ClampBias(value);
    }

    private static double ComputePlanetSulphurBias(
        double systemSulphurBias,
        string orbitZone,
        string planetTypeHint,
        SolarSystemGenerationTables tables)
    {
        var value = systemSulphurBias
            + ResolveModifier(orbitZone, tables.OrbitZoneSulphurModifiers)
            + ResolveModifier(planetTypeHint, tables.PlanetTypeHintSulphurModifiers);
        return ClampBias(value);
    }

    private static void EnforceMinimumSeparation(List<PlanetHeaderRecord> planets)
    {
        for (var i = 1; i < planets.Count; i++)
        {
            var previous = planets[i - 1];
            var current = planets[i];
            if (current.OrbitDistanceAU - previous.OrbitDistanceAU >= MinPlanetSeparationAu)
                continue;

            var adjusted = previous.OrbitDistanceAU + MinPlanetSeparationAu;
            planets[i] = current with { OrbitDistanceAU = adjusted };
        }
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

    private static double ResolveScale(
        string key,
        IReadOnlyDictionary<string, double> scales,
        double fallback) =>
        scales.TryGetValue(key, out var scale) ? scale : fallback;

    private static double ResolveModifier(string key, IReadOnlyDictionary<string, double> modifiers) =>
        modifiers.TryGetValue(key, out var modifier) ? modifier : 0d;

    private static double ClampBias(double value) => Math.Clamp(value, -0.25, 0.25);
}
