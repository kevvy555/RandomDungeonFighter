namespace MineIT.WorldGeneration.SolarSystem;

public static class RomanNumeralFormatter
{
    private static readonly (int Value, string Numeral)[] Values =
    [
        (1000, "M"),
        (900, "CM"),
        (500, "D"),
        (400, "CD"),
        (100, "C"),
        (90, "XC"),
        (50, "L"),
        (40, "XL"),
        (10, "X"),
        (9, "IX"),
        (5, "V"),
        (4, "IV"),
        (1, "I"),
    ];

    public static string ToRoman(int value)
    {
        if (value <= 0)
            return string.Empty;

        var result = new System.Text.StringBuilder();
        var remaining = value;
        foreach (var (threshold, numeral) in Values)
        {
            while (remaining >= threshold)
            {
                result.Append(numeral);
                remaining -= threshold;
            }
        }

        return result.ToString();
    }
}
