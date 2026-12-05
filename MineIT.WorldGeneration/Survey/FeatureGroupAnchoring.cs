using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Terrain.Features.Shared;

namespace MineIT.WorldGeneration.Survey;

/// <summary>
/// Deterministic jittered-Voronoi anchors for forest stands and rock fields.
/// </summary>
public static class FeatureGroupAnchoring
{
    public const double TreeStandSpacingMeters = 500d;
    public const double RockFieldSpacingMeters = 250d;

    public readonly record struct AnchorResult(
        string AnchorToken,
        CubeSphereSurfaceAddress AnchorAddress,
        double DistanceMeters);

    public static AnchorResult ResolveNearestAnchor(
        string planetId,
        CubeSphereSurfaceAddress address,
        double planetRadiusMeters,
        double spacingMeters,
        int domainSalt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(planetId);
        if (planetRadiusMeters <= 0)
            throw new ArgumentOutOfRangeException(nameof(planetRadiusMeters));
        if (spacingMeters <= 0)
            throw new ArgumentOutOfRangeException(nameof(spacingMeters));

        var local = SurfaceFeatureLocalCoordinatesConverter.FromAddress(
            address with { ElevationMeters = 0d },
            planetRadiusMeters);
        var cellX = (int)Math.Floor(local.LocalXMeters / spacingMeters);
        var cellZ = (int)Math.Floor(local.LocalZMeters / spacingMeters);

        AnchorResult? best = null;
        for (var dz = -1; dz <= 1; dz++)
        {
            for (var dx = -1; dx <= 1; dx++)
            {
                var candidate = CreateAnchor(
                    planetId,
                    local.Face,
                    cellX + dx,
                    cellZ + dz,
                    spacingMeters,
                    planetRadiusMeters,
                    domainSalt,
                    local.LocalXMeters,
                    local.LocalZMeters);
                if (best is null || candidate.DistanceMeters < best.Value.DistanceMeters
                    || (Math.Abs(candidate.DistanceMeters - best.Value.DistanceMeters) < 1e-9
                        && string.CompareOrdinal(candidate.AnchorToken, best.Value.AnchorToken) < 0))
                {
                    best = candidate;
                }
            }
        }

        return best ?? throw new InvalidOperationException("Failed to resolve feature-group anchor.");
    }

    public static int QuantizeContextCell(double localMeters, double cellSizeMeters) =>
        (int)Math.Floor(localMeters / cellSizeMeters);

    private static AnchorResult CreateAnchor(
        string planetId,
        CubeSphereFaceId face,
        int cellX,
        int cellZ,
        double spacingMeters,
        double planetRadiusMeters,
        int domainSalt,
        double queryLocalX,
        double queryLocalZ)
    {
        var jitter = JitterOffset(planetId, face, cellX, cellZ, domainSalt, spacingMeters);
        var anchorLocalX = ((cellX + 0.5d) * spacingMeters) + jitter.X;
        var anchorLocalZ = ((cellZ + 0.5d) * spacingMeters) + jitter.Z;
        var anchorAddress = SurfaceFeatureLocalCoordinatesConverter.ToAddress(
            new SurfaceFeatureLocalCoordinates(face, anchorLocalX, anchorLocalZ),
            planetRadiusMeters);
        var dx = queryLocalX - anchorLocalX;
        var dz = queryLocalZ - anchorLocalZ;
        var distance = Math.Sqrt((dx * dx) + (dz * dz));
        var token = $"{face.ToString().ToLowerInvariant()}:{cellX}:{cellZ}";
        return new AnchorResult(token, anchorAddress, distance);
    }

    private static (double X, double Z) JitterOffset(
        string planetId,
        CubeSphereFaceId face,
        int cellX,
        int cellZ,
        int domainSalt,
        double spacingMeters)
    {
        var seed =
            $"{planetId}|{domainSalt}|{(int)face}|{cellX}|{cellZ}|{FeatureGroupKey.GroupingVersion}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(seed));
        var u0 = hash[0] / 255d;
        var u1 = hash[1] / 255d;
        var maxJitter = spacingMeters * 0.25d;
        return ((u0 - 0.5d) * 2d * maxJitter, (u1 - 0.5d) * 2d * maxJitter);
    }
}
