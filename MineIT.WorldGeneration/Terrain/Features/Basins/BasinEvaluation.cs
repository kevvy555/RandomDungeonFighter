namespace MineIT.WorldGeneration.Terrain.Features.Basins;

public readonly record struct BasinEvaluation(
    double DepressionMeters,
    double RimMeters,
    double Strength,
    bool InDepression,
    bool InRim,
    bool InShelf,
    double EffectiveDistance01,
    double DepressionMask)
{
    public static BasinEvaluation Empty => new(0d, 0d, 0d, false, false, false, 1d, 0d);
}
