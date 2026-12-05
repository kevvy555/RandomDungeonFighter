namespace MineIT.WorldGeneration.SolarSystem;

public static class StarSystemPlanetNameGenerator
{
    public static string FormatPlanetDisplayName(string nameStem, int orbitIndex)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nameStem);

        return $"{nameStem} {RomanNumeralFormatter.ToRoman(orbitIndex + 1)}";
    }
}
