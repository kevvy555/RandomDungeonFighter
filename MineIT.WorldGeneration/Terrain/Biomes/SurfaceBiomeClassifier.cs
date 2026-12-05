using MineIT.WorldGeneration.Maps.Moisture;
using MineIT.WorldGeneration.Maps.Temperature;
using MineIT.WorldGeneration.Terrain.Coastal;

namespace MineIT.WorldGeneration.Terrain.Biomes;

public static class SurfaceBiomeClassifier
{
    #region Rule 12 v2 — temperature × landform × coastal-realm table

    public static SurfaceBiome Classify(SurfaceBiomeClassificationRequest request, SurfaceLandform landform) =>
        ClassifyTableV2(request, landform);

    private static SurfaceBiome ClassifyTableV2(
        SurfaceBiomeClassificationRequest request,
        SurfaceLandform landform)
    {
        if (TryClassifySubmergedBiome(request, out var submerged))
            return submerged;

        if (TryClassifySnowlineOverride(request, out var snowBiome))
            return snowBiome;

        var temperature = BiomeTemperatureCategoryMapper.FromBand(request.RegionalTemperatureBand);
        var biomeLandform = ResolveBiomeLandform(request, landform);

        return request.CoastalRealm == CoastalRealm.Coast
            ? ClassifyCoastalBiome(request, temperature, biomeLandform)
            : ClassifyInlandBiome(request, temperature, biomeLandform);
    }

    private static bool TryClassifySubmergedBiome(
        SurfaceBiomeClassificationRequest request,
        out SurfaceBiome biome)
    {
        if (request.IsLake)
        {
            // Lake beds use barren rock so snow/grassland climate does not show through transparent water.
            biome = SurfaceBiome.BarrenRock;
            return true;
        }

        if (request.IsOcean)
        {
            biome = SurfaceBiome.None;
            return true;
        }

        biome = SurfaceBiome.None;
        return false;
    }

    private static bool TryClassifySnowlineOverride(
        SurfaceBiomeClassificationRequest request,
        out SurfaceBiome biome)
    {
        if (TemperatureElevationLapse.IsAtOrAboveOrographicSnowline(
            request.RegionalTemperatureC,
            request.TemperatureC))
        {
            biome = SurfaceBiome.SnowPlain;
            return true;
        }

        biome = SurfaceBiome.None;
        return false;
    }

    private static BiomeLandformSlot ResolveBiomeLandform(SurfaceBiomeClassificationRequest request, SurfaceLandform landform)
    {
        if (landform == SurfaceLandform.Mountains && request.ElevationMeters < 1200d)
        {
            // Treat lower mountains as hills for biome purposes so vegetation can spawn
            return BiomeLandformSlot.Hills;
        }

        return landform switch
        {
            SurfaceLandform.Mountains => BiomeLandformSlot.Mountains,
            SurfaceLandform.Hills => BiomeLandformSlot.Hills,
            _ => BiomeLandformSlot.Plains,
        };
    }

    private static SurfaceBiome ClassifyCoastalBiome(
        SurfaceBiomeClassificationRequest request,
        BiomeTemperatureCategory temperature,
        BiomeLandformSlot landform) =>
        (temperature, landform) switch
        {
            (BiomeTemperatureCategory.Hot, BiomeLandformSlot.Plains) => SurfaceBiome.Beach,
            (BiomeTemperatureCategory.Hot, BiomeLandformSlot.Hills) => SurfaceBiome.Desert,
            (BiomeTemperatureCategory.Hot, BiomeLandformSlot.Mountains) => SurfaceBiome.BarrenRock,

            (BiomeTemperatureCategory.Average, BiomeLandformSlot.Plains) => SurfaceBiome.Beach,
            (BiomeTemperatureCategory.Average, BiomeLandformSlot.Hills) => SurfaceBiome.Grassland,
            (BiomeTemperatureCategory.Average, BiomeLandformSlot.Mountains) => SurfaceBiome.BarrenRock,

            (BiomeTemperatureCategory.Cold, BiomeLandformSlot.Plains) => SurfaceBiome.RockyOutcrop,
            (BiomeTemperatureCategory.Cold, BiomeLandformSlot.Hills) => SurfaceBiome.Grassland,
            (BiomeTemperatureCategory.Cold, BiomeLandformSlot.Mountains) => SurfaceBiome.BarrenRock,

            (BiomeTemperatureCategory.Freezing, BiomeLandformSlot.Plains) => SurfaceBiome.Tundra,
            (BiomeTemperatureCategory.Freezing, BiomeLandformSlot.Hills) => SurfaceBiome.SnowPlain,
            (BiomeTemperatureCategory.Freezing, BiomeLandformSlot.Mountains) => PickSeededBiome(
                request,
                new BiomeMixOption(SurfaceBiome.BarrenRock, 50),
                new BiomeMixOption(SurfaceBiome.SnowPlain, 50)),

            _ => SurfaceBiome.BarrenRock,
        };

    private static SurfaceBiome ClassifyInlandBiome(
        SurfaceBiomeClassificationRequest request,
        BiomeTemperatureCategory temperature,
        BiomeLandformSlot landform) =>
        (temperature, landform) switch
        {
            (BiomeTemperatureCategory.Hot, BiomeLandformSlot.Plains) => SurfaceBiome.Desert,
            (BiomeTemperatureCategory.Hot, BiomeLandformSlot.Hills) => SurfaceBiome.Desert,
            (BiomeTemperatureCategory.Hot, BiomeLandformSlot.Mountains) => SurfaceBiome.BarrenRock,

            (BiomeTemperatureCategory.Average, BiomeLandformSlot.Plains) => PickSeededBiome(
                request,
                new BiomeMixOption(SurfaceBiome.Grassland, 50),
                new BiomeMixOption(SurfaceBiome.Forest, 50)),
            (BiomeTemperatureCategory.Average, BiomeLandformSlot.Hills) => SurfaceBiome.Grassland,
            (BiomeTemperatureCategory.Average, BiomeLandformSlot.Mountains) => SurfaceBiome.BarrenRock,

            (BiomeTemperatureCategory.Cold, BiomeLandformSlot.Plains) => PickSeededBiome(
                request,
                new BiomeMixOption(SurfaceBiome.RockyOutcrop, 25),
                new BiomeMixOption(SurfaceBiome.Tundra, 25),
                new BiomeMixOption(SurfaceBiome.Grassland, 25),
                new BiomeMixOption(SurfaceBiome.Forest, 25)),
            (BiomeTemperatureCategory.Cold, BiomeLandformSlot.Hills) => PickSeededBiome(
                request,
                new BiomeMixOption(SurfaceBiome.RockyOutcrop, 33),
                new BiomeMixOption(SurfaceBiome.Grassland, 33),
                new BiomeMixOption(SurfaceBiome.Forest, 34)),
            (BiomeTemperatureCategory.Cold, BiomeLandformSlot.Mountains) => SurfaceBiome.BarrenRock,

            (BiomeTemperatureCategory.Freezing, BiomeLandformSlot.Plains) => PickSeededBiome(
                request,
                new BiomeMixOption(SurfaceBiome.RockyOutcrop, 25),
                new BiomeMixOption(SurfaceBiome.Tundra, 25),
                new BiomeMixOption(SurfaceBiome.SnowPlain, 50)),
            (BiomeTemperatureCategory.Freezing, BiomeLandformSlot.Hills) => PickSeededBiome(
                request,
                new BiomeMixOption(SurfaceBiome.RockyOutcrop, 25),
                new BiomeMixOption(SurfaceBiome.Tundra, 25),
                new BiomeMixOption(SurfaceBiome.SnowPlain, 50)),
            (BiomeTemperatureCategory.Freezing, BiomeLandformSlot.Mountains) => PickSeededBiome(
                request,
                new BiomeMixOption(SurfaceBiome.BarrenRock, 50),
                new BiomeMixOption(SurfaceBiome.SnowPlain, 50)),

            _ => SurfaceBiome.BarrenRock,
        };

    private static SurfaceBiome PickSeededBiome(
        SurfaceBiomeClassificationRequest request,
        params BiomeMixOption[] options) =>
        BiomeMixPicker.Pick(request.MixCellHash, options);

    private enum BiomeLandformSlot
    {
        Plains,
        Hills,
        Mountains,
    }

    #endregion

    #region Rule 12 v1 — legacy gates (retained for future reuse; not called by Classify)

    private static TemperatureGameplayCategory TemperatureCategory(TemperatureBand band) =>
        TemperatureBandMapper.ToGameplayCategory(band);

    private const double LowSlopeThreshold = 0.12d;
    private const double MediumSlopeThreshold = 0.35d;
    private const double HighVolcanicHeatThreshold = 0.55d;
    private const double LowWaterPresenceThreshold = 0.25d;
    private const double MediumWaterPresenceThreshold = 0.45d;
    private const double HighWaterPresenceThreshold = 0.60d;
    private const double HighBiologyThreshold = 0.50d;
    private const double HighToxicityThreshold = 0.55d;
    private const double GrasslandBiologyThreshold = 0.20d;

    private static SurfaceBiome ClassifyLegacyV1(SurfaceBiomeClassificationRequest request, SurfaceLandform landform)
    {
        if (TryClassifyLiquidBiome(request, landform, out var liquidBiome))
            return liquidBiome;

        if (IsWaterLandform(landform))
            return SurfaceBiome.None;

        if (TryClassifyCryogenicField(request, landform, out var cryogenicField))
            return cryogenicField;

        if (TryClassifyVolcanicRock(request, out var volcanicRock))
            return volcanicRock;

        if (TryClassifyToxicWasteland(request, landform, out var toxicWasteland))
            return toxicWasteland;

        if (TryClassifyIceField(request, landform, out var iceField))
            return iceField;

        if (TryClassifyWetland(request, out var wetland))
            return wetland;

        if (TryClassifyForest(request, landform, out var forest))
            return forest;

        if (TryClassifyGrassland(request, landform, out var grassland))
            return grassland;

        if (TryClassifyDesert(request, out var desert))
            return desert;

        if (TryClassifyTundra(request, landform, out var tundra))
            return tundra;

        if (TryClassifyAshPlain(request, landform, out var ashPlain))
            return ashPlain;

        if (TryClassifySnowPlain(request, landform, out var snowPlain))
            return snowPlain;

        if (TryClassifyRockyOutcrop(request, landform, out var rockyOutcrop))
            return rockyOutcrop;

        if (TryClassifyBarrenRock(request, out var barrenRock))
            return barrenRock;

        return ResolveTerrestrialFallback(request);
    }

    private static bool TryClassifyLiquidBiome(
        SurfaceBiomeClassificationRequest request,
        SurfaceLandform landform,
        out SurfaceBiome biome)
    {
        biome = SurfaceBiome.None;

        if (request.LiquidPhase == SurfaceLiquidPhase.Molten
            || request.LiquidKind == SurfaceLiquidKind.Lava)
        {
            biome = SurfaceBiome.LavaPlain;
            return true;
        }

        if (request.LiquidPhase == SurfaceLiquidPhase.FrozenSolid
            && request.WaterPresence >= MediumWaterPresenceThreshold)
        {
            if (landform is SurfaceLandform.Lake or SurfaceLandform.Plains or SurfaceLandform.Hills or SurfaceLandform.Basin)
            {
                biome = SurfaceBiome.IceField;
                return true;
            }
        }

        return false;
    }

    private static bool IsWaterLandform(SurfaceLandform landform) =>
        landform is SurfaceLandform.Ocean or SurfaceLandform.Lake or SurfaceLandform.Coast;

    private static bool TryClassifyCryogenicField(
        SurfaceBiomeClassificationRequest request,
        SurfaceLandform landform,
        out SurfaceBiome biome)
    {
        biome = SurfaceBiome.None;

        if (request.TemperatureBand != TemperatureBand.Cryogenic)
            return false;

        if (landform != SurfaceLandform.Basin && !request.IsBasin)
            return false;

        if (request.WaterPresence < MediumWaterPresenceThreshold)
            return false;

        if (request.LiquidKind is not (
            SurfaceLiquidKind.Methane
            or SurfaceLiquidKind.FrozenWaterIce
            or SurfaceLiquidKind.FreshWater
            or SurfaceLiquidKind.None))
            return false;

        biome = SurfaceBiome.CryogenicField;
        return true;
    }

    private static bool TryClassifyVolcanicRock(
        SurfaceBiomeClassificationRequest request,
        out SurfaceBiome biome)
    {
        biome = SurfaceBiome.None;

        if (!TemperatureBandMapper.IsVolcanicHeatBand(request.TemperatureBand))
            return false;

        if (request.VolcanicHeat < HighVolcanicHeatThreshold)
            return false;

        if (request.WaterPresence >= LowWaterPresenceThreshold)
            return false;

        biome = SurfaceBiome.VolcanicRock;
        return true;
    }

    private static bool TryClassifyToxicWasteland(
        SurfaceBiomeClassificationRequest request,
        SurfaceLandform landform,
        out SurfaceBiome biome)
    {
        biome = SurfaceBiome.None;

        if (IsWaterLandform(landform))
            return false;

        if (request.ToxicityPotential < HighToxicityThreshold)
            return false;

        if (request.BiologyPotential > GrasslandBiologyThreshold)
            return false;

        if (request.MoistureBand is MoistureBand.Saturated or MoistureBand.Wet)
            return false;

        biome = SurfaceBiome.ToxicWasteland;
        return true;
    }

    private static bool TryClassifyIceField(
        SurfaceBiomeClassificationRequest request,
        SurfaceLandform landform,
        out SurfaceBiome biome)
    {
        biome = SurfaceBiome.None;

        if (!TemperatureBandMapper.IsIceFieldBand(request.TemperatureBand))
            return false;

        if (request.WaterPresence < MediumWaterPresenceThreshold)
            return false;

        biome = SurfaceBiome.IceField;
        return true;
    }

    private static bool TryClassifyWetland(
        SurfaceBiomeClassificationRequest request,
        out SurfaceBiome biome)
    {
        biome = SurfaceBiome.None;

        if (!TemperatureBandMapper.SupportsWetland(TemperatureCategory(request.TemperatureBand)))
            return false;

        if (request.Slope > LowSlopeThreshold)
            return false;

        if (request.Moisture >= request.WetlandMoistureThreshold)
        {
            biome = SurfaceBiome.Wetland;
            return true;
        }

        if (request.MoistureBand == MoistureBand.Saturated)
        {
            biome = SurfaceBiome.Wetland;
            return true;
        }

        if (request.MoistureBand == MoistureBand.Wet
            && request.WaterPresence >= MediumWaterPresenceThreshold)
        {
            biome = SurfaceBiome.Wetland;
            return true;
        }

        return false;
    }

    private static bool TryClassifyForest(
        SurfaceBiomeClassificationRequest request,
        SurfaceLandform landform,
        out SurfaceBiome biome)
    {
        biome = SurfaceBiome.None;

        if (!TemperatureBandMapper.SupportsForest(TemperatureCategory(request.TemperatureBand)))
            return false;

        if (TemperatureCategory(request.TemperatureBand) == TemperatureGameplayCategory.Cold
            && landform == SurfaceLandform.Plains
            && request.WaterPresence >= HighWaterPresenceThreshold)
            return false;

        if (request.MoistureBand == MoistureBand.Saturated)
        {
            if (request.Slope <= LowSlopeThreshold)
                return false;
        }
        else if (request.MoistureBand is not (MoistureBand.Moderate or MoistureBand.Wet))
        {
            return false;
        }

        if (request.Slope > MediumSlopeThreshold)
            return false;

        if (request.BiologyPotential < request.ForestAffinityThreshold)
            return false;

        biome = SurfaceBiome.Forest;
        return true;
    }

    private static bool TryClassifyGrassland(
        SurfaceBiomeClassificationRequest request,
        SurfaceLandform landform,
        out SurfaceBiome biome)
    {
        biome = SurfaceBiome.None;

        if (landform != SurfaceLandform.Plains)
            return false;

        if (!TemperatureBandMapper.SupportsGrassland(TemperatureCategory(request.TemperatureBand)))
            return false;

        if (request.Slope > LowSlopeThreshold)
            return false;

        if (request.BiologyPotential < GrasslandBiologyThreshold)
            return false;

        if (request.BiologyPotential >= HighBiologyThreshold
            && request.MoistureBand is MoistureBand.Moderate or MoistureBand.Wet)
            return false;

        biome = SurfaceBiome.Grassland;
        return true;
    }

    private static bool TryClassifyDesert(
        SurfaceBiomeClassificationRequest request,
        out SurfaceBiome biome)
    {
        biome = SurfaceBiome.None;

        if (!TemperatureBandMapper.SupportsDesert(TemperatureCategory(request.TemperatureBand)))
            return false;

        if (request.MoistureBand is not (MoistureBand.Arid or MoistureBand.Dry))
            return false;

        biome = SurfaceBiome.Desert;
        return true;
    }

    private static bool TryClassifyTundra(
        SurfaceBiomeClassificationRequest request,
        SurfaceLandform landform,
        out SurfaceBiome biome)
    {
        biome = SurfaceBiome.None;

        if (TemperatureCategory(request.TemperatureBand) != TemperatureGameplayCategory.Cold)
            return false;

        if (request.WaterPresence >= HighWaterPresenceThreshold && landform == SurfaceLandform.Plains)
            return false;

        if (request.MoistureBand is not (MoistureBand.Moderate or MoistureBand.Wet))
            return false;

        if (request.Slope > MediumSlopeThreshold)
            return false;

        biome = SurfaceBiome.Tundra;
        return true;
    }

    private static bool TryClassifyAshPlain(
        SurfaceBiomeClassificationRequest request,
        SurfaceLandform landform,
        out SurfaceBiome biome)
    {
        biome = SurfaceBiome.None;

        if (!PlanetTypeGameplayMapping.IsVolcanicBranch(request.Planet.PlanetType))
            return false;

        if (landform != SurfaceLandform.Plains)
            return false;

        if (request.VolcanicHeat < 0.35d)
            return false;

        if (request.WaterPresence >= LowWaterPresenceThreshold)
            return false;

        biome = SurfaceBiome.AshPlain;
        return true;
    }

    private static bool TryClassifySnowPlain(
        SurfaceBiomeClassificationRequest request,
        SurfaceLandform landform,
        out SurfaceBiome biome)
    {
        biome = SurfaceBiome.None;

        if (landform != SurfaceLandform.Plains)
            return false;

        if (!TemperatureBandMapper.IsSnowPlainBand(request.TemperatureBand))
            return false;

        if (request.WaterPresence < HighWaterPresenceThreshold)
            return false;

        biome = SurfaceBiome.SnowPlain;
        return true;
    }

    private static bool TryClassifyRockyOutcrop(
        SurfaceBiomeClassificationRequest request,
        SurfaceLandform landform,
        out SurfaceBiome biome)
    {
        biome = SurfaceBiome.None;

        if (request.VolcanicHeat >= HighVolcanicHeatThreshold)
            return false;

        var elevatedLandform = landform is SurfaceLandform.Mountains or SurfaceLandform.Hills;
        if (!elevatedLandform && request.Slope <= MediumSlopeThreshold)
            return false;

        if (request.MoistureBand is MoistureBand.Saturated)
            return false;

        biome = SurfaceBiome.RockyOutcrop;
        return true;
    }

    private static bool TryClassifyBarrenRock(
        SurfaceBiomeClassificationRequest request,
        out SurfaceBiome biome)
    {
        biome = SurfaceBiome.None;

        if (request.MoistureBand is MoistureBand.Wet or MoistureBand.Saturated)
            return false;

        if (request.BiologyPotential >= HighBiologyThreshold
            && request.MoistureBand == MoistureBand.Moderate
            && TemperatureBandMapper.SupportsForest(TemperatureCategory(request.TemperatureBand)))
            return false;

        biome = SurfaceBiome.BarrenRock;
        return true;
    }

    private static SurfaceBiome ResolveTerrestrialFallback(SurfaceBiomeClassificationRequest request)
    {
        if (request.BiologyPotential >= GrasslandBiologyThreshold
            && TemperatureBandMapper.SupportsGrassland(TemperatureCategory(request.TemperatureBand)))
            return SurfaceBiome.Grassland;

        return SurfaceBiome.BarrenRock;
    }

    #endregion
}
