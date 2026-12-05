namespace MineIT.WorldGeneration.Terrain.Hydrology.Inland;

/// <summary>
/// Resolves standing-water membership from the one hydrology cell containing a query point.
/// </summary>
internal static class AuthoritativeHydroFootprint
{
    public static bool TryGetLakeCell(
        double localXMeters,
        double localZMeters,
        double gridOriginXMeters,
        double gridOriginZMeters,
        double cellSizeMeters,
        int stride,
        HydroCell[] cells,
        SurfaceWaterBodyId[] waterBodyIds,
        out int x,
        out int z,
        out HydroCell lake,
        out SurfaceWaterBodyId waterBodyId)
    {
        ArgumentNullException.ThrowIfNull(cells);
        ArgumentNullException.ThrowIfNull(waterBodyIds);
        if (!double.IsFinite(cellSizeMeters) || cellSizeMeters <= 0d)
            throw new ArgumentOutOfRangeException(nameof(cellSizeMeters));
        if (stride <= 0 || cells.Length != checked(stride * stride) || waterBodyIds.Length != cells.Length)
            throw new ArgumentException("Hydrology footprint arrays must match stride squared.");

        x = (int)Math.Floor((localXMeters - gridOriginXMeters) / cellSizeMeters);
        z = (int)Math.Floor((localZMeters - gridOriginZMeters) / cellSizeMeters);
        lake = HydroCell.Empty;
        waterBodyId = SurfaceWaterBodyId.None;

        if (x < 0 || z < 0 || x >= stride || z >= stride)
            return false;

        var index = (z * stride) + x;
        var candidate = cells[index];
        if (!candidate.IsLake)
            return false;

        var candidateId = waterBodyIds[index];
        if (candidateId.IsNone)
            throw new InvalidOperationException("An authoritative lake cell must have a water-body identity.");

        lake = candidate;
        waterBodyId = candidateId;
        return true;
    }
}
