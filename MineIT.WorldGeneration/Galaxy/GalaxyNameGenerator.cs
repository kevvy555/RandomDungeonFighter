using MineIT.WorldGeneration.Seeds;

namespace MineIT.WorldGeneration.Galaxy;

public static class GalaxyNameGenerator
{
    public static string Generate(
        int galaxySeed,
        IReadOnlyList<string> prefixes,
        IReadOnlyList<string> cores,
        IReadOnlyList<string> suffixes)
    {
        ArgumentNullException.ThrowIfNull(prefixes);
        ArgumentNullException.ThrowIfNull(cores);
        ArgumentNullException.ThrowIfNull(suffixes);

        if (prefixes.Count == 0 || cores.Count == 0 || suffixes.Count == 0)
            throw new ArgumentException("Name part lists must be non-empty.");

        var nameSeed = SeedDerivation.DeriveSubSeed(galaxySeed, "galaxy-name");
        var prefixIndex = DeterministicRng.UniformIndex(
            prefixes.Count,
            SeedDerivation.DeriveSubSeed(nameSeed, "galaxy-name-prefix"));
        var coreIndex = DeterministicRng.UniformIndex(
            cores.Count,
            SeedDerivation.DeriveSubSeed(nameSeed, "galaxy-name-core"));
        var suffixIndex = DeterministicRng.UniformIndex(
            suffixes.Count,
            SeedDerivation.DeriveSubSeed(nameSeed, "galaxy-name-suffix"));

        var prefix = prefixes[prefixIndex];
        var core = cores[coreIndex];
        var suffix = suffixes[suffixIndex];
        var nameStem = prefix + core;

        return string.IsNullOrEmpty(suffix)
            ? nameStem
            : $"{nameStem} {suffix}";
    }
}
