using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Terrain.Decoration.Forest;
using MineIT.WorldGeneration.Terrain.Features.Shared;
using MineIT.WorldGeneration.Terrain.Hydrology;
using MineIT.WorldGeneration.Terrain.Sampling;

namespace MineIT.WorldGeneration.Survey;

public sealed record SurveyFeatureCandidate(
    SurveyFeatureKind FeatureKind,
    FeatureGroupKey FeatureGroupKey,
    ConstituentKey ConstituentKey,
    SurveySiteKey SurveySiteKey,
    MaterialOccurrenceKey MaterialOccurrenceKey,
    MaterialContextFingerprint MaterialContextFingerprint,
    CubeSphereSurfaceAddress RepresentativeAddress,
    CubeSphereSurfaceAddress CanonicalAnchorAddress,
    string CompositionProfileId,
    double DistanceMeters);

/// <summary>
/// Resolves homogeneous Phase 1 survey feature candidates from surface samples and deterministic anchors.
/// </summary>
public static class SurfaceSurveyFeatureResolver
{
    private const int TreeDomainSalt = unchecked((int)0x54726565); // 'Tree'
    private const int RockDomainSalt = unchecked((int)0x526f636b); // 'Rock'
    private const double OrganicContextCellMeters = 2500d;
    private const double LithologyContextCellMeters = 2000d;
    private const double BasinContextCellMeters = 16000d;
    public const string SingleConstituentProfileId = "profile:single-constituent-v1";

    public static IReadOnlyList<SurveyFeatureCandidate> ResolveCandidates(
        string planetId,
        CubeSphereSurfaceAddress observedAddress,
        SurfaceSample sample,
        double planetRadiusMeters,
        int terrainSeed)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(planetId);
        if (planetRadiusMeters <= 0)
            throw new ArgumentOutOfRangeException(nameof(planetRadiusMeters));

        var candidates = new List<SurveyFeatureCandidate>(3);
        if (TryResolveLake(planetId, observedAddress, sample, planetRadiusMeters, out var lake))
            candidates.Add(lake);

        if (TryResolveForest(planetId, observedAddress, sample, planetRadiusMeters, terrainSeed, out var forest))
            candidates.Add(forest);

        if (TryResolveRock(planetId, observedAddress, sample, planetRadiusMeters, out var rock))
            candidates.Add(rock);

        candidates.Sort(static (a, b) =>
        {
            var byDistance = a.DistanceMeters.CompareTo(b.DistanceMeters);
            if (byDistance != 0)
                return byDistance;
            return string.CompareOrdinal(a.SurveySiteKey.Value, b.SurveySiteKey.Value);
        });

        return candidates;
    }

    public static SurveyFeatureCandidate? SelectNearest(IReadOnlyList<SurveyFeatureCandidate> candidates) =>
        candidates.Count == 0 ? null : candidates[0];

    private static bool TryResolveLake(
        string planetId,
        CubeSphereSurfaceAddress observedAddress,
        SurfaceSample sample,
        double planetRadiusMeters,
        out SurveyFeatureCandidate candidate)
    {
        candidate = null!;
        if (sample.WaterDepthMeters <= 0d || sample.WaterBodyId.IsNone)
            return false;
        if (sample.WaterBodyKind is SurfaceWaterBodyKind.Ocean)
            return false;
        if (sample.WaterBodyKind is not SurfaceWaterBodyKind.Lake
            && sample.Hydrosphere is not (SurfaceHydrosphere.Lake or SurfaceHydrosphere.FreshWater or SurfaceHydrosphere.Saltwater or SurfaceHydrosphere.Brine or SurfaceHydrosphere.MineralRichWater))
            return false;

        var group = FeatureGroupKey.ForLake(planetId, sample.WaterBodyId.ToString());
        var constituent = ConstituentKey.BulkFluid();
        var local = SurfaceFeatureLocalCoordinatesConverter.FromAddress(
            observedAddress with { ElevationMeters = 0d },
            planetRadiusMeters);
        var context = MaterialContextFingerprint.ForLake(
            sample.WaterBodyKind.ToString(),
            sample.GeologyProvince.ToString(),
            sample.Hydrosphere.ToString(),
            FeatureGroupAnchoring.QuantizeContextCell(local.LocalXMeters, BasinContextCellMeters),
            FeatureGroupAnchoring.QuantizeContextCell(local.LocalZMeters, BasinContextCellMeters));
        var materialKey = MaterialOccurrenceKey.Create(planetId, constituent, context);
        candidate = new SurveyFeatureCandidate(
            SurveyFeatureKind.Lake,
            group,
            constituent,
            SurveySiteKey.Create(group, constituent),
            materialKey,
            context,
            observedAddress,
            observedAddress,
            SingleConstituentProfileId,
            DistanceMeters: 0d);
        return true;
    }

    private static bool TryResolveForest(
        string planetId,
        CubeSphereSurfaceAddress observedAddress,
        SurfaceSample sample,
        double planetRadiusMeters,
        int terrainSeed,
        out SurveyFeatureCandidate candidate)
    {
        candidate = null!;
        if (!ForestTreePlacement.IsForestOrSlopeForestCandidate(sample) || sample.IsBelowSeaLevel)
            return false;

        var anchor = FeatureGroupAnchoring.ResolveNearestAnchor(
            planetId,
            observedAddress,
            planetRadiusMeters,
            FeatureGroupAnchoring.TreeStandSpacingMeters,
            TreeDomainSalt);
        var local = SurfaceFeatureLocalCoordinatesConverter.FromAddress(
            observedAddress with { ElevationMeters = 0d },
            planetRadiusMeters);
        var cellSize = 12d; // matches typical forest placement cell scale for subtype region blocks
        var cellX = FeatureGroupAnchoring.QuantizeContextCell(local.LocalXMeters + SurfaceFeatureLocalCoordinatesConverter.GetFaceHalfEdgeMeters(planetRadiusMeters), cellSize);
        var cellZ = FeatureGroupAnchoring.QuantizeContextCell(local.LocalZMeters + SurfaceFeatureLocalCoordinatesConverter.GetFaceHalfEdgeMeters(planetRadiusMeters), cellSize);
        var subtype = ForestSubtypeClassifier.Classify(new ForestSubtypeClassificationRequest(
            sample,
            terrainSeed,
            observedAddress.FaceId,
            ForestSubtypeClassifier.ToRegionBlock(cellX),
            ForestSubtypeClassifier.ToRegionBlock(cellZ)));

        var group = FeatureGroupKey.ForForestStand(planetId, anchor.AnchorToken);
        var constituent = ConstituentKey.ForestSubtype(subtype.ToString());
        var context = MaterialContextFingerprint.ForForest(
            subtype.ToString(),
            sample.Biome.ToString(),
            sample.MoistureBand.ToString(),
            sample.TemperatureBand.ToString(),
            sample.GeologyProvince.ToString(),
            FeatureGroupAnchoring.QuantizeContextCell(local.LocalXMeters, OrganicContextCellMeters),
            FeatureGroupAnchoring.QuantizeContextCell(local.LocalZMeters, OrganicContextCellMeters));
        var materialKey = MaterialOccurrenceKey.Create(planetId, constituent, context);
        candidate = new SurveyFeatureCandidate(
            SurveyFeatureKind.ForestStand,
            group,
            constituent,
            SurveySiteKey.Create(group, constituent),
            materialKey,
            context,
            observedAddress,
            anchor.AnchorAddress,
            SingleConstituentProfileId,
            anchor.DistanceMeters);
        return true;
    }

    private static bool TryResolveRock(
        string planetId,
        CubeSphereSurfaceAddress observedAddress,
        SurfaceSample sample,
        double planetRadiusMeters,
        out SurveyFeatureCandidate candidate)
    {
        candidate = null!;
        if (sample.IsBelowSeaLevel || sample.WaterDepthMeters > 0d)
            return false;
        if (sample.WaterBodyKind is SurfaceWaterBodyKind.Ocean)
            return false;

        var anchor = FeatureGroupAnchoring.ResolveNearestAnchor(
            planetId,
            observedAddress,
            planetRadiusMeters,
            FeatureGroupAnchoring.RockFieldSpacingMeters,
            RockDomainSalt);
        var local = SurfaceFeatureLocalCoordinatesConverter.FromAddress(
            observedAddress with { ElevationMeters = 0d },
            planetRadiusMeters);
        var group = FeatureGroupKey.ForRockField(planetId, anchor.AnchorToken);
        var constituent = ConstituentKey.RockFieldDefault();
        var context = MaterialContextFingerprint.ForRock(
            sample.GeologyProvince.ToString(),
            sample.Landform.ToString(),
            FeatureGroupAnchoring.QuantizeContextCell(local.LocalXMeters, LithologyContextCellMeters),
            FeatureGroupAnchoring.QuantizeContextCell(local.LocalZMeters, LithologyContextCellMeters));
        var materialKey = MaterialOccurrenceKey.Create(planetId, constituent, context);
        candidate = new SurveyFeatureCandidate(
            SurveyFeatureKind.RockField,
            group,
            constituent,
            SurveySiteKey.Create(group, constituent),
            materialKey,
            context,
            observedAddress,
            anchor.AnchorAddress,
            SingleConstituentProfileId,
            anchor.DistanceMeters);
        return true;
    }
}
