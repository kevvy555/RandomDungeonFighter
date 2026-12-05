using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Terrain.Hydrology;

namespace MineIT.WorldGeneration.Survey;

/// <summary>
/// Cheap membership tests for loaded decoration instances against a surveyed FeatureGroupKey.
/// </summary>
public static class SurveyFeatureGroupMembership
{
    private const int TreeDomainSalt = unchecked((int)0x54726565); // 'Tree' — keep in sync with SurfaceSurveyFeatureResolver
    private const int RockDomainSalt = unchecked((int)0x526f636b); // 'Rock'

    public static bool MatchesForestStand(
        string planetId,
        CubeSphereSurfaceAddress treeAddress,
        double planetRadiusMeters,
        string featureGroupKey)
    {
        if (string.IsNullOrWhiteSpace(featureGroupKey))
            return false;

        var anchor = FeatureGroupAnchoring.ResolveNearestAnchor(
            planetId,
            treeAddress,
            planetRadiusMeters,
            FeatureGroupAnchoring.TreeStandSpacingMeters,
            TreeDomainSalt);
        return string.Equals(
            FeatureGroupKey.ForForestStand(planetId, anchor.AnchorToken).Value,
            featureGroupKey,
            StringComparison.Ordinal);
    }

    public static bool MatchesRockField(
        string planetId,
        CubeSphereSurfaceAddress rockAddress,
        double planetRadiusMeters,
        string featureGroupKey)
    {
        if (string.IsNullOrWhiteSpace(featureGroupKey))
            return false;

        var anchor = FeatureGroupAnchoring.ResolveNearestAnchor(
            planetId,
            rockAddress,
            planetRadiusMeters,
            FeatureGroupAnchoring.RockFieldSpacingMeters,
            RockDomainSalt);
        return string.Equals(
            FeatureGroupKey.ForRockField(planetId, anchor.AnchorToken).Value,
            featureGroupKey,
            StringComparison.Ordinal);
    }

    public static bool MatchesLake(
        SurfaceWaterBodyId waterBodyId,
        string planetId,
        string featureGroupKey)
    {
        if (string.IsNullOrWhiteSpace(featureGroupKey) || waterBodyId.IsNone)
            return false;

        return string.Equals(
            FeatureGroupKey.ForLake(planetId, waterBodyId.ToString()).Value,
            featureGroupKey,
            StringComparison.Ordinal);
    }

    public static bool IsForestGroupKey(string featureGroupKey) =>
        featureGroupKey.Contains(":tree:", StringComparison.Ordinal);

    public static bool IsRockGroupKey(string featureGroupKey) =>
        featureGroupKey.Contains(":rock:", StringComparison.Ordinal);

    public static bool IsLakeGroupKey(string featureGroupKey) =>
        featureGroupKey.StartsWith("lake-group:", StringComparison.Ordinal);

    public static FeatureGroupAnchoring.AnchorResult ResolveRockFieldAnchor(
        string planetId, CubeSphereSurfaceAddress address, double planetRadiusMeters)
        => FeatureGroupAnchoring.ResolveNearestAnchor(planetId, address, planetRadiusMeters,
            FeatureGroupAnchoring.RockFieldSpacingMeters, RockDomainSalt);

    public static string ResolveRockFieldKey(
        string planetId,
        CubeSphereSurfaceAddress address,
        double planetRadiusMeters)
    {
        var anchor = FeatureGroupAnchoring.ResolveNearestAnchor(
            planetId,
            address,
            planetRadiusMeters,
            FeatureGroupAnchoring.RockFieldSpacingMeters,
            RockDomainSalt);
        return FeatureGroupKey.ForRockField(planetId, anchor.AnchorToken).Value;
    }

    public static string ResolveForestStandKey(
        string planetId,
        CubeSphereSurfaceAddress address,
        double planetRadiusMeters)
    {
        var anchor = FeatureGroupAnchoring.ResolveNearestAnchor(
            planetId,
            address,
            planetRadiusMeters,
            FeatureGroupAnchoring.TreeStandSpacingMeters,
            TreeDomainSalt);
        return FeatureGroupKey.ForForestStand(planetId, anchor.AnchorToken).Value;
    }
}
