namespace MineIT.WorldGeneration.Terrain.Hydrology.Inland;

public readonly record struct InlandHydrologySample(
    HydroCell Cell,
    double WaterDepthMeters,
    SurfaceWaterBodyId WaterBodyId = default)
{
    public static InlandHydrologySample None { get; } = new(HydroCell.Empty, 0d, SurfaceWaterBodyId.None);

    public bool HasStandingLake => Cell.IsLake && WaterDepthMeters > 0d && !WaterBodyId.IsNone;
}
