namespace MineIT.WorldGeneration.Sky;

public static class PlanetSkyGenerator
{
    public static SkyDefinition Generate(int skySubSeed)
    {
        var rng = skySubSeed;
        var zenithHue = NextUnitRandom(ref rng);
        var horizonHue = (zenithHue + 0.08d + (NextUnitRandom(ref rng) * 0.12d)) % 1d;
        var saturation = 0.35f + ((float)NextUnitRandom(ref rng) * 0.45f);
        var zenithValue = 0.18f + ((float)NextUnitRandom(ref rng) * 0.22f);
        var horizonValue = 0.62f + ((float)NextUnitRandom(ref rng) * 0.25f);
        var hazeValue = 0.78f + ((float)NextUnitRandom(ref rng) * 0.12f);
        var hazeBandWidth = 0.10f + ((float)NextUnitRandom(ref rng) * 0.12f);

        return new SkyDefinition(
            ZenithColor: HsvToRgb((float)zenithHue, saturation, zenithValue),
            HorizonColor: HsvToRgb((float)horizonHue, saturation * 0.55f, horizonValue),
            HazeColor: HsvToRgb((float)horizonHue, saturation * 0.25f, hazeValue),
            HazeBandWidth: hazeBandWidth);
    }

    private static double NextUnitRandom(ref int seed)
    {
        unchecked
        {
            seed = (seed * 1664525) + 1013904223;
            return (uint)seed / (double)uint.MaxValue;
        }
    }

    private static RgbColor HsvToRgb(float hue, float saturation, float value)
    {
        var chroma = value * saturation;
        var huePrime = hue * 6f;
        var x = chroma * (1f - MathF.Abs((huePrime % 2f) - 1f));
        var match = value - chroma;

        (float red, float green, float blue) = huePrime switch
        {
            < 1f => (chroma, x, 0f),
            < 2f => (x, chroma, 0f),
            < 3f => (0f, chroma, x),
            < 4f => (0f, x, chroma),
            < 5f => (x, 0f, chroma),
            _ => (chroma, 0f, x),
        };

        return new RgbColor(red + match, green + match, blue + match);
    }
}
