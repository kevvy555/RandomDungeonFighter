using MineIT.WorldGeneration.Seeds;

namespace MineIT.WorldGeneration.SolarSystem;

public sealed record StarSystemNameGenerationResult(string Name, string NameStem);

public static class StarSystemNameGenerator
{
    public static StarSystemNameGenerationResult Generate(
        int starSystemSeed,
        IReadOnlyList<string> prefixes,
        IReadOnlyList<string> middles,
        IReadOnlyList<string> suffixes)
    {
        ArgumentNullException.ThrowIfNull(prefixes);
        ArgumentNullException.ThrowIfNull(middles);
        ArgumentNullException.ThrowIfNull(suffixes);

        if (prefixes.Count == 0 || middles.Count == 0 || suffixes.Count == 0)
            throw new ArgumentException("Name part lists must be non-empty.");

        var nameSeed = SeedDerivation.DeriveSubSeed(starSystemSeed, "system-name");
        var prefixIndex = DeterministicRng.UniformIndex(
            prefixes.Count,
            SeedDerivation.DeriveSubSeed(nameSeed, "system-name-prefix"));
        var middleIndex = DeterministicRng.UniformIndex(
            middles.Count,
            SeedDerivation.DeriveSubSeed(nameSeed, "system-name-middle"));
        var suffixIndex = DeterministicRng.UniformIndex(
            suffixes.Count,
            SeedDerivation.DeriveSubSeed(nameSeed, "system-name-suffix"));

        var prefix = prefixes[prefixIndex];
        var middle = middles[middleIndex];
        var suffix = suffixes[suffixIndex];
        var nameStem = prefix + middle;
        var name = string.IsNullOrEmpty(suffix)
            ? nameStem
            : $"{nameStem} {suffix}";

        return new StarSystemNameGenerationResult(name, nameStem);
    }
}
