namespace MineIT.WorldGeneration.Seeds;

public static class SeedDerivation
{
    public static int DeriveUniverseSectorSeed(int universeSeed, int sectorX, int sectorY, int sectorZ) =>
        Combine(Combine(Combine(universeSeed, sectorX), sectorY), sectorZ);

    public static int DeriveGalaxySeed(int universeSectorSeed, int galaxyIndex) =>
        Combine(universeSectorSeed, galaxyIndex);

    public static int DeriveGalaxySectorSeed(int galaxySeed, int regionX, int regionY, int regionZ) =>
        Combine(Combine(Combine(galaxySeed, regionX), regionY), regionZ);

    public static int DeriveStarSystemSeed(int galaxySectorSeed, int systemIndex) =>
        Combine(galaxySectorSeed, systemIndex);

    public static int DerivePlanetSeed(int starSystemSeed, int orbitIndex) =>
        DeriveSubSeed(starSystemSeed, $"planet-{orbitIndex}");

    public static int DerivePlanetSeed(int universeSeed, string planetId) =>
        Combine(universeSeed, HashString(planetId));

    public static int DeriveSubSeed(int parentSeed, string domain) =>
        Combine(parentSeed, HashString(domain));

    private static int Combine(int left, int right)
    {
        unchecked
        {
            var hash = left;
            hash = (hash * 397) ^ right;
            hash = (hash * 397) ^ 0x5DEECE66;
            return hash;
        }
    }

    private static int HashString(string value)
    {
        unchecked
        {
            var hash = 17;
            foreach (var character in value)
                hash = (hash * 31) + character;

            return hash;
        }
    }
}
