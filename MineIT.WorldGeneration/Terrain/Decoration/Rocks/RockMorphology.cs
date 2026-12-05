namespace MineIT.WorldGeneration.Terrain.Decoration.Rocks;

/// <summary>
/// The sampled morphological properties for a rock instance before spatial placement.
/// </summary>
public readonly record struct RockMorphology(
    double SizeMeters,
    double YawRadians,
    RockMeshVariant MeshVariant);
