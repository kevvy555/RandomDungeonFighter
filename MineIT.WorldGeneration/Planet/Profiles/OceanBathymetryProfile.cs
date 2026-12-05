namespace MineIT.WorldGeneration.Planet.Profiles;

public sealed record OceanBathymetryProfile(
    OceanDepthClass DepthClass,
    SeafloorBaseType SeafloorBaseType,
    double OceanMaxRockyDepthMeters,
    double ContinentalShelfWidthMeters,
    double ContinentalShelfMaxDepthMeters,
    double ContinentalSlopeDepthMeters,
    double AbyssalPlainBaselineDepthMeters,
    double AbyssalNoiseWavelengthMeters,
    double RidgeReliefMeters,
    double TrenchMaxExtraDepthMeters,
    double NearshoreSandPlainWidthMeters)
{
    public static OceanBathymetryProfile DefaultGameplay { get; } = new(
        DepthClass: OceanDepthClass.NormalOcean,
        SeafloorBaseType: SeafloorBaseType.SedimentCoveredRock,
        OceanMaxRockyDepthMeters: TerrainTuning.OceanBathymetryAmplitudeMeters,
        ContinentalShelfWidthMeters: 200_000d,
        ContinentalShelfMaxDepthMeters: 200d,
        ContinentalSlopeDepthMeters: 2_000d,
        AbyssalPlainBaselineDepthMeters: 4_000d,
        AbyssalNoiseWavelengthMeters: TerrainTuning.OceanBathymetryWavelengthMeters,
        RidgeReliefMeters: 1_200d,
        TrenchMaxExtraDepthMeters: 3_000d,
        NearshoreSandPlainWidthMeters: 20_000d);
}
