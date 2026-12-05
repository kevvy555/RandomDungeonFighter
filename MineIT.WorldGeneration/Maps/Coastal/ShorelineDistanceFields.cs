using MineIT.WorldGeneration.Planet.Definition;

namespace MineIT.WorldGeneration.Maps.Coastal;

internal sealed class ShorelineDistanceFields
{
    public ShorelineDistanceFields(
        MacroOceanLandMask mask,
        double[] landDistanceKilometers,
        double[] oceanDistanceKilometers)
    {
        ArgumentNullException.ThrowIfNull(mask);
        ArgumentNullException.ThrowIfNull(landDistanceKilometers);
        ArgumentNullException.ThrowIfNull(oceanDistanceKilometers);

        var totalCells = mask.IsOcean.Length;
        if (landDistanceKilometers.Length != totalCells || oceanDistanceKilometers.Length != totalCells)
            throw new ArgumentException("Distance arrays must match mask cell count.");

        Mask = mask;
        LandDistanceKilometers = landDistanceKilometers;
        OceanDistanceKilometers = oceanDistanceKilometers;
    }

    public MacroOceanLandMask Mask { get; }

    public double[] LandDistanceKilometers { get; }

    public double[] OceanDistanceKilometers { get; }
}

internal static class ShorelineDistanceFieldBuilder
{
    public static ShorelineDistanceFields Build(
        PlanetDefinition planet,
        int cellsPerEdge,
        double faceUvExtent) =>
        ShorelineDistanceTransformBuilder.BuildDistanceFields(planet, cellsPerEdge, faceUvExtent);
}
