using MineIT.WorldGeneration.Seeds;

namespace MineIT.WorldGeneration.Terrain.Features.Tectonics;

internal static class TectonicVoronoiBoundarySampling
{
    internal const int VoronoiSampleCount = 512;

    internal static List<Vector3D> GenerateSampleDirections(int sampleCount, int seed)
    {
        var directions = new List<Vector3D>(sampleCount);
        var goldenAngle = Math.PI * (3d - Math.Sqrt(5d));
        for (var i = 0; i < sampleCount; i++)
        {
            var y = 1d - (i / (double)Math.Max(sampleCount - 1, 1)) * 2d;
            var radius = Math.Sqrt(Math.Max(0d, 1d - (y * y)));
            var theta = goldenAngle * i
                + (DeterministicRng.HashToUnitInterval(SeedDerivation.DeriveSubSeed(seed, $"voronoi-{i}")) * 0.05);
            directions.Add(new Vector3D(Math.Cos(theta) * radius, y, Math.Sin(theta) * radius).Normalize());
        }

        return directions;
    }
}
