namespace MineIT.WorldGeneration.Terrain.Decoration.Forest;


public sealed record ForestTreeTuning
{
    public const double TargetCellsPerChunkEdge = 42d;

    public const double MinCellSizeMeters = 18d;

    public const double MaxCellSizeMeters = 72d;

    public double CellSizeMeters { get; init; } = 18d;

    /// <summary>
    /// Inset from chunk UV bounds when testing whether a cell center may place trees.
    /// Also used as the minimum inset from cell edges for uniform in-cell positions.
    /// </summary>
    public double JitterMeters { get; init; } = 5d;

    public double MinForestStrength { get; init; } = 0.45d;

    public double MaxOccupancy { get; init; } = 0.60d;

    /// <summary>
    /// When false, a cell that passes forest gates always places (subject to MaxOccupancy only).
    /// Used for Verdant World max-density testing.
    /// </summary>
    public bool UseStrengthScaledOccupancy { get; init; } = true;

    public bool EnableMacroClearings { get; init; } = true;

    /// <summary>
    /// Fraction of forest cells skipped to create occasional clearings at the current cell scale.
    /// </summary>
    public double MacroClearingThreshold { get; init; } = 0.22d;

    public double MaxForestSlope { get; init; } = 0.35d;

    public static ForestTreeTuning Default { get; } = new();

    public static ForestTreeTuning ResolveForChunk(CubeSphereChunkAddressing chunkAddressing)
    {
        var halfEdge = SurfaceFeatureLocalCoordinatesConverter.GetFaceHalfEdgeMeters(chunkAddressing.PlanetRadiusMeters);
        var chunkWidthMeters = (2d / chunkAddressing.TilesPerFaceEdge) * halfEdge;
        var cellSize = Math.Clamp(
            chunkWidthMeters / TargetCellsPerChunkEdge,
            MinCellSizeMeters,
            MaxCellSizeMeters);
        return Default with { CellSizeMeters = cellSize };
    }

    public static ForestTreeTuning ResolveForPlanet(PlanetDefinition planet, CubeSphereChunkAddressing chunkAddressing)
    {
        var tuning = ResolveForChunk(chunkAddressing);
        if (PlanetTypeGameplayMapping.ResolveBranch(planet.PlanetType) != PlanetGameplayBranch.HabitableTemperate)
            return tuning;

        return tuning with
        {
            MaxOccupancy = 1d,
            UseStrengthScaledOccupancy = true,
        };
    }

    /// <summary>
    /// Resolves tuning from planet type only, using default cell size.
    /// Suitable for scan-time density estimation where chunk addressing is unavailable.
    /// </summary>
    public static ForestTreeTuning ResolveForPlanet(PlanetDefinition planet)
    {
        if (PlanetTypeGameplayMapping.ResolveBranch(planet.PlanetType) != PlanetGameplayBranch.HabitableTemperate)
            return Default;

        return Default with
        {
            MaxOccupancy = 1d,
            UseStrengthScaledOccupancy = true,
        };
    }
}
