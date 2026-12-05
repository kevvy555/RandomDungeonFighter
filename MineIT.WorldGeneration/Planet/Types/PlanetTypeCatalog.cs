namespace MineIT.WorldGeneration.Planet.Types;

public static class PlanetTypeCatalog
{
    private static readonly IReadOnlyDictionary<PlanetType, (string DisplayName, string TechnicalName, string Id)> Metadata =
        new Dictionary<PlanetType, (string, string, string)>
        {
            [PlanetType.StandardRockyPlanet] = ("Barren World", "Standard Rocky Planet", "standard-rocky-planet"),
            [PlanetType.VolcanicRockyPlanet] = ("Scorched World", "Volcanic Rocky Planet", "volcanic-rocky-planet"),
            [PlanetType.ToxicVolcanicPlanet] = ("Toxic Hellworld", "Toxic Volcanic Planet", "toxic-volcanic-planet"),
            [PlanetType.MetallicRockyPlanet] = ("Metallic World", "Metallic Rocky Planet", "metallic-rocky-planet"),
            [PlanetType.CarbonRichPlanet] = ("Carbon World", "Carbon Rich Planet", "carbon-rich-planet"),
            [PlanetType.CryogenicHydrocarbonWorld] = ("Hydrocarbon Ice World", "Cryogenic Hydrocarbon World", "cryogenic-hydrocarbon-world"),
            [PlanetType.DryAridRockyPlanet] = ("Arid World", "Dry Arid Rocky Planet", "dry-arid-rocky-planet"),
            [PlanetType.AlkalineEvaporitePlanet] = ("Salt World", "Alkaline Evaporite Planet", "alkaline-evaporite-planet"),
            [PlanetType.WaterAlteredRockyPlanet] = ("Altered Water World", "Water Altered Rocky Planet", "water-altered-rocky-planet"),
            [PlanetType.FormerOceanPlanet] = ("Dried Ocean World", "Former Ocean Planet", "former-ocean-planet"),
            [PlanetType.HabitableTemperateWorld] = ("Verdant World", "Habitable Temperate World", "habitable-temperate-world"),
            [PlanetType.BiologicalPlanet] = ("Living World", "Biological Planet", "biological-planet"),
            [PlanetType.ChemicallyActivePlanet] = ("Reactive World", "Chemically Active Planet", "chemically-active-planet"),
            [PlanetType.OxidisingPlanet] = ("Oxidised World", "Oxidising Planet", "oxidising-planet"),
            [PlanetType.GeologicallyComplexPlanet] = ("Complex World", "Geologically Complex Planet", "geologically-complex-planet"),
            [PlanetType.AncientRadioactiveRockyPlanet] = ("Radiant World", "Ancient Radioactive Rocky Planet", "ancient-radioactive-rocky-planet"),
            [PlanetType.StableMineralRichWorld] = ("Stable Ore World", "Stable Mineral Rich World", "stable-mineral-rich-world"),
            [PlanetType.HighPressureGeologicalWorld] = ("High-Pressure World", "High Pressure Geological World", "high-pressure-geological-world"),
            [PlanetType.CryogenicWorld] = ("Frozen World", "Cryogenic World", "cryogenic-world"),
            [PlanetType.GasRichPlanet] = ("Gas-Rich World", "Gas Rich Planet", "gas-rich-planet"),
            [PlanetType.WaterWorld] = ("Water World", "Water World", "water-world"),
            [PlanetType.ExtremeReliefWorld] = ("Rugged World", "Extreme Relief World", "extreme-relief-world"),
            [PlanetType.SuperRidgeWorld] = ("Super Ridge World", "SuperRidge", "super-ridge-world"),
        };

    public static string GetDisplayName(PlanetType planetType) =>
        Metadata.TryGetValue(planetType, out var entry)
            ? entry.DisplayName
            : planetType.ToString();

    public static string GetTechnicalName(PlanetType planetType) =>
        Metadata.TryGetValue(planetType, out var entry)
            ? entry.TechnicalName
            : planetType.ToString();

    public static string ToId(PlanetType planetType) =>
        Metadata.TryGetValue(planetType, out var entry)
            ? entry.Id
            : throw new ArgumentOutOfRangeException(nameof(planetType), planetType, null);

    public static PlanetType FromId(string planetTypeId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(planetTypeId);

        foreach (var (planetType, entry) in Metadata)
        {
            if (string.Equals(entry.Id, planetTypeId, StringComparison.OrdinalIgnoreCase))
                return planetType;
        }

        throw new ArgumentOutOfRangeException(nameof(planetTypeId), planetTypeId, "Unknown planet type id.");
    }
}

public static class PlanetTypeIds
{
    public const string VolcanicRockyPlanet = "volcanic-rocky-planet";
    public const string HabitableTemperateWorld = "habitable-temperate-world";
    public const string CryogenicWorld = "cryogenic-world";
    public const string WaterWorld = "water-world";
    public const string StandardRockyPlanet = "standard-rocky-planet";
    public const string ExtremeReliefWorld = "extreme-relief-world";
    public const string SuperRidgeWorld = "super-ridge-world";
}
