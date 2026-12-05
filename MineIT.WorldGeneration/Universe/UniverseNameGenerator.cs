using MineIT.WorldGeneration.Seeds;

namespace MineIT.WorldGeneration.Universe;

public static class UniverseNameGenerator
{
    public static string Generate(
        int universeSeed,
        IReadOnlyList<string> prefixes,
        IReadOnlyList<string> middles,
        IReadOnlyList<string> suffixes)
    {
        ArgumentNullException.ThrowIfNull(prefixes);
        ArgumentNullException.ThrowIfNull(middles);
        ArgumentNullException.ThrowIfNull(suffixes);

        if (prefixes.Count == 0 || middles.Count == 0 || suffixes.Count == 0)
            throw new ArgumentException("Name part lists must be non-empty.");

        var nameSeed = SeedDerivation.DeriveSubSeed(universeSeed, "universe-name");
        var prefixIndex = DeterministicRng.UniformIndex(
            prefixes.Count,
            SeedDerivation.DeriveSubSeed(nameSeed, "universe-name-prefix"));
        var middleIndex = DeterministicRng.UniformIndex(
            middles.Count,
            SeedDerivation.DeriveSubSeed(nameSeed, "universe-name-middle"));
        var suffixIndex = DeterministicRng.UniformIndex(
            suffixes.Count,
            SeedDerivation.DeriveSubSeed(nameSeed, "universe-name-suffix"));

        var prefix = prefixes[prefixIndex];
        var middle = middles[middleIndex];
        var suffix = suffixes[suffixIndex];
        var nameStem = prefix + middle;

        return string.IsNullOrEmpty(suffix)
            ? nameStem
            : $"{nameStem} {suffix}";
    }
}
