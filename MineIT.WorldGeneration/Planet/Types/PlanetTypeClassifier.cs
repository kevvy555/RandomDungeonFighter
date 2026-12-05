using MineIT.WorldGeneration.Content;
using MineIT.WorldGeneration.Planet.Archetypes;

namespace MineIT.WorldGeneration.Planet.Types;

public static class PlanetTypeClassifier
{
    public static PlanetTypeClassification Classify(PlanetArchetypeAttributes attributes) =>
        Classify(attributes, new PlanetTypeCentroids(), radiusKm: 6371d, planetSeed: 0);

    public static PlanetTypeClassification Classify(
        PlanetArchetypeAttributes attributes,
        PlanetTypeCentroids centroids,
        double radiusKm,
        int planetSeed)
    {
        ArgumentNullException.ThrowIfNull(attributes);
        ArgumentNullException.ThrowIfNull(centroids);

        var distances = PlanetTypeCentroidMatcher.ComputeDistances(attributes, centroids, radiusKm);
        if (distances.Count == 0)
        {
            return new PlanetTypeClassification(
                PlanetType.StandardRockyPlanet,
                new Dictionary<PlanetType, double>());
        }

        var primaryType = PlanetTypeCentroidMatcher.Match(
            attributes,
            centroids,
            radiusKm,
            planetSeed);

        return new PlanetTypeClassification(primaryType, distances);
    }
}
