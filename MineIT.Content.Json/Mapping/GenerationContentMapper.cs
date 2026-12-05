using MineIT.Content.Json.Dtos;
using MineIT.WorldGeneration.Content;
using MineIT.WorldGeneration.Generation.Tables;

namespace MineIT.Content.Json.Mapping;

internal static class GenerationContentMapper
{
    internal sealed class AggregatedGenerationContentDto
    {
        public string ContentVersion { get; init; } = "0.0.0";

        public GenerationUniverseTablesFileDto Universe { get; init; } = new();

        public GenerationGalaxyTablesFileDto Galaxy { get; init; } = new();

        public GenerationSolarSystemTablesFileDto SolarSystem { get; init; } = new();

        public GenerationPlanetRollTablesFileDto PlanetRolls { get; init; } = new();

        public GenerationPlanetTypeCentroidsFileDto PlanetTypeCentroids { get; init; } = new();

        public GenerationElevationTablesFileDto Elevation { get; init; } = new();

        public GenerationSurfaceEnumsFileDto SurfaceEnums { get; init; } = new();
    }

    public static GenerationContentCatalog Map(
        AggregatedGenerationContentDto manifest,
        List<GenerationContentValidationIssue> issues)
    {
        return new GenerationContentCatalog
        {
            ContentVersion = manifest.ContentVersion,
            Universe = MapUniverse(manifest.Universe, issues),
            Galaxy = MapGalaxy(manifest.Galaxy, issues),
            SolarSystem = MapSolarSystem(manifest.SolarSystem, issues),
            PlanetRolls = MapPlanetRolls(manifest.PlanetRolls),
            PlanetTypeCentroids = MapCentroids(manifest.PlanetTypeCentroids),
            Elevation = MapElevation(manifest.Elevation, issues),
            SurfaceEnums = MapSurfaceEnums(manifest.SurfaceEnums),
        };
    }

    private static UniverseGenerationTables MapUniverse(
        GenerationUniverseTablesFileDto dto,
        List<GenerationContentValidationIssue> issues)
    {
        ValidateWeightTable(dto.AgeRangeWeights, "universe-tables.json ageRangeWeights", issues);
        ValidateWeightTable(dto.SizeClassWeights, "universe-tables.json sizeClassWeights", issues);

        return new UniverseGenerationTables
        {
            UniverseNamePrefixes = dto.UniverseNamePrefixes,
            UniverseNameMiddles = dto.UniverseNameMiddles,
            UniverseNameSuffixes = dto.UniverseNameSuffixes,
            AgeRangeWeights = new WeightTable(dto.AgeRangeWeights),
            SizeClassWeights = new WeightTable(dto.SizeClassWeights),
            AgeBandRangesGa = MapRanges(dto.AgeBandRangesGa),
            SizeClassVolatilityModifiers = dto.SizeClassVolatilityModifiers,
            AgeVolatileModifiers = dto.AgeVolatileModifiers,
            AgeChemistryModifiers = dto.AgeChemistryModifiers,
            VolatilityBaseRange = MapRange(dto.VolatilityBaseRange),
            GalaxyCountBiasRange = MapRange(dto.GalaxyCountBiasRange),
            GalaxyGroupCountRanges = MapRanges(dto.GalaxyGroupCountRanges),
        };
    }

    private static GalaxyGenerationTables MapGalaxy(
        GenerationGalaxyTablesFileDto dto,
        List<GenerationContentValidationIssue> issues)
    {
        ValidateWeightTable(dto.GalaxyTypeWeights, "galaxy-tables.json galaxyTypeWeights", issues);
        ValidateWeightTable(dto.SectorGalaxyCountWeights, "galaxy-tables.json sectorGalaxyCountWeights", issues);
        ValidateWeightTable(dto.AgeBandWeights, "galaxy-tables.json ageBandWeights", issues);

        return new GalaxyGenerationTables
        {
            GalaxyNamePrefixes = dto.GalaxyNamePrefixes,
            GalaxyNameCores = dto.GalaxyNameCores,
            GalaxyNameSuffixes = dto.GalaxyNameSuffixes,
            GalaxyTypeWeights = new WeightTable(dto.GalaxyTypeWeights),
            SectorGalaxyCountWeights = new WeightTable(dto.SectorGalaxyCountWeights),
            AgeBandWeights = new WeightTable(dto.AgeBandWeights),
            TypeDiameterLightYearsRanges = MapRanges(dto.TypeDiameterLightYearsRanges),
            SectorGalaxyCountBySizeClass = dto.SectorGalaxyCountBySizeClass.ToDictionary(
                pair => pair.Key,
                pair => new WeightTable(pair.Value),
                StringComparer.OrdinalIgnoreCase),
            SectorCountRange = MapRange(dto.SectorCountRange),
            HabitabilityBiasRange = MapRange(dto.HabitabilityBiasRange),
            RichnessBlendFactor = dto.RichnessBlendFactor,
        };
    }

    private static SolarSystemGenerationTables MapSolarSystem(
        GenerationSolarSystemTablesFileDto dto,
        List<GenerationContentValidationIssue> issues)
    {
        ValidateWeightTable(dto.SystemAgeBandWeights, "solar-system-tables.json systemAgeBandWeights", issues);
        ValidateWeightTable(dto.StarSystemTypeWeights, "solar-system-tables.json starSystemTypeWeights", issues);
        ValidateWeightTable(dto.SystemCountWeights, "solar-system-tables.json systemCountWeights", issues);
        ValidateWeightTable(dto.ResourceBiasWeights, "solar-system-tables.json resourceBiasWeights", issues);
        ValidateWeightTable(dto.AsteroidBeltCountWeights, "solar-system-tables.json asteroidBeltCountWeights", issues);

        return new SolarSystemGenerationTables
        {
            SystemNamePrefixes = dto.SystemNamePrefixes,
            SystemNameMiddles = dto.SystemNameMiddles,
            SystemNameSuffixes = dto.SystemNameSuffixes,
            StarCount = dto.StarCount,
            SystemAgeBandWeights = new WeightTable(dto.SystemAgeBandWeights),
            GalaxyAgeBandSystemAgeBias = dto.GalaxyAgeBandSystemAgeBias.ToDictionary(
                pair => pair.Key,
                pair => (IReadOnlyDictionary<string, double>)pair.Value,
                StringComparer.OrdinalIgnoreCase),
            StarSystemTypeWeights = new WeightTable(dto.StarSystemTypeWeights),
            GalaxyAgeBandSystemTypeModifiers = dto.GalaxyAgeBandSystemTypeModifiers.ToDictionary(
                pair => pair.Key,
                pair => (IReadOnlyDictionary<string, double>)pair.Value,
                StringComparer.OrdinalIgnoreCase),
            StarSystemTypePlanetCountRanges = MapRanges(dto.StarSystemTypePlanetCountRanges),
            SystemCountWeights = new WeightTable(dto.SystemCountWeights),
            ResourceBiasWeights = new WeightTable(dto.ResourceBiasWeights),
            ResourceBiasNormByOutcome = dto.ResourceBiasNormByOutcome,
            PrimaryStarTypeWeightsByGalaxyAgeBand = dto.PrimaryStarTypeWeightsByGalaxyAgeBand.ToDictionary(
                pair => pair.Key,
                pair => new WeightTable(pair.Value),
                StringComparer.OrdinalIgnoreCase),
            UniverseAgeRangeStarModifiers = dto.UniverseAgeRangeStarModifiers.ToDictionary(
                pair => pair.Key,
                pair => (IReadOnlyDictionary<string, double>)pair.Value,
                StringComparer.OrdinalIgnoreCase),
            StarSystemTypeStarModifiers = dto.StarSystemTypeStarModifiers.ToDictionary(
                pair => pair.Key,
                pair => (IReadOnlyDictionary<string, double>)pair.Value,
                StringComparer.OrdinalIgnoreCase),
            StarLuminositySolarUnits = dto.StarLuminositySolarUnits,
            StarSystemTypeVolatileModifiers = dto.StarSystemTypeVolatileModifiers,
            StarSystemTypeCarbonModifiers = dto.StarSystemTypeCarbonModifiers,
            StarSystemTypeSulphurModifiers = dto.StarSystemTypeSulphurModifiers,
            OrbitZoneVolatileModifiers = dto.OrbitZoneVolatileModifiers,
            OrbitZoneCarbonModifiers = dto.OrbitZoneCarbonModifiers,
            OrbitZoneSulphurModifiers = dto.OrbitZoneSulphurModifiers,
            PlanetTypeHintVolatileModifiers = dto.PlanetTypeHintVolatileModifiers,
            PlanetTypeHintCarbonModifiers = dto.PlanetTypeHintCarbonModifiers,
            PlanetTypeHintSulphurModifiers = dto.PlanetTypeHintSulphurModifiers,
            RadiusKmRangesByPlanetTypeHint = MapRanges(dto.RadiusKmRangesByPlanetTypeHint),
            InnerFloorScaleBySystemType = dto.InnerFloorScaleBySystemType,
            OuterCapScaleBySystemType = dto.OuterCapScaleBySystemType,
            AsteroidBeltCountWeights = new WeightTable(dto.AsteroidBeltCountWeights),
            DefaultEccentricityRange = MapRange(dto.DefaultEccentricityRange),
            HighEccentricityRange = MapRange(dto.HighEccentricityRange),
            HighEccentricitySystemTypes = dto.HighEccentricitySystemTypes,
            RotationSpinRatioRange = MapRange(dto.RotationSpinRatioRange),
            RotationHoursRange = MapRange(dto.RotationHoursRange),
            AsteroidBeltChance = dto.AsteroidBeltChance,
            OuterOrbitCapAu = dto.OuterOrbitCapAu,
            HabitableRichWeightBase = dto.HabitableRichWeightBase,
            AllowedBodyKinds = dto.AllowedBodyKinds,
        };
    }

    private static PlanetRollTables MapPlanetRolls(GenerationPlanetRollTablesFileDto dto) =>
        new()
        {
            ConstrainedBranches = dto.ConstrainedBranches
                .Select(entry => new PlanetConstrainedBranchEntry(
                    entry.Property,
                    entry.Condition,
                    MapRange(entry.Range),
                    entry.SkewSource,
                    entry.SkewScale))
                .ToList(),
            ConstrainedRolls = dto.ConstrainedRolls
                .Select(entry => new PlanetConstrainedRollTableEntry(
                    entry.Property,
                    entry.Condition,
                    new WeightTable(entry.Weights)))
                .ToList(),
            RandomRolls = dto.RandomRolls
                .Select(entry => new PlanetRandomRollTableEntry(entry.Property, MapRange(entry.Range)))
                .ToList(),
        };

    private static PlanetTypeCentroids MapCentroids(GenerationPlanetTypeCentroidsFileDto dto) =>
        new()
        {
            CentroidsByPlanetType = dto.Centroids.ToDictionary(
                pair => pair.Key,
                pair => (IReadOnlyDictionary<string, double>)pair.Value,
                StringComparer.OrdinalIgnoreCase),
        };

    private static ElevationGenerationTables MapElevation(
        GenerationElevationTablesFileDto dto,
        List<GenerationContentValidationIssue> issues)
    {
        ValidateWeightTable(dto.BoundaryTypeWeights, "elevation-tables.json boundaryTypeWeights", issues);
        return new ElevationGenerationTables
        {
            BoundaryTypeWeights = new WeightTable(dto.BoundaryTypeWeights),
        };
    }

    private static SurfaceEnumMetadata MapSurfaceEnums(GenerationSurfaceEnumsFileDto dto) =>
        new()
        {
            Landforms = dto.Landforms.Select(row => new SurfaceEnumRow(row.Id, row.DisplayName, row.Notes)).ToList(),
            Biomes = dto.Biomes.Select(row => new SurfaceEnumRow(row.Id, row.DisplayName, row.Notes)).ToList(),
        };

    private static IReadOnlyDictionary<string, RollRange> MapRanges(
        IReadOnlyDictionary<string, GenerationRangeDto> ranges) =>
        ranges.ToDictionary(pair => pair.Key, pair => MapRange(pair.Value));

    private static RollRange MapRange(GenerationRangeDto range) => new(range.Min, range.Max);

    private static void ValidateWeightTable(
        IReadOnlyDictionary<string, int> weights,
        string path,
        List<GenerationContentValidationIssue> issues)
    {
        if (weights.Count == 0)
        {
            issues.Add(new GenerationContentValidationIssue(
                GenerationContentValidationSeverity.Error,
                "Weight table must contain at least one entry.",
                path));
            return;
        }

        if (weights.Values.Sum() <= 0)
        {
            issues.Add(new GenerationContentValidationIssue(
                GenerationContentValidationSeverity.Error,
                "Weight table total must be positive.",
                path));
        }
    }
}
