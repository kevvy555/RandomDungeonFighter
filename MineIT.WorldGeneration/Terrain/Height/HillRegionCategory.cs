namespace MineIT.WorldGeneration.Terrain.Height;

/// <summary>
/// Diagnostic regional hill-gain category for debug / planet-overview maps.
/// Not a gameplay landform; derived from <see cref="HillRegionGainEvaluation"/> only.
/// </summary>
public enum HillRegionCategory
{
    Unknown = 0,
    Excluded,
    Neutral,
    Subdued,
    Baseline,
    Elevated,
    HillCountry,
}
