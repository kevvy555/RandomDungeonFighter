namespace MineIT.WorldGeneration.Maps.Temperature;

public enum TemperatureGameplayCategory
{
    Frozen,
    Cold,
    Temperate,
    Warm,
    Hot,
    Extreme,
}

public static class TemperatureBandMapper
{
    public static TemperatureGameplayCategory ToGameplayCategory(TemperatureBand band) =>
        band switch
        {
            TemperatureBand.Cryogenic or TemperatureBand.DeepFrozen or TemperatureBand.PolarCold => TemperatureGameplayCategory.Frozen,
            TemperatureBand.Cold or TemperatureBand.Cool => TemperatureGameplayCategory.Cold,
            TemperatureBand.Mild => TemperatureGameplayCategory.Temperate,
            TemperatureBand.Warm => TemperatureGameplayCategory.Warm,
            TemperatureBand.Hot or TemperatureBand.Searing => TemperatureGameplayCategory.Hot,
            _ => TemperatureGameplayCategory.Extreme,
        };

    public static bool IsFrozenBand(TemperatureBand band) =>
        ToGameplayCategory(band) is TemperatureGameplayCategory.Frozen or TemperatureGameplayCategory.Cold;

    public static bool IsFrozenGameplay(TemperatureGameplayCategory category) =>
        category is TemperatureGameplayCategory.Frozen or TemperatureGameplayCategory.Cold;

    public static bool SupportsWetland(TemperatureGameplayCategory category) =>
        category is TemperatureGameplayCategory.Temperate or TemperatureGameplayCategory.Cold or TemperatureGameplayCategory.Hot;

    public static bool SupportsForest(TemperatureGameplayCategory category) =>
        category is TemperatureGameplayCategory.Temperate
            or TemperatureGameplayCategory.Warm
            or TemperatureGameplayCategory.Cold
            or TemperatureGameplayCategory.Hot;

    public static bool SupportsGrassland(TemperatureGameplayCategory category) =>
        category is TemperatureGameplayCategory.Temperate or TemperatureGameplayCategory.Warm or TemperatureGameplayCategory.Hot;

    public static bool SupportsDesert(TemperatureGameplayCategory category) =>
        category is TemperatureGameplayCategory.Warm or TemperatureGameplayCategory.Hot;

    public static bool IsVolcanicHeatBand(TemperatureBand band) =>
        ToGameplayCategory(band) is TemperatureGameplayCategory.Hot or TemperatureGameplayCategory.Extreme;

    public static bool IsIceFieldBand(TemperatureBand band) =>
        ToGameplayCategory(band) is TemperatureGameplayCategory.Frozen;

    public static bool IsSnowPlainBand(TemperatureBand band) =>
        band is TemperatureBand.Cryogenic
            || ToGameplayCategory(band) is TemperatureGameplayCategory.Frozen or TemperatureGameplayCategory.Cold;
}
