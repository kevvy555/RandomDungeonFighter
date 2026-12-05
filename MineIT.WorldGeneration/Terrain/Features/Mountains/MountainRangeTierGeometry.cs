namespace MineIT.WorldGeneration.Terrain.Features.Mountains;

public static class MountainRangeTierGeometry
{
  public readonly record struct TierSpec(
    double LengthMinKm,
    double LengthMaxKm,
    double WidthMinKm,
    double WidthMaxKm,
    double HeightMinMeters,
    double HeightMaxMeters);

  private const double MetersPerKilometer = 1_000d;

  public static TierSpec GetSpec(MountainRangeTier tier) =>
    tier switch
    {
      MountainRangeTier.MountainCluster => new TierSpec(10d, 50d, 2d, 20d, 200d, 1_500d),
      MountainRangeTier.SmallRange => new TierSpec(50d, 200d, 10d, 70d, 500d, 2_500d),
      MountainRangeTier.MountainProvince => new TierSpec(200d, 800d, 50d, 200d, 1_000d, 5_000d),
      MountainRangeTier.LargeRange => new TierSpec(800d, 2_000d, 100d, 400d, 2_000d, 7_000d),
      _ => new TierSpec(2_000d, 8_000d, 200d, 800d, 3_000d, 9_000d),
    };

  public static (double LengthMeters, double WidthMeters, double HeightMeters) SampleDimensions(
    MountainRangeTier tier,
    double planetRadiusMeters,
  ref int rng)
  {
    var spec = GetSpec(tier);
    var lengthMeters = MountainRangeFeatureFactory.Lerp(
      spec.LengthMinKm * MetersPerKilometer,
      spec.LengthMaxKm * MetersPerKilometer,
      SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
    var widthMeters = MountainRangeFeatureFactory.Lerp(
      spec.WidthMinKm * MetersPerKilometer,
      spec.WidthMaxKm * MetersPerKilometer,
      SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
    var heightMeters = MountainRangeFeatureFactory.Lerp(
      spec.HeightMinMeters,
      spec.HeightMaxMeters,
      SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));

    lengthMeters = MountainRangeFeatureMetrics.ClampLengthToPlanet(lengthMeters, planetRadiusMeters);
    widthMeters = MountainRangeFeatureMetrics.ClampWidthToPlanet(widthMeters, planetRadiusMeters);
    return (lengthMeters, widthMeters, heightMeters);
  }

  public static int ResolveSegmentCount(double lengthMeters)
  {
    var segments = (int)Math.Ceiling(lengthMeters / 20_000d);
    return Math.Clamp(segments, 4, 64);
  }

  public static (int SpurCount, int PassCount) ResolveDetailCounts(MountainRangeTier tier, ref int rng)
  {
    return tier switch
    {
      MountainRangeTier.MountainCluster => (
        SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) < 0.35d ? 1 : 0,
        0),
      MountainRangeTier.SmallRange => (
        (int)Math.Floor(SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) * 2.5d),
        SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) < 0.45d ? 1 : 0),
      MountainRangeTier.MountainProvince => (
        1 + (int)Math.Floor(SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) * 2d),
        1 + (int)Math.Floor(SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) * 1.5d)),
      MountainRangeTier.LargeRange => (
        2 + (int)Math.Floor(SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) * 2.5d),
        2 + (int)Math.Floor(SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) * 1.5d)),
      _ => (
        2 + (int)Math.Floor(SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) * 3d),
        2 + (int)Math.Floor(SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) * 2d)),
    };
  }
}
