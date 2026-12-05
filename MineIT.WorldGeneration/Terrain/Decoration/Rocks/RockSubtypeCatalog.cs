using System.Collections.Generic;

namespace MineIT.WorldGeneration.Terrain.Decoration.Rocks;

/// <summary>
/// Catalog of predefined rock subtypes and their morphological profiles.
/// </summary>
public static class RockSubtypeCatalog
{
    private static readonly Dictionary<RockSubtype, RockSubtypeProfile> Profiles = new()
    {
        // EmbedFraction is a shallow sink as a fraction of characteristic size (spec ~0.12–0.25).
        [RockSubtype.FieldCobble] = new RockSubtypeProfile(RockSubtype.FieldCobble, 0.20d, 9.00d, 1.2d, RockShapeFamily.Rounded, 0.45d, 0.43d, 0.40d, 0.28d, 0.15d, false),
        [RockSubtype.PlainsScatterStone] = new RockSubtypeProfile(RockSubtype.PlainsScatterStone, 0.40d, 12.00d, 1.1d, RockShapeFamily.Slab, 0.50d, 0.48d, 0.45d, 0.22d, 0.12d, false),
        [RockSubtype.RockyOutcropBlock] = new RockSubtypeProfile(RockSubtype.RockyOutcropBlock, 0.80d, 28.00d, 0.8d, RockShapeFamily.Angular, 0.55d, 0.55d, 0.58d, 0.45d, 0.22d, false),
        [RockSubtype.BarrenRubble] = new RockSubtypeProfile(RockSubtype.BarrenRubble, 0.15d, 7.00d, 1.5d, RockShapeFamily.Angular, 0.60d, 0.58d, 0.55d, 0.45d, 0.15d, false),
        [RockSubtype.DesertLagStone] = new RockSubtypeProfile(RockSubtype.DesertLagStone, 0.20d, 10.00d, 1.4d, RockShapeFamily.Angular, 0.70d, 0.58d, 0.40d, 0.20d, 0.12d, false),
        [RockSubtype.TundraFrostShatter] = new RockSubtypeProfile(RockSubtype.TundraFrostShatter, 0.15d, 6.00d, 1.5d, RockShapeFamily.Angular, 0.50d, 0.52d, 0.54d, 0.25d, 0.14d, false),
        [RockSubtype.WetlandErratic] = new RockSubtypeProfile(RockSubtype.WetlandErratic, 0.45d, 13.00d, 1.0d, RockShapeFamily.Rounded, 0.28d, 0.32d, 0.28d, 0.12d, 0.20d, false),
        [RockSubtype.AlpineBoulder] = new RockSubtypeProfile(RockSubtype.AlpineBoulder, 1.20d, 100.00d, 0.7d, RockShapeFamily.Angular, 0.40d, 0.42d, 0.46d, 0.15d, 0.18d, false),
        [RockSubtype.MountainTalusCluster] = new RockSubtypeProfile(RockSubtype.MountainTalusCluster, 0.20d, 12.00d, 1.6d, RockShapeFamily.Jagged, 0.30d, 0.30d, 0.32d, 0.50d, 0.22d, true),
        [RockSubtype.ForestFringeStone] = new RockSubtypeProfile(RockSubtype.ForestFringeStone, 0.20d, 9.00d, 1.3d, RockShapeFamily.Angular, 0.40d, 0.38d, 0.32d, 0.15d, 0.14d, false),
        [RockSubtype.WeatheredLimestoneSlab] = new RockSubtypeProfile(RockSubtype.WeatheredLimestoneSlab, 0.40d, 18.00d, 1.0d, RockShapeFamily.Slab, 0.78d, 0.74d, 0.66d, 0.25d, 0.16d, false),
        [RockSubtype.SandstonePlate] = new RockSubtypeProfile(RockSubtype.SandstonePlate, 0.60d, 22.00d, 0.9d, RockShapeFamily.Slab, 0.82d, 0.65d, 0.45d, 0.40d, 0.16d, false),
        [RockSubtype.BeachPebble] = new RockSubtypeProfile(RockSubtype.BeachPebble, 0.05d, 2.50d, 1.8d, RockShapeFamily.Rounded, 0.65d, 0.62d, 0.58d, 0.18d, 0.25d, false),
        [RockSubtype.RiverbedSmoothCobble] = new RockSubtypeProfile(RockSubtype.RiverbedSmoothCobble, 0.10d, 4.00d, 1.4d, RockShapeFamily.Rounded, 0.40d, 0.45d, 0.42d, 0.60d, 0.20d, false),
        [RockSubtype.VolcanicBasaltChunk] = new RockSubtypeProfile(RockSubtype.VolcanicBasaltChunk, 0.30d, 15.00d, 1.1d, RockShapeFamily.Angular, 0.15d, 0.14d, 0.14d, 0.30d, 0.16d, false),
        [RockSubtype.AshPlainScoria] = new RockSubtypeProfile(RockSubtype.AshPlainScoria, 0.15d, 6.00d, 1.6d, RockShapeFamily.Rounded, 0.22d, 0.20d, 0.20d, 0.50d, 0.15d, false),
    };

    // Preserve the original collectible population and its recoverable volume.
    public static RockSubtypeProfile GetHarvestProfile(RockSubtype subtype)
        => Profiles.GetValueOrDefault(subtype, Profiles[RockSubtype.FieldCobble]);

    public static RockSubtypeProfile Get(RockSubtype subtype)
    {
        var baseline = GetHarvestProfile(subtype);
        var maximum = subtype switch
        {
            RockSubtype.FieldCobble or RockSubtype.ForestFringeStone => 15d,
            RockSubtype.PlainsScatterStone or RockSubtype.DesertLagStone => 20d,
            RockSubtype.RockyOutcropBlock => 60d,
            RockSubtype.MountainTalusCluster or RockSubtype.WeatheredLimestoneSlab
                or RockSubtype.SandstonePlate or RockSubtype.VolcanicBasaltChunk => 40d,
            _ => baseline.MaxSizeMeters,
        };
        return baseline with { MaxSizeMeters = maximum };
    }
}
