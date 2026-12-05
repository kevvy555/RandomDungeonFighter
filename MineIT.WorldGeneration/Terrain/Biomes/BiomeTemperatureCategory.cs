using MineIT.WorldGeneration.Maps.Temperature;

namespace MineIT.WorldGeneration.Terrain.Biomes;

public enum BiomeTemperatureCategory
{
    Freezing,
    Cold,
    Average,
    Hot,
}

public static class BiomeTemperatureCategoryMapper
{
    public static BiomeTemperatureCategory FromBand(TemperatureBand band) =>
        band switch
        {
            TemperatureBand.Cryogenic or TemperatureBand.DeepFrozen or TemperatureBand.PolarCold => BiomeTemperatureCategory.Freezing,
            TemperatureBand.Cold or TemperatureBand.Cool => BiomeTemperatureCategory.Cold,
            TemperatureBand.Mild or TemperatureBand.Warm => BiomeTemperatureCategory.Average,
            TemperatureBand.Hot or TemperatureBand.Searing or TemperatureBand.ExtremeHot or TemperatureBand.Molten => BiomeTemperatureCategory.Hot,
            _ => BiomeTemperatureCategory.Hot,
        };
}
