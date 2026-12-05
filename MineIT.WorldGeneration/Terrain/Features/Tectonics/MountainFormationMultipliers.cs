namespace MineIT.WorldGeneration.Terrain.Features.Tectonics;

/// <summary>
/// Stage 2a.1 formation-type multipliers per TectonicPlateLayout.md formation table.
/// </summary>
internal static class MountainFormationMultipliers
{
    internal readonly record struct FormationMultipliers(
        double HeightMultiplier,
        double RidgeSharpnessMultiplier,
        double PlacementWeight);

    internal static FormationMultipliers Get(MountainFormationType formationType) =>
        formationType switch
        {
            MountainFormationType.FoldThrustBelt => new(1.00d, 0.90d, 1.0d),
            MountainFormationType.ContinentalCollision => new(1.00d, 0.90d, 1.0d),
            MountainFormationType.IslandArc => new(0.85d, 1.20d, 0.9d),
            MountainFormationType.VolcanicArc => new(1.15d, 1.25d, 0.85d),
            MountainFormationType.HotspotDome => new(1.05d, 1.30d, 0.7d),
            MountainFormationType.RiftShoulder => new(0.70d, 0.95d, 0.6d),
            MountainFormationType.TransformRidge => new(0.80d, 1.10d, 0.5d),
            _ => new(1.0d, 1.0d, 1.0d),
        };
}
