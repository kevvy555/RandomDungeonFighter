using MineIT.WorldGeneration.Generation.Tables;

namespace MineIT.WorldGeneration.Seeds;

public static class DeterministicRng
{
    public static double HashToUnitInterval(int seed)
    {
        unchecked
        {
            var hash = (uint)seed;
            hash ^= hash >> 16;
            hash *= 0x7FEB352Du;
            hash ^= hash >> 15;
            hash *= 0x846CA68Bu;
            hash ^= hash >> 16;
            return hash / (double)uint.MaxValue;
        }
    }

    public static double Uniform(double min, double max, int subSeed)
    {
        if (max < min)
            throw new ArgumentException("max must be >= min.");

        var rollUnit = HashToUnitInterval(subSeed);
        return min + (rollUnit * (max - min));
    }

    public static int WeightedPick(WeightTable table, double rollUnit)
    {
        ArgumentNullException.ThrowIfNull(table);
        if (table.Outcomes.Count == 0)
            throw new ArgumentException("Weight table must contain at least one outcome.");

        var total = table.TotalWeight;
        if (total <= 0)
            throw new ArgumentException("Weight table total must be positive.");

        var cursor = rollUnit * total;
        for (var i = 0; i < table.Weights.Count; i++)
        {
            cursor -= table.Weights[i];
            if (cursor <= 0)
                return i;
        }

        return table.Outcomes.Count - 1;
    }

    public static string WeightedPickOutcome(WeightTable table, int subSeed)
    {
        var index = WeightedPick(table, HashToUnitInterval(subSeed));
        return table.Outcomes[index];
    }

    public static int UniformIndex(int count, int subSeed)
    {
        if (count <= 0)
            throw new ArgumentException("count must be positive.", nameof(count));

        var roll = HashToUnitInterval(subSeed);
        return Math.Min(count - 1, (int)Math.Floor(roll * count));
    }
}
