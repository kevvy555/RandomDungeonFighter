namespace MineIT.WorldGeneration.Planet.Profiles;

internal static class ArchetypeSeaLevelHint
{
    public static float FromLiquidAmount(float liquidAmountPercent) =>
        (float)Math.Clamp(0.05d + (liquidAmountPercent / 100d) * 0.90d, 0.05d, 0.98d);
}
