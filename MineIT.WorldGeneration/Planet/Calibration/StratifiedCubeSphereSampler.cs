using MineIT.WorldGeneration.Seeds;

namespace MineIT.WorldGeneration.Planet.Calibration;

internal static class StratifiedCubeSphereSampler
{
    public static IReadOnlyList<CubeSphereSurfaceAddress> Generate(int samplesPerFace, int seed)
    {
        var gridSize = Math.Max(2, (int)Math.Ceiling(Math.Sqrt(samplesPerFace)));
        var addresses = new List<CubeSphereSurfaceAddress>(gridSize * gridSize * 6);

        foreach (CubeSphereFaceId face in Enum.GetValues<CubeSphereFaceId>())
        {
            var faceSeed = SeedDerivation.DeriveSubSeed(seed, $"sea-level-face-{face}");
            var jitterUnit = DeterministicRng.HashToUnitInterval(faceSeed);
            for (var row = 0; row < gridSize; row++)
            {
                for (var col = 0; col < gridSize; col++)
                {
                    var cellSeed = SeedDerivation.DeriveSubSeed(faceSeed, $"{row}-{col}");
                    var jitterU = (DeterministicRng.HashToUnitInterval(cellSeed) - 0.5) * (0.8 / gridSize);
                    var jitterV = (DeterministicRng.HashToUnitInterval(SeedDerivation.DeriveSubSeed(cellSeed, "v")) - 0.5) * (0.8 / gridSize);
                    var u = Lerp(-0.8, 0.8, (col + 0.5 + jitterU * jitterUnit) / gridSize);
                    var v = Lerp(-0.8, 0.8, (row + 0.5 + jitterV * jitterUnit) / gridSize);
                    addresses.Add(new CubeSphereSurfaceAddress(face, u, v, 0d));
                }
            }
        }

        return addresses;
    }

    private static double Lerp(double min, double max, double t) => min + ((max - min) * Math.Clamp(t, 0d, 1d));
}
