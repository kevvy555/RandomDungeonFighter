namespace MineIT.WorldGeneration.Terrain.Decoration.Rocks;

/// <summary>Seeded formation structure in the existing face-local placement lattice.
/// No new resource identities; the canonical collectible population remains independent.</summary>
public static class RockFormationLayout
{
    private const int CellsPerFormation = 10;

    public readonly record struct SampleResult(int Priority, double SizeMeters);

    public static SampleResult Sample(int terrainSeed, CubeSphereFaceId face, int x, int z,
        RockSubtypeProfile profile, double chanceMultiplier = 1d)
    {
        if (profile.MaxSizeMeters < 8d) return default;
        var blockX = (int)Math.Floor(x / (double)CellsPerFormation);
        var blockZ = (int)Math.Floor(z / (double)CellsPerFormation);
        var seed = SurfaceRockPlacement.ComputeCellSeed(terrainSeed ^ 0x2d0c9f4, 1, face, blockX, blockZ);
        var chance = Math.Clamp((profile.IsCluster || profile.MaxSizeMeters >= 40d ? .42d : .18d)
            * chanceMultiplier, 0d, 1d);
        if (SurfaceFeatureRegionGrid.NextUnitRandom(ref seed) >= chance) return default;

        var centerX = blockX * CellsPerFormation + 3d + 4d * SurfaceFeatureRegionGrid.NextUnitRandom(ref seed);
        var centerZ = blockZ * CellsPerFormation + 3d + 4d * SurfaceFeatureRegionGrid.NextUnitRandom(ref seed);
        var distance = Math.Sqrt(Math.Pow(x + .5d - centerX, 2) + Math.Pow(z + .5d - centerZ, 2));
        var cellSeed = SurfaceRockPlacement.ComputeCellSeed(terrainSeed ^ 0x17c34a9, 1, face, x, z);
        var roll = SurfaceFeatureRegionGrid.NextUnitRandom(ref cellSeed);

        // Dominant rocks, then a loose apron of boulders and fragments.
        if (distance <= 1.15d && profile.MaxSizeMeters >= 20d)
            return new(4, Range(ref cellSeed, 20d, profile.MaxSizeMeters));
        if (distance <= 2.4d && roll < .55d)
            return new(3, Range(ref cellSeed, Math.Min(8d, profile.MaxSizeMeters), Math.Min(20d, profile.MaxSizeMeters)));
        if (distance <= 3.6d && roll < .48d)
            return new(2, Range(ref cellSeed, 2d, Math.Min(8d, profile.MaxSizeMeters)));
        if (distance <= 5d && roll < .38d)
            return new(1, Range(ref cellSeed, .25d, 2d));
        return default;
    }

    public static RockSizeBand ClassifySize(double sizeMeters) => sizeMeters switch
    {
        < .5d => RockSizeBand.Pebble,
        < 2d => RockSizeBand.Cobble,
        < 5d => RockSizeBand.Stone,
        < 20d => RockSizeBand.Boulder,
        _ => RockSizeBand.Landmark,
    };

    private static double Range(ref int seed, double minimum, double maximum)
        => minimum + (maximum - minimum) * SurfaceFeatureRegionGrid.NextUnitRandom(ref seed);
}
