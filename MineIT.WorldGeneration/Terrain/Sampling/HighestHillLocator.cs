using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Planet.Profiles;
using MineIT.WorldGeneration.Terrain.Height;

namespace MineIT.WorldGeneration.Terrain.Sampling;

public readonly record struct HighestHillLocateResult(
    CubeSphereSurfaceAddress Address,
    double HillReliefMeters,
    double HeightMeters);

/// <summary>
/// Finds the strongest hill-country relief sample on a coarse cube-sphere grid.
/// Scores billow (+ micro) only — not total elevation — so placed/procedural mountain
/// peaks are not selected as "highest hill."
/// </summary>
public static class HighestHillLocator
{
    /// <summary>Per-face grid steps; matches coastline locator default scan density.</summary>
    public const int DefaultGridResolution = 24;

    private const double FaceUvExtent = 0.92d;

    public static HighestHillLocateResult? TryFindHighestHill(
        PlanetDefinition planet,
        int gridResolution = DefaultGridResolution)
    {
        ArgumentNullException.ThrowIfNull(planet);

        var flags = planet.ResolvedFeatureFlags;
        if (!flags.EnableHeightHillCountry)
            return null;

        var seaLevel = planet.Terrain.Profile.SeaLevelMeters;
        var steps = Math.Max(2, gridResolution);
        HighestHillLocateResult? best = null;

        foreach (CubeSphereFaceId face in Enum.GetValues<CubeSphereFaceId>())
        {
            for (var row = 0; row <= steps; row++)
            {
                for (var col = 0; col <= steps; col++)
                {
                    var u = Lerp(-FaceUvExtent, FaceUvExtent, col / (double)steps);
                    var v = Lerp(-FaceUvExtent, FaceUvExtent, row / (double)steps);
                    var address = new CubeSphereSurfaceAddress(face, u, v, 0d);
                    var direction = CubeSphereProjection.ToUnitSphere(address);

                    if (flags.EnableHeightContinentalMacro)
                    {
                        var macroShelf = TerrainHeightEvaluation.EvaluateMacroShelfHeightMeters(planet, direction);
                        if (macroShelf < seaLevel)
                            continue;
                    }

                    var evaluation = TerrainHeightEvaluation.EvaluateNoiseLayers(planet, direction);
                    if (evaluation.HeightMeters < seaLevel)
                        continue;

                    // Score hill-country relief only — not total height — so mountain peaks are not chosen.
                    var hillRelief = evaluation.HillCountryBumpMeters + evaluation.HillCountryMicroMeters;
                    if (hillRelief <= 0d)
                        continue;

                    if (best is null || hillRelief > best.Value.HillReliefMeters)
                    {
                        best = new HighestHillLocateResult(
                            address,
                            hillRelief,
                            evaluation.HeightMeters);
                    }
                }
            }
        }

        return best;
    }

    private static double Lerp(double min, double max, double t) => min + ((max - min) * t);
}
