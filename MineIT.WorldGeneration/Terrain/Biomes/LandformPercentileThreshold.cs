namespace MineIT.WorldGeneration.Terrain.Biomes;

/// <summary>
/// Stage 1.6 percentile cut that avoids expanding a tied score band into a severe over-count,
/// while still allowing modest over-count when the keep/exclude cut falls inside a narrow tie.
/// </summary>
internal static class LandformPercentileThreshold
{
    private const double Epsilon = 1e-6d;

    /// <summary>
    /// Maximum admitted/keepCount ratio before a tied cut is raised (prefer under-count).
    /// </summary>
    public const double MaxTieOvershootFactor = 2.5d;

    /// <summary>
    /// Resolves a threshold for <c>score &gt;= threshold</c> classification from scores sorted descending.
    /// </summary>
    public static double Resolve(IReadOnlyList<double> scoresDescending, int keepCount)
    {
        ArgumentNullException.ThrowIfNull(scoresDescending);
        if (scoresDescending.Count == 0)
            throw new ArgumentException("Score list must not be empty.", nameof(scoresDescending));

        var clampedKeep = Math.Clamp(keepCount, 1, scoresDescending.Count);
        if (clampedKeep >= scoresDescending.Count)
            return scoresDescending[^1];

        var keptScore = scoresDescending[clampedKeep - 1];
        var excludedScore = scoresDescending[clampedKeep];
        if (keptScore > excludedScore)
            return (keptScore + excludedScore) * 0.5d;

        // Tie across the cut: count how many samples share this score band.
        var admitted = 0;
        for (var index = 0; index < scoresDescending.Count; index++)
        {
            if (scoresDescending[index] < keptScore)
                break;

            admitted++;
        }

        // Modest overshoot of a tied highland/plateau band is acceptable.
        if (admitted <= clampedKeep * MaxTieOvershootFactor)
            return keptScore;

        // Severe overshoot (e.g. legacy mask floor) — raise just above the cluster.
        return keptScore + Epsilon;
    }
}
