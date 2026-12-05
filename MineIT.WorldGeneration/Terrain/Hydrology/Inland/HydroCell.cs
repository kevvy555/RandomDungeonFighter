namespace MineIT.WorldGeneration.Terrain.Hydrology.Inland;

/// <summary>
/// One cell in a regional inland hydrology tile. River fields are reserved for P1.
/// </summary>
public readonly record struct HydroCell(
    double ElevationMeters,
    double Rainfall01,
    double Evaporation01,
    int FlowTargetIndex,
    double FlowAccumulation,
    bool IsOcean,
    bool IsSink,
    bool IsLake,
    double WaterLevelMeters,
    int LakeId,
    double EquivalentMajorRadiusMeters,
    bool HasOutflow,
    int SpillCellIndex,
    bool IsRiver,
    int RiverId,
    double RiverWidthMeters,
    double RiverDepthMeters)
{
    public static HydroCell Empty { get; } = new(
        ElevationMeters: 0d,
        Rainfall01: 0d,
        Evaporation01: 0d,
        FlowTargetIndex: -1,
        FlowAccumulation: 0d,
        IsOcean: false,
        IsSink: false,
        IsLake: false,
        WaterLevelMeters: 0d,
        LakeId: 0,
        EquivalentMajorRadiusMeters: 0d,
        HasOutflow: false,
        SpillCellIndex: -1,
        IsRiver: false,
        RiverId: 0,
        RiverWidthMeters: 0d,
        RiverDepthMeters: 0d);
}
