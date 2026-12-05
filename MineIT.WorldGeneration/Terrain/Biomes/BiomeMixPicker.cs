using MineIT.WorldGeneration.Coordinates.CubeSphere;

namespace MineIT.WorldGeneration.Terrain.Biomes;

/// <summary>
/// Deterministic weighted biome picks for Rule 12 v2 mix rows. Uses a ~2 km macro grid on the cube sphere.
/// </summary>
public static class BiomeMixPicker
{
    private const int CellsPerFaceEdge = 32;

    public static uint ComputeCellHash(int planetSeed, CubeSphereSurfaceAddress address)
    {
        var cellU = Quantize(address.U);
        var cellV = Quantize(address.V);
        return unchecked((uint)HashCode.Combine(planetSeed, address.FaceId, cellU, cellV));
    }

    public static SurfaceBiome Pick(uint cellHash, params BiomeMixOption[] options)
    {
        if (options.Length == 0)
            throw new ArgumentException("At least one biome mix option is required.", nameof(options));

        var totalWeight = 0;
        foreach (var option in options)
            totalWeight += option.Weight;

        var roll = unchecked((int)(cellHash % 100u));
        if (roll >= totalWeight)
            roll %= totalWeight;

        foreach (var option in options)
        {
            roll -= option.Weight;
            if (roll < 0)
                return option.Biome;
        }

        return options[^1].Biome;
    }

    private static int Quantize(double coordinate)
    {
        var clamped = Math.Clamp(coordinate, 0d, 1d);
        return Math.Clamp((int)(clamped * CellsPerFaceEdge), 0, CellsPerFaceEdge - 1);
    }
}

public readonly record struct BiomeMixOption(SurfaceBiome Biome, int Weight);
