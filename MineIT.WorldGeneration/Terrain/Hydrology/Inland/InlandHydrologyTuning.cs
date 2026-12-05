namespace MineIT.WorldGeneration.Terrain.Hydrology.Inland;

internal static class InlandHydrologyTuning
{
    /// <summary>
    /// Hydro solve resolution. Smaller values refine lake footprints; cost scales approximately
    /// with the inverse square of cell size. Rendering interpolates only between authoritative
    /// wet and dry samples and does not expand this footprint.
    /// </summary>
    public const double CellSizeMeters = 250d;
    public const double RegionSizeMeters = 16_000d;

    /// <summary>
    /// Analysis overlap around each region. Full guarded boundary continuity remains M4 work.
    /// </summary>
    public const int HaloCells = 5;

    public const double RunoffEvaporationScale = 0.5d;
    public const double MinLakeCatchmentAccumulation = 8d;
    public const double MinLakeDepressionMeters = 2d;
    public const double MinLakeAreaCells = 3d;
    public const double SpillFillEpsilonMeters = 0.25d;
    public const double EvaporationLossPerCell = 0.35d;
}
